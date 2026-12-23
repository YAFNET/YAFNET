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

namespace YAF.Types.Interfaces.Data;

using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;

/// <summary>
///     Gives access to the database of a data provider (connections and commands).
/// </summary>
public interface IDbAccess
{
    /// <summary>
    ///     Gets the database information
    /// </summary>
    IDbInformation Information { get; }

    /// <summary>
    ///     Gets the ADO.NET provider factory of the database.
    /// </summary>
    DbProviderFactory DbProviderFactory { get; }

    /// <summary>
    ///     Gets the SQL dialect of the database, with the table names of the forum.
    /// </summary>
    Dialect Dialect { get; }

    /// <summary>
    ///     Gets the database with the current connection string (e.g. for the database migrations).
    /// </summary>
    Database Database { get; }

    /// <summary>
    /// Opens a new connection with the connection string of the forum.
    /// </summary>
    /// <returns>
    /// The open connection; the caller has to dispose it.
    /// </returns>
    DatabaseConnection CreateConnectionOpen();

    /// <summary>
    /// Opens a new connection with the connection string of the forum.
    /// </summary>
    /// <returns>
    /// The open connection; the caller has to dispose it.
    /// </returns>
    Task<DatabaseConnection> CreateConnectionOpenAsync();

    /// <summary>
    /// Runs a function with an open connection. Without a transaction the connection is closed after the call, or given
    /// back to the request.
    /// </summary>
    /// <param name="execFunc">
    /// The function that is run with the connection.
    /// </param>
    /// <param name="dbTransaction">
    /// The transaction (its connection is used), or <c>null</c>.
    /// </param>
    /// <typeparam name="T">
    /// The type of the result.
    /// </typeparam>
    /// <returns>
    /// The result of <paramref name="execFunc"/>.
    /// </returns>
    T Execute<T>(Func<IDbConnection, T> execFunc, IDbTransaction dbTransaction = null);

    /// <summary>
    /// Runs an async function with a new open connection, the connection is closed after it.
    /// </summary>
    /// <param name="execFunc">
    /// The function that is run with the connection.
    /// </param>
    /// <typeparam name="T">
    /// The type of the result.
    /// </typeparam>
    /// <returns>
    /// The result of <paramref name="execFunc"/>.
    /// </returns>
    Task<T> ExecuteAsync<T>(Func<IDbConnection, Task<T>> execFunc);

    /// <summary>
    /// Creates a command (without connection) with the command timeout of the configuration and the parameters.
    /// </summary>
    /// <param name="sql">
    /// The SQL Command.
    /// </param>
    /// <param name="commandType">
    /// The command type.
    /// </param>
    /// <param name="parameters">
    /// The parameters (name and value), or <c>null</c>.
    /// </param>
    /// <returns>
    /// The new command.
    /// </returns>
    IDbCommand GetCommand(
        string sql,
        CommandType commandType,
        IEnumerable<KeyValuePair<string, object>> parameters = null);
}