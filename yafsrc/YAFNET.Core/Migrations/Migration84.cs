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

using System;

using YAF.Orm;

using System.Data;
using System.Threading.Tasks;

using YAF.Core.Context;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Migration 84: changes the primary key of the TopicTag table to the tag and the topic.
/// </summary>
public class Migration84 : IRepositoryMigration, IHaveServiceLocator
{
    /// <summary>
    /// Upgrades the TopicTag table.
    /// </summary>
    /// <param name="dbAccess">
    ///     The Database access.
    /// </param>
    public Task MigrateDatabaseAsync(IDbAccess dbAccess)
    {
        dbAccess.Execute(
            db =>
            {
                UpgradeTable(this.GetRepository<TopicTag>(), db);

                ///////////////////////////////////////////////////////////

                return true;
            });

        return Task.CompletedTask;
    }

    /// <summary>
    /// Upgrades the TopicTag table: the primary key becomes the tag id and the topic id (SQLite: the table is created
    /// again with its rows).
    /// </summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<TopicTag> repository, IDbConnection db)
    {
        ArgumentNullException.ThrowIfNull(repository);

        if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
        {
            var table = db.GetDialect().QuoteTable<TopicTag>();

            // the table had no key, so a tag could be saved twice for a topic
            db.Execute(
                $"DELETE FROM {table} WHERE rowid NOT IN (SELECT MIN(rowid) FROM {table} GROUP BY TagID, TopicID)");

            db.RebuildTable<TopicTag>();
        }
        else
        {
            db.DropPrimaryKey<TopicTag>();

            try
            {
                db.AddCompositePrimaryKey<TopicTag>(x => new { x.TagID, x.TopicID });
            }
            catch (Exception)
            {
                // Ignore here
            }
        }
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    /// <value>The service locator.</value>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;
}