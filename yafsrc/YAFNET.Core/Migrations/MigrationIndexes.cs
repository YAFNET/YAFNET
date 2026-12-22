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

using System;
using System.Data;
using System.Linq;

using ServiceStack.DataAnnotations;

/// <summary>
/// The indexes of the models for the migrations.
/// </summary>
public static class MigrationIndexes
{
    /// <summary>
    /// Creates the indexes of the model that aren't in the database. An index of the database on the same columns under
    /// another name (e.g. IX_yaf_User_ProviderUserKey of YAF.NET 1.x) is replaced by the index of the model, the index
    /// isn't there twice. The indexes are compared without the schema diff: on PostgreSQL it reads the columns with a
    /// second connection, which waited for the lock of a table the migration changed (e.g. a new column of Activity)
    /// until the command timed out.
    /// </summary>
    /// <typeparam name="T">The model of the table.</typeparam>
    /// <param name="db">The connection of the migration.</param>
    public static void CreateMissing<T>(IDbConnection db)
    {
        ArgumentNullException.ThrowIfNull(db);

        var dialect = db.GetDialectProvider();
        var dbIndexes = dialect.GetTableIndexes(db, new TableRef(typeof(T)));

        if (dbIndexes == null)
        {
            return;
        }

        foreach (var sql in dialect.ToCreateIndexStatements(typeof(T)).Distinct())
        {
            var modelIndex = IndexSchema.Parse(sql);

            if (modelIndex?.Name == null
                || dbIndexes.Exists(index => string.Equals(index.Name, modelIndex.Name, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var oldIndex = dbIndexes.Find(
                index => index is { IsConstraint: false, IsPrimaryKey: false, Where: null } && index.Include.Count == 0
                         && index.IsUnique == modelIndex.IsUnique
                         && index.Columns.SequenceEqual(modelIndex.Columns, StringComparer.OrdinalIgnoreCase));

            if (oldIndex != null)
            {
                db.DropIndex<T>(oldIndex.Name);
            }

            db.ExecuteSql(sql);
        }
    }
}
