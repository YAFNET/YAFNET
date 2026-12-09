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
    /// Runs a function with a command. Without a transaction and an open connection of the command, an
    /// open connection is created for the call and closed after it.
    /// </summary>
    /// <param name="execFunc">
    /// The function that is run with the command.
    /// </param>
    /// <param name="cmd">
    /// The command, or <c>null</c> to use a new empty text command.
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
    T Execute<T>(Func<IDbCommand, T> execFunc, IDbCommand cmd = null, IDbTransaction dbTransaction = null);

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