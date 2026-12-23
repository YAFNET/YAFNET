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

/// <summary>
/// The Database Information Interface
/// </summary>
public interface IDbInformation
{
    /// <summary>
    /// Gets or sets the DB Connection String
    /// </summary>
    Func<string> ConnectionString { get; set; }

    /// <summary>
    /// Gets the DB Provider Name
    /// </summary>
    string ProviderName { get; }

    /// <summary>
    ///     Gets the YAF Provider Upgrade script list
    /// </summary>
    IEnumerable<string> IdentityUpgradeScripts { get; }

    /// <summary>
    /// Gets the DB Connection Parameters.
    /// </summary>
    IDbConnectionParam[] DbConnectionParameters();

    /// <summary>
    /// Builds a connection string.
    /// </summary>
    /// <param name="parameters">The Connection Parameters</param>
    /// <returns>Returns the Connection String</returns>
    string BuildConnectionString(IEnumerable<IDbConnectionParam> parameters);

    /// <summary>
    /// Create Table Views
    /// </summary>
    /// <param name="dbAccess">
    /// The database access.
    /// </param>
    /// <param name="db">
    /// The open connection.
    /// </param>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    bool CreateViews(IDbAccess dbAccess, IDbConnection db);

    /// <summary>
    /// Create Indexes on Table Views
    /// </summary>
    /// <param name="dbAccess">
    /// The database access.
    /// </param>
    /// <param name="db">
    /// The open connection.
    /// </param>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    bool CreateIndexViews(IDbAccess dbAccess, IDbConnection db);

    /// <summary>
    /// Gets the statement that reads the version of the database server.
    /// </summary>
    /// <returns>The SQL, it returns one text.</returns>
    string GetVersionSql();

    /// <summary>
    /// Gets the statement that reads the size of the database.
    /// </summary>
    /// <returns>The SQL, it returns the size in MB.</returns>
    string GetDatabaseSizeSql();

    /// <summary>
    /// Gets the statement that reads the fragmentation of the tables or indexes.
    /// </summary>
    /// <returns>The SQL, or <c>null</c> if the database does not support it.</returns>
    string GetFragmentationInfoSql();

    /// <summary>
    /// Gets the statement that frees the unused space of the database.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <returns>The SQL, or <c>null</c> if the database does not support it.</returns>
    string GetShrinkDatabaseSql(string databaseName);

    /// <summary>
    /// Gets the statement that builds the indexes again.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <param name="objectQualifier">The start of the table names of the forum (e.g. <c>yaf_</c>).</param>
    /// <returns>The SQL, or <c>null</c> if the database does not support it.</returns>
    string GetReIndexDatabaseSql(string databaseName, string objectQualifier);

    /// <summary>
    /// Gets the statement that changes the recovery mode of the database.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <param name="recoveryMode">The recovery mode: FULL, SIMPLE or BULK_LOGGED.</param>
    /// <returns>The SQL, or <c>null</c> if the database has no recovery mode.</returns>
    string GetChangeRecoveryModeSql(string databaseName, string recoveryMode);
}