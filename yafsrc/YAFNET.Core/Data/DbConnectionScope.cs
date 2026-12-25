/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */


namespace YAF.Core.Data;

using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// The database connection of a request: the commands of a request use one connection instead of opening one for
/// each command (a topic page ran 33 commands). The connection is opened with the first command and closed with the
/// scope. It is lent to one command at a time: a command while it is lent (nested or parallel) opens its own
/// connection as before, so a connection never runs two commands at once.
/// Only a part of the connection pool is kept by requests (<see cref="GetKeptLimit"/>), the other requests open a
/// connection for each command: when the requests kept the whole pool, the threads were blocked by the ones that waited
/// for a connection, the requests with a connection could not go on and the forum hardly answered anymore.
/// </summary>
public sealed class DbConnectionScope : IDisposable
{
    /// <summary>
    /// The scope of the current request (flows with the async calls of the request).
    /// </summary>
    private static readonly AsyncLocal<DbConnectionScope> CurrentScope = new();

    /// <summary>
    /// The size of the connection pool without a setting in the connection string (SqlClient, Npgsql and MySqlConnector).
    /// </summary>
    private const int DefaultPoolSize = 100;

    /// <summary>
    /// The number of connections that are kept by all scopes.
    /// </summary>
    private static int keptConnections;

    /// <summary>
    /// Synchronizes the lending.
    /// </summary>
    private readonly Lock sync = new();

    /// <summary>
    /// The open connection, <see langword="null"/> before the first command and while it is lent.
    /// </summary>
    private DatabaseConnection connection;

    /// <summary>
    /// Whether the connection is lent.
    /// </summary>
    private bool lent;

    /// <summary>
    /// Whether the scope counts in the kept connections.
    /// </summary>
    private bool keeps;

    /// <summary>
    /// Whether the scope has ended.
    /// </summary>
    private bool disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="DbConnectionScope"/> class.
    /// </summary>
    private DbConnectionScope()
    {
    }

    /// <summary>
    /// Gets the scope of the current request, <see langword="null"/> outside of one.
    /// </summary>
    public static DbConnectionScope Current => CurrentScope.Value;

    /// <summary>
    /// Gets the number of connections the scope has opened.
    /// </summary>
    public int Opened { get; private set; }

    /// <summary>
    /// Starts the scope of the current async flow (the rest of a request); dispose it at its end.
    /// </summary>
    /// <returns>The scope.</returns>
    public static DbConnectionScope Begin()
    {
        var scope = new DbConnectionScope();
        CurrentScope.Value = scope;
        return scope;
    }

    /// <summary>
    /// Gets how many connections the requests can keep at the same time: half of the connection pool.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The number of connections.</returns>
    public static int GetKeptLimit(string connectionString)
    {
        var poolSize = DefaultPoolSize;

        try
        {
            var builder = new System.Data.Common.DbConnectionStringBuilder { ConnectionString = connectionString };

            foreach (string key in builder.Keys)
            {
                if (key.Replace(" ", string.Empty).ToLowerInvariant() is "maxpoolsize" or "maximumpoolsize"
                    && int.TryParse(builder[key].ToString(), out var size) && size > 0)
                {
                    poolSize = size;
                }
            }
        }
        catch (ArgumentException)
        {
            // the provider reports the invalid connection string
        }

        return poolSize / 2;
    }

    /// <summary>
    /// Lends the connection of the scope, if it is not lent and the scope has not ended.
    /// </summary>
    /// <returns>The lease, dispose it after the command; <see langword="null"/> if the connection is in use.</returns>
    public Lease TryLend()
    {
        lock (this.sync)
        {
            if (this.disposed || this.lent)
            {
                return null;
            }

            this.lent = true;

            var lease = new Lease(this, this.connection);
            this.connection = null;

            return lease;
        }
    }

    /// <summary>
    /// Ends the scope: closes the connection (a lent connection is closed when it is returned).
    /// </summary>
    public void Dispose()
    {
        DatabaseConnection close;

        lock (this.sync)
        {
            this.disposed = true;
            close = this.connection;
            this.connection = null;
            this.StopKeeping();
        }

        Close(close);
    }

