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
    /// Runs a function with a command. Without a transaction the command uses its own connection when that is open,
    /// otherwise a new connection that is opened for the call and closed after it.
    /// </summary>
    /// <param name="execFunc">
    /// The function to run with the command.
    /// </param>
    /// <param name="cmd">
    /// The command (<see langword="null"/>: a new empty text command).
    /// </param>
    /// <param name="dbTransaction">
    /// The transaction the command joins (optional).
    /// </param>
    /// <typeparam name="T">
    /// The type of the result.
    /// </typeparam>
    /// <returns>
    /// The result of <paramref name="execFunc"/>.
    /// </returns>
    public virtual T Execute<T>(Func<IDbCommand, T> execFunc, IDbCommand cmd = null, IDbTransaction dbTransaction = null)
    {
        var command = cmd ?? this.GetCommand(string.Empty, CommandType.Text);

        T result;

        if (dbTransaction == null)
        {
            if (command.Connection is { State: ConnectionState.Open })
            {
                result = execFunc(command);
            }
            else
            {
                using var connection = this.CreateConnectionOpen();
                // get an open connection
                command.Connection = connection;

                result = execFunc(command);

                connection.Close();
            }
        }
        else
        {
            command.Populate(dbTransaction);

            result = execFunc(command);
        }

        return result;
    }

    /// <summary>
    /// Runs an asynchronous function with a new open connection and closes the connection after it.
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
        using var connection = await this.CreateConnectionOpenAsync();

        var result = await execFunc(connection);

        connection.Close();

        return result;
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