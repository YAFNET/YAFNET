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
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

using YAF.Types.Interfaces.Data;

/// <summary>
///     The base class of the database access of the data providers: creates commands and runs them on an open
///     connection.
/// </summary>
public abstract class DbAccessBase : IDbAccess
{
    /// <summary>
    /// The database, see <see cref="Database"/>.
    /// </summary>
    private Database database;

    /// <summary>
    /// The number of connections the requests can keep.
    /// </summary>
    private int keptLimit;

    /// <summary>
    /// Initializes a new instance of the <see cref="DbAccessBase"/> class.
    /// </summary>
    /// <param name="dbProviderFactory">
    /// The function that returns the db provider factory for a provider name.
    /// </param>
    /// <param name="information">
    /// The database information (provider name, connection string).
    /// </param>
    protected DbAccessBase(
        Func<string, DbProviderFactory> dbProviderFactory, IDbInformation information)
    {
        this.Information = information;
        this.DbProviderFactory = dbProviderFactory(information.ProviderName);
    }

    /// <summary>
    ///     Gets or sets the database information (provider name, connection string).
    /// </summary>
    public virtual IDbInformation Information { get; protected set; }

    /// <summary>
    ///     Gets or sets the db provider factory of the provider.
    /// </summary>
    public virtual DbProviderFactory DbProviderFactory { get; protected set; }

    /// <summary>
    ///     Gets or sets the action that is called before each command of the repositories (e.g. to trace the statements).
    /// </summary>
    public static Action<DbCommand> BeforeExecute { get; set; }

    /// <summary>
    ///     Gets or sets the action that is called after each command of the repositories (e.g. to measure the time).
    /// </summary>
    public static Action<DbCommand> AfterExecute { get; set; }

    /// <summary>
    ///     Gets or sets the action that is called for a column of a result that no property of the class takes: its value
    ///     is lost, e.g. a column TopicName of a class with the property Topic. The tests throw an exception in it. It has
    ///     to be set before the database is used.
    /// </summary>
    public static Action<UnusedColumn> OnUnusedColumn { get; set; }

    /// <summary>
    ///     Gets the SQL dialect of the database, with the table names of the forum.
    /// </summary>
    public abstract Dialect Dialect { get; }

    /// <summary>
    ///     Gets the action that is called with each new connection after it was opened (optional).
    /// </summary>
    protected virtual Action<DatabaseConnection> AfterOpen => null;

    /// <summary>
    ///     Gets the database, created again when the connection string or the command timeout changes.
    /// </summary>
    public Database Database
    {
        get
        {
            var connectionString = this.Information.ConnectionString();
            var current = this.database;

            if (current?.ConnectionString != connectionString || current.CommandTimeout != Config.SqlCommandTimeout)
            {
                current = new Database(this.Dialect, connectionString)
                {
                    CommandTimeout = Config.SqlCommandTimeout,
                    BeforeExecute = command => BeforeExecute?.Invoke(command),
                    AfterExecute = command => AfterExecute?.Invoke(command),
                    OnUnusedColumn = OnUnusedColumn,
                    AfterOpen = this.AfterOpen
                };

                this.keptLimit = DbConnectionScope.GetKeptLimit(connectionString);
                this.database = current;
            }

            return current;
        }
    }

    /// <summary>
    /// Opens a new connection with the connection string of the forum.
    /// </summary>
    /// <returns>
    /// The open connection; the caller has to dispose it.
    /// </returns>
    public virtual DatabaseConnection CreateConnectionOpen()
    {
        return this.Database.Open();
    }

    /// <summary>
    /// Opens a new connection with the connection string of the forum.
    /// </summary>
    /// <returns>
    /// The open connection; the caller has to dispose it.
    /// </returns>
    public virtual Task<DatabaseConnection> CreateConnectionOpenAsync()
    {
        return this.Database.OpenAsync();
    }

