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
using System.Text;

using ServiceStack.DataAnnotations;

using YAF.Types.Models;

/// <summary>
/// Migration 01: creates the initial database.
/// </summary>
[Description("Create Initial Database")]
public class Migration01 : MigrationBase
{
    /// <summary>
    /// Creates all tables of the forum and the identity tables; on MySQL all tables get the utf8mb4 character set.
    /// </summary>
    public override void Up()
    {
        this.Db.CreateTable<Board>();
        this.Db.CreateTable<Rank>();
        this.Db.CreateTable<User>();
        this.Db.CreateTable<Category>();
        this.Db.CreateTable<Forum>();
        this.Db.CreateTable<Topic>();
        this.Db.CreateTable<Message>();
        this.Db.CreateTable<Thanks>();
        this.Db.CreateTable<Buddy>();
        this.Db.CreateTable<UserAlbum>();
        this.Db.CreateTable<UserAlbumImage>();
        this.Db.CreateTable<Active>();
        this.Db.CreateTable<ActiveAccess>();
        this.Db.CreateTable<Activity>();
        this.Db.CreateTable<AdminPageUserAccess>();
        this.Db.CreateTable<Group>();
        this.Db.CreateTable<BannedIP>();
        this.Db.CreateTable<BannedName>();
        this.Db.CreateTable<BannedEmail>();
        this.Db.CreateTable<BannedUserAgent>();
        this.Db.CreateTable<BannedCountry>();
        this.Db.CreateTable<CheckEmail>();
        this.Db.CreateTable<Poll>();
        this.Db.CreateTable<Choice>();
        this.Db.CreateTable<PollVote>();
        this.Db.CreateTable<AccessMask>();
        this.Db.CreateTable<ForumAccess>();
        this.Db.CreateTable<MessageHistory>();
        this.Db.CreateTable<MessageReported>();
        this.Db.CreateTable<MessageReportedAudit>();
        this.Db.CreateTable<WatchForum>();
        this.Db.CreateTable<WatchTopic>();
        this.Db.CreateTable<Attachment>();
        this.Db.CreateTable<UserGroup>();
        this.Db.CreateTable<UserForum>();
        this.Db.CreateTable<PrivateMessage>();
        this.Db.CreateTable<ReplaceWords>();
        this.Db.CreateTable<SpamWords>();
        this.Db.CreateTable<Registry>();
        this.Db.CreateTable<EventLog>();
        this.Db.CreateTable<BBCode>();
        this.Db.CreateTable<Medal>();
        this.Db.CreateTable<GroupMedal>();
        this.Db.CreateTable<UserMedal>();
        this.Db.CreateTable<Achievement>();
        this.Db.CreateTable<UserAchievement>();
        this.Db.CreateTable<Draft>();
        this.Db.CreateTable<Bookmark>();
        this.Db.CreateTable<UserWarning>();
        this.Db.CreateTable<UserNote>();
        this.Db.CreateTable<CannedReply>();
        this.Db.CreateTable<ModerationAction>();
        this.Db.CreateTable<SettingsVersion>();
        this.Db.CreateTable<SettingsChange>();
        this.Db.CreateTable<MailQueue>();
        this.Db.CreateTable<ScheduledTopic>();
        this.Db.CreateTable<TopicEvent>();
        this.Db.CreateTable<EventAttendee>();
        this.Db.CreateTable<IgnoreUser>();
        this.Db.CreateTable<TopicReadTracking>();
        this.Db.CreateTable<ForumReadTracking>();
        this.Db.CreateTable<ReputationVote>();
        this.Db.CreateTable<Tag>();
        this.Db.CreateTable<TopicTag>();
        this.Db.CreateTable<ProfileDefinition>();
        this.Db.CreateTable<ProfileCustom>();
        this.Db.CreateTable<DeviceSubscription>();

        // Create Identity tables
        this.Db.CreateTable<AspNetUsers>();
        this.Db.CreateTable<AspNetRoles>();
        this.Db.CreateTable<AspNetUserClaims>();
        this.Db.CreateTable<AspNetUserLogins>();
        this.Db.CreateTable<AspNetUserRoles>();
        this.Db.CreateTable<AspNetUserPasskeys>();

        // define COLLATION for mysql
        if (OrmLiteConfig.DialectProvider.SQLServerName() != "MySQL")
        {
            return;
        }

        this.Db.ExecuteSql($"ALTER TABLE {this.Db.GetTableName<Topic>()} CONVERT TO CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;");
        this.Db.ExecuteSql($"ALTER TABLE {this.Db.GetTableName<Topic>()} MODIFY Topic TEXT CHARSET utf8mb4;");

        ConvertToUtf8Mb4(this.Db, this.MigrationLog);
    }

