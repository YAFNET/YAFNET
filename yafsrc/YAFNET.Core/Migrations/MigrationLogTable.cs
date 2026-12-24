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
namespace YAF.Core.Migrations;

using System.Data;

using YAF.Orm;

/// <summary>
/// The migration table of the migrator (the migrations that ran with their description).
/// </summary>
public static class MigrationLogTable
{
    /// <summary>
    /// Creates the migration table if it does not exist yet and widens its Description column on MySQL: older
    /// versions created it as VARCHAR(255) there, a longer description of a migration stopped the install or the upgrade
    /// (SQL Server, PostgreSQL and SQLite create a long enough column).
    /// </summary>
    /// <param name="db">The database connection.</param>
    /// <returns>Whether the Description column was widened.</returns>
    public static bool Prepare(IDbConnection db)
    {
        db.CreateTableIfNotExists<MigrationRecord>();

        var dialect = db.GetDialect();

        if (dialect.Kind != DatabaseKind.MySql)
        {
            return false;
        }

        // null: unlimited
        if (db.ColumnMaxLength<MigrationRecord>(x => x.Description) is null or > 255)
        {
            return false;
        }

        db.Execute(
            $"ALTER TABLE {dialect.QuoteTable<MigrationRecord>()} MODIFY {dialect.QuoteName(nameof(MigrationRecord.Description))} TEXT NULL");

        return true;
    }
}