    /// <summary>
    /// Takes the connection back.
    /// </summary>
    /// <param name="returned">The connection, <see langword="null"/> if none was opened.</param>
    /// <param name="keep">Whether the connection can be used again (the command succeeded and left no transaction).</param>
    /// <param name="keptLimit">The number of connections all scopes can keep.</param>
    private void Return(DatabaseConnection returned, bool keep, int keptLimit)
    {
        lock (this.sync)
        {
            this.lent = false;

            if (keep && !this.disposed && returned is { State: ConnectionState.Open }
                && this.TryKeep(keptLimit))
            {
                this.connection = returned;
                return;
            }

            this.StopKeeping();
        }

        Close(returned);
    }

    /// <summary>
    /// Counts the scope in the kept connections, if the limit is not reached.
    /// </summary>
    /// <param name="keptLimit">The number of connections all scopes can keep.</param>
    /// <returns><see langword="true"/> if the scope can keep its connection.</returns>
    private bool TryKeep(int keptLimit)
    {
        if (this.keeps)
        {
            return true;
        }

        if (Interlocked.Increment(ref keptConnections) > keptLimit)
        {
            Interlocked.Decrement(ref keptConnections);
            return false;
        }

        this.keeps = true;

        return true;
    }

    /// <summary>
    /// Removes the scope from the kept connections.
    /// </summary>
    private void StopKeeping()
    {
        if (!this.keeps)
        {
            return;
        }

        this.keeps = false;
        Interlocked.Decrement(ref keptConnections);
    }

    /// <summary>
    /// Closes a connection; errors are ignored (e.g. of a broken connection).
    /// </summary>
    /// <param name="close">The connection.</param>
    private static void Close(DatabaseConnection close)
    {
        try
        {
            close?.Dispose();
        }
        catch (Exception)
        {
            // the connection is gone
        }
    }

    /// <summary>
    /// The connection lent to one command.
    /// </summary>
    public sealed class Lease : IDisposable
    {
        /// <summary>
        /// The scope.
        /// </summary>
        private readonly DbConnectionScope scope;

        /// <summary>
        /// The connection.
        /// </summary>
        private DatabaseConnection connection;

        /// <summary>
        /// Whether the command succeeded.
        /// </summary>
        private bool completed;

        /// <summary>
        /// The number of connections all scopes can keep.
        /// </summary>
        private int limit;

        /// <summary>
        /// Initializes a new instance of the <see cref="Lease"/> class.
        /// </summary>
        /// <param name="scope">The scope.</param>
        /// <param name="connection">The connection of the scope, <see langword="null"/> if none is open.</param>
        internal Lease(DbConnectionScope scope, DatabaseConnection connection)
        {
            this.scope = scope;
            this.connection = connection;
        }

        /// <summary>
        /// Gets the open connection, opens it if the scope has none.
        /// </summary>
        /// <param name="open">The function that opens a new connection.</param>
        /// <returns>The connection.</returns>
        public DatabaseConnection Open(Func<DatabaseConnection> open)
        {
            if (this.connection is { State: ConnectionState.Open })
            {
                return this.connection;
            }

            Close(this.connection);
            this.connection = null;
            this.connection = open();
            this.scope.Opened++;

            return this.connection;
        }

        /// <summary>
        /// Gets the open connection, opens it if the scope has none.
        /// </summary>
        /// <param name="open">The function that opens a new connection.</param>
        /// <returns>The connection.</returns>
        public async Task<DatabaseConnection> OpenAsync(Func<Task<DatabaseConnection>> open)
        {
            if (this.connection is { State: ConnectionState.Open })
            {
                return this.connection;
            }

            Close(this.connection);
            this.connection = null;
            this.connection = await open();
            this.scope.Opened++;

            return this.connection;
        }

        /// <summary>
        /// Marks the command as done: the connection is used again, if the requests do not keep too many connections.
        /// </summary>
        /// <param name="keptLimit">The number of connections all requests can keep, see <see cref="GetKeptLimit"/>.</param>
        public void Complete(int keptLimit)
        {
            this.limit = keptLimit;
            this.completed = true;
        }

        /// <summary>
        /// Returns the connection to the scope; it is closed if the command failed.
        /// </summary>
        public void Dispose()
        {
            this.scope.Return(this.connection, this.completed, this.limit);
        }
    }
}
