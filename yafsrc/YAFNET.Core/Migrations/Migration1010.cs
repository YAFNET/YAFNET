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

using YAF.Orm.Attributes;

using YAF.Types.Models;

/// <summary>
/// Migration 1010: adds the statuses of the topics.
/// </summary>
[Description("Adds the statuses the topics of a board can have (name, color and icon of the badge) and the status of a topic.")]
public class Migration1010 : MigrationBase
{
    /// <summary>
    /// Runs the changes of the migration.
    /// </summary>
    public override void Up()
    {
        // the table TopicStatus of old versions (1.9.6 - 2.x) was dropped in migration 80
        this.Db.CreateTableIfNotExists<TopicStatus>();

        if (this.Db.GetDialect().Kind == DatabaseKind.MySql)
        {
            // the string columns are created as utf8mb3 (NVARCHAR), a name with an emoji could not be saved
            this.Db.Execute(
                $"ALTER TABLE {this.Db.GetTableName<TopicStatus>()} CONVERT TO CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;");
        }

        if (!this.Db.ColumnExists<Topic>(x => x.StatusID))
        {
            this.Db.AddColumn<Topic>(x => x.StatusID);
        }
    }
}
