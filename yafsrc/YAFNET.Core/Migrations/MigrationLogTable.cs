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
namespace YAF.Core.Migrations;

using System.Data;

using ServiceStack.OrmLite;

/// <summary>
/// The migration table of the migrator (the migrations that ran with their description).
/// </summary>
public static class MigrationLogTable
{
    /// <summary>
    /// Creates the migration table if it does not exist yet and widens its Description column on MySQL: OrmLite
    /// creates it as VARCHAR(255) there, a longer description of a migration stopped the install or the upgrade
    /// (SQL Server, PostgreSQL and SQLite create a long enough column).
    /// </summary>
    /// <param name="db">The database connection.</param>
    /// <returns>Whether the Description column was widened.</returns>
    public static bool Prepare(IDbConnection db)
    {
        Migrator.Init(db);

        var dialect = db.GetDialectProvider();

        if (dialect.Kind != DbKind.MySql)
        {
            return false;
        }

        var modelDef = typeof(Migration).GetModelMetadata();

        var length = db.Scalar<long?>(
            "SELECT CHARACTER_MAXIMUM_LENGTH FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND COLUMN_NAME = @column",
            new { table = dialect.NamingStrategy.GetTableName(modelDef), column = nameof(Migration.Description) });

        if (length is null or > 255)
        {
            return false;
        }

        db.ExecuteSql(
            $"ALTER TABLE {dialect.GetQuotedTableName(modelDef)} MODIFY {dialect.GetQuotedColumnName(nameof(Migration.Description))} TEXT NULL");

        return true;
    }
}