    /// <summary>
    /// Runs a function with an open connection. Without a transaction the connection of the request is used, or a new
    /// connection that is opened for the call and closed after it.
    /// </summary>
    /// <param name="execFunc">
    /// The function to run with the connection.
    /// </param>
    /// <param name="dbTransaction">
    /// The transaction the function joins (optional).
    /// </param>
    /// <typeparam name="T">
    /// The type of the result.
    /// </typeparam>
    /// <returns>
    /// The result of <paramref name="execFunc"/>.
    /// </returns>
    public virtual T Execute<T>(Func<IDbConnection, T> execFunc, IDbTransaction dbTransaction = null)
    {
        if (dbTransaction != null)
        {
            // does not close the connection of the transaction
            using var joined = this.Database.Wrap(dbTransaction.Connection, dbTransaction);

            return execFunc(joined);
        }

        if (DbConnectionScope.Current?.TryLend() is { } lease)
        {
            // the connection of the request
            using (lease)
            {
                var shared = lease.Open(this.CreateConnectionOpen);

                // a connection of its own for the command, which does not close the connection of the request
                using var db = this.Database.Wrap(shared);

                var leaseResult = execFunc(db);

                // a transaction that was left open: the connection is not used again
                if (db.CurrentTransaction == null)
                {
                    lease.Complete(this.keptLimit);
                }

                return leaseResult;
            }
        }

        using var connection = this.CreateConnectionOpen();

        return execFunc(connection);
    }

    /// <summary>
    /// Runs an asynchronous function with an open connection: the connection of the request, or a new connection that
    /// is opened for the call and closed after it.
    /// </summary>
    /// <param name="execFunc">
    /// The function to run with the connection.
    /// </param>
    /// <typeparam name="T">
    /// The type of the result.
    /// </typeparam>
    /// <returns>
    /// The result of <paramref name="execFunc"/>.
    /// </returns>
    public async virtual Task<T> ExecuteAsync<T>(Func<IDbConnection, Task<T>> execFunc)
    {
        if (DbConnectionScope.Current?.TryLend() is { } lease)
        {
            // the connection of the request
            using (lease)
            {
                var shared = await lease.OpenAsync(this.CreateConnectionOpenAsync);

                // a connection of its own for the command, which does not close the connection of the request
                using var db = this.Database.Wrap(shared);

                var leaseResult = await execFunc(db);

                // a transaction that was left open: the connection is not used again
                if (db.CurrentTransaction == null)
                {
                    lease.Complete(this.keptLimit);
                }

                return leaseResult;
            }
        }

        using var connection = await this.CreateConnectionOpenAsync();

        return await execFunc(connection);
    }

    /// <summary>
    /// Creates a command with the configured command timeout and the parameters; <c>{databaseOwner}</c> and
    /// <c>{objectQualifier}</c> in the command text are replaced with the configured values.
    /// </summary>
    /// <param name="sql">
    /// The command text.
    /// </param>
    /// <param name="commandType">The command type.</param>
    /// <param name="parameters">
    /// The parameters (optional).
    /// </param>
    /// <returns>
    /// The command (without connection).
    /// </returns>
    public virtual IDbCommand GetCommand(
        string sql, CommandType commandType, IEnumerable<KeyValuePair<string, object>> parameters = null)
    {
        var cmd = this.DbProviderFactory.CreateCommand();
        parameters = parameters.IfNullEmpty();

        cmd!.CommandTimeout = Config.SqlCommandTimeout;
        cmd.CommandType = commandType;

        cmd.CommandText = sql;

        // map parameters for this command...
        this.MapParameters(cmd, parameters);

        return cmd.ReplaceCommandText();
    }

    /// <summary>
    /// Adds the parameters to the command.
    /// </summary>
    /// <param name="cmd">
    /// The command.
    /// </param>
    /// <param name="parameters">
    /// The parameters (name and value).
    /// </param>
    protected virtual void MapParameters(IDbCommand cmd, IEnumerable<KeyValuePair<string, object>> parameters)
    {
        var keyValuePairs = parameters.ToList();

        ArgumentNullException.ThrowIfNull(cmd);
        ArgumentNullException.ThrowIfNull(keyValuePairs);

        // add all/any parameters...
        keyValuePairs.ForEach(cmd.AddParam);
    }
}