    /// <summary>
    /// MySQL: every table of the forum gets the character set utf8mb4 (collation utf8mb4_unicode_ci, as the topics).
    /// The string columns were created as NVARCHAR, which is always utf8mb3 in MySQL and MariaDB: a text with an
    /// emoji or another character outside of the Basic Multilingual Plane (e.g. a topic name in the subject of a
    /// mail, a user name, a description) could not be saved ("Incorrect string value"). Only the tables with a
    /// column of another character set or collation are converted. A column that a foreign key uses can not be
    /// changed (also not with FOREIGN_KEY_CHECKS = 0 in MariaDB): the foreign keys on string columns (the user and
    /// role ids of the identity tables) are dropped before and added again after the conversion. A table that can not
    /// be converted (e.g. two values of a unique column are equal in the new collation) is kept and named in the log
    /// of the migration.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="log">The log of the migration.</param>
    internal static void ConvertToUtf8Mb4(IDbConnection db, StringBuilder log)
    {
        // the tables of the forum start with the object qualifier (e.g. yaf_)
        var topicTable = db.GetTableName<Topic>();
        var prefix = $"{topicTable[..^nameof(Topic).Length].Replace("_", "\\_")}%";

        var tables = db.Column<string>(
            """
            SELECT DISTINCT TABLE_NAME FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME LIKE @prefix AND CHARACTER_SET_NAME IS NOT NULL
            AND (CHARACTER_SET_NAME <> 'utf8mb4' OR COLLATION_NAME <> 'utf8mb4_unicode_ci')
            """,
            new { prefix });

        if (tables.Count == 0)
        {
            return;
        }

        // the foreign keys on string columns, with the columns in the order of the key
        var keys = db.Select<(string Table, string Name, string Column, string ReferencedTable, string ReferencedColumn, string UpdateRule, string DeleteRule)>(
            """
            SELECT k.TABLE_NAME, k.CONSTRAINT_NAME, k.COLUMN_NAME, k.REFERENCED_TABLE_NAME, k.REFERENCED_COLUMN_NAME,
                   r.UPDATE_RULE, r.DELETE_RULE
            FROM information_schema.KEY_COLUMN_USAGE k
            JOIN information_schema.REFERENTIAL_CONSTRAINTS r
                ON r.CONSTRAINT_SCHEMA = k.CONSTRAINT_SCHEMA AND r.CONSTRAINT_NAME = k.CONSTRAINT_NAME
                AND r.TABLE_NAME = k.TABLE_NAME
            JOIN information_schema.COLUMNS c
                ON c.TABLE_SCHEMA = k.TABLE_SCHEMA AND c.TABLE_NAME = k.TABLE_NAME AND c.COLUMN_NAME = k.COLUMN_NAME
            WHERE k.TABLE_SCHEMA = DATABASE() AND k.TABLE_NAME LIKE @prefix AND k.REFERENCED_TABLE_NAME IS NOT NULL
            AND c.CHARACTER_SET_NAME IS NOT NULL
            ORDER BY k.TABLE_NAME, k.CONSTRAINT_NAME, k.ORDINAL_POSITION
            """,
            new { prefix })
            .GroupBy(k => (k.Table, k.Name))
            .Select(
                g => (
                    g.Key.Table,
                    g.Key.Name,
                    Columns: string.Join(", ", g.Select(k => $"`{k.Column}`")),
                    ReferencedTable: g.First().ReferencedTable,
                    ReferencedColumns: string.Join(", ", g.Select(k => $"`{k.ReferencedColumn}`")),
                    g.First().UpdateRule,
                    g.First().DeleteRule))
            .ToList();

        db.ExecuteSql("SET FOREIGN_KEY_CHECKS = 0;");

        try
        {
            foreach (var key in keys)
            {
                db.ExecuteSql($"ALTER TABLE `{key.Table}` DROP FOREIGN KEY `{key.Name}`;");
            }

            foreach (var table in tables)
            {
                try
                {
                    db.ExecuteSql($"ALTER TABLE `{table}` CONVERT TO CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;");
                }
                catch (Exception ex)
                {
                    log.AppendLine($"The table {table} could not be converted to utf8mb4: {ex.Message}");
                }
            }

            foreach (var key in keys)
            {
                try
                {
                    db.ExecuteSql(
                        $"ALTER TABLE `{key.Table}` ADD CONSTRAINT `{key.Name}` FOREIGN KEY ({key.Columns}) REFERENCES `{key.ReferencedTable}` ({key.ReferencedColumns}) ON UPDATE {key.UpdateRule} ON DELETE {key.DeleteRule};");
                }
                catch (Exception ex)
                {
                    // e.g. one of the two tables could not be converted
                    log.AppendLine($"The foreign key {key.Name} could not be added again: {ex.Message}");
                }
            }
        }
        finally
        {
            db.ExecuteSql("SET FOREIGN_KEY_CHECKS = 1;");
        }
    }
}