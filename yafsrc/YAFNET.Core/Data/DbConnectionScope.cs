/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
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
/// </summary>
public sealed class DbConnectionScope : IDisposable
{
    /// <summary>
    /// The scope of the current request (flows with the async calls of the request).
    /// </summary>
    private static readonly AsyncLocal<DbConnectionScope> CurrentScope = new();

    /// <summary>
    /// Synchronizes the lending.
    /// </summary>
    private readonly Lock sync = new();

    /// <summary>
    /// The open connection, <see langword="null"/> before the first command and while it is lent.
    /// </summary>
    private OrmLiteConnection connection;

    /// <summary>
    /// Whether the connection is lent.
    /// </summary>
    private bool lent;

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
        OrmLiteConnection close;

        lock (this.sync)
        {
            this.disposed = true;
            close = this.connection;
            this.connection = null;
        }

        Close(close);
    }

    /// <summary>
    /// Takes the connection back.
    /// </summary>
    /// <param name="returned">The connection, <see langword="null"/> if none was opened.</param>
    /// <param name="keep">Whether the connection can be used again (the command succeeded and left no transaction).</param>
    private void Return(OrmLiteConnection returned, bool keep)
    {
        lock (this.sync)
        {
            this.lent = false;

            if (keep && !this.disposed && returned is { State: ConnectionState.Open })
            {
                this.connection = returned;
                return;
            }
        }

        Close(returned);
    }

    /// <summary>
    /// Closes a connection; errors are ignored (e.g. of a broken connection).
    /// </summary>
    /// <param name="close">The connection.</param>
    private static void Close(OrmLiteConnection close)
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
        private OrmLiteConnection connection;

        /// <summary>
        /// Whether the command succeeded.
        /// </summary>
        private bool completed;

        /// <summary>
        /// Initializes a new instance of the <see cref="Lease"/> class.
        /// </summary>
        /// <param name="scope">The scope.</param>
        /// <param name="connection">The connection of the scope, <see langword="null"/> if none is open.</param>
        internal Lease(DbConnectionScope scope, OrmLiteConnection connection)
        {
            this.scope = scope;
            this.connection = connection;
        }

        /// <summary>
        /// Gets the open connection, opens it if the scope has none.
        /// </summary>
        /// <param name="factory">The factory of the connections.</param>
        /// <returns>The connection.</returns>
        public OrmLiteConnection Open(OrmLiteConnectionFactory factory)
        {
            if (this.connection is { State: ConnectionState.Open })
            {
                return this.connection;
            }

            Close(this.connection);
            this.connection = null;
            this.connection = (OrmLiteConnection)factory.OpenDbConnection();
            this.scope.Opened++;

            return this.connection;
        }

        /// <summary>
        /// Gets the open connection, opens it if the scope has none.
        /// </summary>
        /// <param name="factory">The factory of the connections.</param>
        /// <returns>The connection.</returns>
        public async Task<OrmLiteConnection> OpenAsync(OrmLiteConnectionFactory factory)
        {
            if (this.connection is { State: ConnectionState.Open })
            {
                return this.connection;
            }

            Close(this.connection);
            this.connection = null;
            this.connection = (OrmLiteConnection)await factory.OpenDbConnectionAsync();
            this.scope.Opened++;

            return this.connection;
        }

        /// <summary>
        /// Marks the command as done: the connection is used again.
        /// </summary>
        public void Complete()
        {
            this.completed = true;
        }

        /// <summary>
        /// Returns the connection to the scope; it is closed if the command failed.
        /// </summary>
        public void Dispose()
        {
            this.scope.Return(this.connection, this.completed);
        }
    }
}
