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
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using ServiceStack.DataAnnotations;

using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// Migration 1008: removes the unique poll votes of YAF.NET 3.x, adds the missing keys of old SQL Server databases and
/// the tables and columns of the drafts, bookmarks, warnings, user notes, canned replies, mail queue, scheduled topics,
/// topic events, passkeys, moderation log, settings history, the auto-lock of topics, the product versions of forums and topics and the view permission of custom profile fields, deletes the
/// one-sided friendships, saves the board setting AllowUsersHidePollResults under its own name, converts the MySQL tables to utf8mb4 and
/// adds the indexes of the notifications, private messages and attachments of a user and of the user of a sign-in.
/// </summary>
[Description("Removes the unique poll votes of YAF.NET 3.x (a vote for each choice of a poll with multiple choices), adds the keys and unique indexes the databases of YAF.NET 1.x and 2.x (SQL Server) do not have, adds the drafts, the bookmarks, the warnings, the scheduled topics, the auto-lock of topics (forum settings), the versions of the product a forum is about and the version a topic applies to, the events of topics, the passkeys of the users and the notes of the moderators about users, the canned replies, the mail queue, the moderation log with the appeals of the members, the history of the settings, the view permission of the custom profile fields, deletes the friendships that were only removed for one of the two members, renames the board setting AllowViewPollVotesIfNoPollAcces to AllowUsersHidePollResults (the value is kept), converts the MySQL tables to the character set utf8mb4 (texts with emoji), adds the indexes of the notifications, the private messages and the attachments of a user and of the user of a sign-in (they were read through the whole table).")]
public class Migration1008 : MigrationBase
{
    /// <summary>
    /// The unique constraint (or the unique index in MySQL) of the poll votes on the poll and the user.
    /// </summary>
    private readonly static Regex PollVoteUnique = new(
        @"^UNIQUE\s*\(\s*(PollID\s*,\s*UserID|UserID\s*,\s*PollID)\s*\)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Runs the changes of the migration (the missing keys of old versions only on SQL Server).
    /// </summary>
    public override void Up()
    {
        this.DropPollVoteUnique();
        this.DeleteOneSidedFriendships();
        this.RenameHidePollResultsSetting();

        // version 4.1.1 created the achievements of the users without the index of their user
        this.CreateMissingIndexes<UserAchievement>();

        // the saved drafts of new topics and replies, the bookmarked posts, the warnings of the users, the scheduled
        // topics and the end of the priority of a topic
        this.Db.CreateTableIfNotExists<Draft>();
        this.Db.CreateTableIfNotExists<Bookmark>();
        this.Db.CreateTableIfNotExists<UserWarning>();
        this.Db.CreateTableIfNotExists<UserNote>();
        this.Db.CreateTableIfNotExists<CannedReply>();
        this.Db.CreateTableIfNotExists<MailQueue>();
        this.Db.CreateTableIfNotExists<ScheduledTopic>();
        this.Db.CreateTableIfNotExists<TopicEvent>();
        this.Db.CreateTableIfNotExists<EventAttendee>();
        this.Db.CreateTableIfNotExists<AspNetUserPasskeys>();
        this.Db.CreateTableIfNotExists<ModerationAction>();
        this.Db.CreateTableIfNotExists<SettingsVersion>();
        this.Db.CreateTableIfNotExists<SettingsChange>();

        // the notifications about moderation actions and appeals
        if (!this.Db.ColumnExists<Activity>(x => x.ModerationActionID))
        {
            this.Db.AddColumn<Activity>(x => x.ModerationActionID);
        }

        if (!this.Db.ColumnExists<Topic>(x => x.PriorityEnd))
        {
            this.Db.AddColumn<Topic>(x => x.PriorityEnd);
        }

        if (!this.Db.ColumnExists<Forum>(x => x.AutoLockDays))
        {
            this.Db.AddColumn<Forum>(x => x.AutoLockDays);
        }

        if (!this.Db.ColumnExists<Forum>(x => x.AutoLockSolvedDays))
        {
            this.Db.AddColumn<Forum>(x => x.AutoLockSolvedDays);
        }

        // the versions of the product of a forum and the version a topic applies to
        if (!this.Db.ColumnExists<Forum>(x => x.Versions))
        {
            this.Db.AddColumn<Forum>(x => x.Versions);
        }

        if (!this.Db.ColumnExists<Topic>(x => x.Version))
        {
            this.Db.AddColumn<Topic>(x => x.Version);
        }

        if (!this.Db.ColumnExists<ScheduledTopic>(x => x.Version))
        {
            this.Db.AddColumn<ScheduledTopic>(x => x.Version);
        }

        // who sees a custom profile field (default: everyone, as before)
        if (!this.Db.ColumnExists<ProfileDefinition>(x => x.ViewPermission))
        {
            this.Db.AddColumn<ProfileDefinition>(x => x.ViewPermission);
        }

        if (this.Db.GetDialectProvider().Kind == DbKind.SqlServer)
        {
            this.AddMissingKeysOfOldVersions();
        }

        if (OrmLiteConfig.DialectProvider.SQLServerName() == "MySQL")
        {
            // the string columns were utf8mb3 (NVARCHAR), a text with an emoji could not be saved
            Migration01.ConvertToUtf8Mb4(this.Db, this.MigrationLog);
        }

        // the notifications of a user (every topic view of a member), the private messages of a user, the attachments
        // of a user and of a post and the user of a sign-in were read through the whole table
        this.CreateMissingIndexes<Activity>();
        this.CreateMissingIndexes<PrivateMessage>();
        this.CreateMissingIndexes<Attachment>();
        this.CreateMissingIndexes<User>();
    }

    /// <summary>
    /// The board setting AllowUsersHidePollResults (the creator of a poll can hide its results) was saved under the
    /// old name "AllowViewPollVotesIfNoPollAcces" (the same setting, the same meaning of the value): the value of
    /// every board is saved under the name of the setting (a value already saved under the new name is kept) and the
    /// old row is deleted.
    /// </summary>
    private void RenameHidePollResultsSetting()
    {
        const string OldName = "allowviewpollvotesifnopollacces";
        const string NewName = "allowusershidepollresults";

        var oldRows = this.Db.Select<Registry>(r => r.Name.ToLower() == OldName);

        foreach (var row in oldRows)
        {
            var exists = row.BoardID.HasValue
                             ? this.Db.Exists<Registry>(r => r.Name.ToLower() == NewName && r.BoardID == row.BoardID.Value)
                             : this.Db.Exists<Registry>(r => r.Name.ToLower() == NewName && r.BoardID == null);

            if (!exists)
            {
                this.Db.Insert(new Registry { BoardID = row.BoardID, Name = NewName, Value = row.Value });
            }
        }

        this.Db.Delete<Registry>(r => r.Name.ToLower() == OldName);
    }

    /// <summary>
    /// A friendship is stored for both members (two approved rows). Removing a friend deleted only the row of the
    /// member who removed the friend, the other member still listed the removed friend as a friend: the approved rows
    /// without the row of the other member are deleted.
    /// </summary>
    private void DeleteOneSidedFriendships()
    {
        var dialect = this.Db.GetDialectProvider();
        var buddies = this.Db.GetQuotedTableName<Buddy>();
        var id = dialect.GetQuotedColumnName(nameof(Buddy.ID));
        var fromUser = dialect.GetQuotedColumnName(nameof(Buddy.FromUserID));
        var toUser = dialect.GetQuotedColumnName(nameof(Buddy.ToUserID));
        var approved = dialect.GetQuotedColumnName(nameof(Buddy.Approved));

        // selected first: MySQL does not delete from a table that its subquery reads
        var ids = this.Db.Column<int>(
            $"""
             SELECT a.{id} FROM {buddies} a
             WHERE a.{approved} = @approved AND NOT EXISTS (
                 SELECT 1 FROM {buddies} b WHERE b.{fromUser} = a.{toUser} AND b.{toUser} = a.{fromUser})
             """,
            new { approved = true });

        foreach (var chunk in ids.Chunk(500))
        {
            this.Db.DeleteByIds<Buddy>(chunk);
        }
    }

    /// <summary>
    /// Creates the indexes of the model that aren't in the database. An index of the database on the same columns under
    /// another name (e.g. IX_yaf_User_ProviderUserKey of YAF.NET 1.x) is replaced by the index of the model, the index
    /// isn't there twice. The indexes are compared without the schema diff: on PostgreSQL it reads the columns with a
    /// second connection, which waited for the lock of a table the migration changed (e.g. a new column of Activity)
    /// until the command timed out.
    /// </summary>
    /// <typeparam name="T">The model of the table.</typeparam>
    private void CreateMissingIndexes<T>()
    {
        var dialect = this.Db.GetDialectProvider();
        var dbIndexes = dialect.GetTableIndexes(this.Db, new TableRef(typeof(T)));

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
                this.Db.DropIndex<T>(oldIndex.Name);
            }

            this.Db.ExecuteSql(sql);
        }
    }

    /// <summary>
    /// YAF.NET 3.x created the poll votes with a unique constraint on the poll and the user, the current version
    /// saves a vote for each choice of a poll with multiple choices: the second choice of a user failed.
    /// </summary>
    private void DropPollVoteUnique()
    {
        var changes = this.Db.GetSchemaDiff<PollVote>().Changes
            .Where(c => c.Type is SchemaChangeType.DropConstraint or SchemaChangeType.IndexNotInModel
                        && c.DatabaseColumn != null
                        && PollVoteUnique.IsMatch(c.DatabaseColumn))
            .ToList();

        foreach (var change in changes)
        {
            if (change.Type == SchemaChangeType.IndexNotInModel)
            {
                // MySQL: the unique constraint is a unique index
                this.Db.DropIndex<PollVote>(change.Name);
            }
            else if (change.Sql != null)
            {
                this.Db.ExecuteSql(change.Sql);
            }
        }

        // SQLite: the constraint is a part of the table, the table is created again from the model
        if (changes.Exists(c => c.Sql == null && c.Type == SchemaChangeType.DropConstraint))
        {
            this.Db.RebuildTable<PollVote>();
        }
    }

    /// <summary>
    /// The tables of YAF.NET 1.x and 2.x (SQL Server only) did not get the keys and unique indexes of a new install.
    /// Each is only added when the data allows it: duplicates and rows of deleted users, forums or topics are only
    /// removed from the tables without content (role memberships, read tracking, active users).
    /// </summary>
    private void AddMissingKeysOfOldVersions()
    {
        var users = this.Db.GetTableName<User>();
        var forums = this.Db.GetTableName<Forum>();
        var topics = this.Db.GetTableName<Topic>();
        var medals = this.Db.GetTableName<Medal>();
        var groups = this.Db.GetTableName<YAF.Types.Models.Group>();

        // 2.x: the role memberships had no keys (the memberships of a deleted user or role stayed)
        var userRoles = this.Db.GetTableName<AspNetUserRoles>();
        var aspNetUsers = this.Db.GetTableName<AspNetUsers>();
        var aspNetRoles = this.Db.GetTableName<AspNetRoles>();

        this.DeleteOrphans(userRoles, "UserId", aspNetUsers, "Id");
        this.DeleteOrphans(userRoles, "RoleId", aspNetRoles, "Id");
        this.AddPrimaryKey(userRoles, ["UserId", "RoleId"], true);
        this.AddForeignKey(userRoles, "UserId", aspNetUsers, "Id", "CASCADE");
        this.AddForeignKey(userRoles, "RoleId", aspNetRoles, "Id", "CASCADE");

        // 2.x: the user names are NVARCHAR(MAX) NULL, which can not be indexed (2.x allowed 256 characters)
        if (this.Db.Scalar<int>(
                $"""
                 SELECT COUNT(*) FROM sys.columns
                 WHERE object_id = OBJECT_ID(N'[{aspNetUsers}]') AND name = 'UserName' AND (max_length = -1 OR is_nullable = 1)
                 AND NOT EXISTS (SELECT 1 FROM [{aspNetUsers}] WHERE UserName IS NULL OR LEN(UserName) > 256)
                 AND NOT EXISTS (
                     SELECT 1 FROM sys.index_columns ic
                     JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                     WHERE ic.object_id = OBJECT_ID(N'[{aspNetUsers}]') AND c.name = 'UserName')
                 """) > 0)
        {
            this.Db.ExecuteSql($"ALTER TABLE [{aspNetUsers}] ALTER COLUMN UserName NVARCHAR(256) NOT NULL");
        }

        this.AddUnique(aspNetUsers, "uidx_aspnetusers_username", "UserName", true);
        this.AddUnique(aspNetRoles, "uidx_aspnetroles_name", "Name", true);

        var checkEmail = this.Db.GetTableName<CheckEmail>();

        this.AddUnique(checkEmail, $"UC_{checkEmail}_Hash", "Hash", false);
        this.AddUnique(forums, $"UC_{forums}_CategoryID_Name", "CategoryID, Name", false);
        this.AddUnique(groups, $"UC_{groups}_BoardID_Name", "BoardID, Name", false);

        // 1.x: the read tracking, the active users, the medals, the edit history, the reports and the reputation
        // votes had no primary keys (the read tracking and the votes had unique constraints instead), and no
        // foreign keys
        var forumRead = this.Db.GetTableName<ForumReadTracking>();
        var topicRead = this.Db.GetTableName<TopicReadTracking>();

        this.DeleteOrphans(forumRead, "UserID", users, "UserID");
        this.DeleteOrphans(forumRead, "ForumID", forums, "ForumID");
        this.AddPrimaryKey(forumRead, ["UserID", "ForumID"], true);
        this.AddForeignKey(forumRead, "UserID", users, "UserID");
        this.AddForeignKey(forumRead, "ForumID", forums, "ForumID");

        this.DeleteOrphans(topicRead, "UserID", users, "UserID");
        this.DeleteOrphans(topicRead, "TopicID", topics, "TopicID");
        this.AddPrimaryKey(topicRead, ["UserID", "TopicID"], true);
        this.AddForeignKey(topicRead, "UserID", users, "UserID");
        this.AddForeignKey(topicRead, "TopicID", topics, "TopicID");

        this.AddPrimaryKey(this.Db.GetTableName<ActiveAccess>(), ["UserID", "ForumID"], true);

        var groupMedal = this.Db.GetTableName<GroupMedal>();
        var userMedal = this.Db.GetTableName<UserMedal>();

        this.AddPrimaryKey(groupMedal, ["MedalID", "GroupID"], false);
        this.AddForeignKey(groupMedal, "GroupID", groups, "GroupID");
        this.AddForeignKey(groupMedal, "MedalID", medals, "MedalID");

        this.AddPrimaryKey(userMedal, ["MedalID", "UserID"], false);
        this.AddForeignKey(userMedal, "UserID", users, "UserID");
        this.AddForeignKey(userMedal, "MedalID", medals, "MedalID");

        this.AddPrimaryKey(this.Db.GetTableName<MessageHistory>(), ["MessageID", "Edited"], false);

        var reported = this.Db.GetTableName<MessageReported>();
        var audit = this.Db.GetTableName<MessageReportedAudit>();

        this.AddPrimaryKey(reported, ["MessageID"], false);
        this.AddPrimaryKey(audit, ["LogID"], false);
        this.AddForeignKey(audit, "MessageID", reported, "MessageID");

        var reputation = this.Db.GetTableName<ReputationVote>();

        this.AddPrimaryKey(reputation, ["ReputationFromUserID", "ReputationToUserID"], false);
        this.AddForeignKey(reputation, "ReputationFromUserID", users, "UserID");
        this.AddForeignKey(reputation, "ReputationToUserID", users, "UserID");

        this.AddForeignKey(this.Db.GetTableName<Attachment>(), "UserID", users, "UserID");
    }

    /// <summary>
    /// Deletes the rows whose column has no row in the other table (e.g. of a deleted user).
    /// </summary>
    private void DeleteOrphans(string table, string column, string foreignTable, string foreignColumn)
    {
        if (this.HasForeignKey(table, column))
        {
            return;
        }

        this.Db.ExecuteSql(
            $"DELETE FROM [{table}] WHERE [{column}] IS NOT NULL AND [{column}] NOT IN (SELECT [{foreignColumn}] FROM [{foreignTable}])");
    }

    /// <summary>
    /// Adds the primary key (with the name of a new install) when the table has none and the columns allow it,
    /// and drops a unique constraint on the same columns (the key of older versions).
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="keyColumns">The columns of the key.</param>
    /// <param name="deleteDuplicates">If rows with the same key are deleted (one is kept), or the key is not added.</param>
    private void AddPrimaryKey(string table, string[] keyColumns, bool deleteDuplicates)
    {
        if (this.HasPrimaryKey(table))
        {
            return;
        }

        var columnList = string.Join(", ", keyColumns.Select(c => $"[{c}]"));

        // the columns of a primary key can not be NULL
        var nullable = this.Db.Scalar<int>(
            $"""
             SELECT COUNT(*) FROM sys.columns
             WHERE object_id = OBJECT_ID(N'[{table}]') AND is_nullable = 1 AND name IN ({string.Join(", ", keyColumns.Select(c => $"'{c}'"))})
             """);

        if (nullable > 0)
        {
            return;
        }

        if (this.Db.Scalar<int>(
                $"SELECT COUNT(*) FROM (SELECT 1 AS x FROM [{table}] GROUP BY {columnList} HAVING COUNT(*) > 1) d") > 0)
        {
            if (!deleteDuplicates)
            {
                return;
            }

            this.Db.ExecuteSql(
                $"""
                 WITH Duplicates AS (
                     SELECT ROW_NUMBER() OVER (PARTITION BY {columnList} ORDER BY {columnList}) AS RowNumber
                     FROM [{table}])
                 DELETE FROM Duplicates WHERE RowNumber > 1
                 """);
        }

        // the unique constraints and indexes on the same columns (any name), the primary key replaces them
        var uniques = this.UniqueIndexes(table).Where(u => u.Columns == ColumnKey(keyColumns)).ToList();

        foreach (var (name, isConstraint, _) in uniques)
        {
            this.Db.ExecuteSql(
                isConstraint
                    ? $"ALTER TABLE [{table}] DROP CONSTRAINT [{name}]"
                    : $"DROP INDEX [{name}] ON [{table}]");
        }

        // without CLUSTERED: the key is clustered, unless the table has a clustered index already (e.g. one that was
        // created by the admin), a table can only have one
        this.Db.ExecuteSql($"ALTER TABLE [{table}] ADD CONSTRAINT [PK_{table}] PRIMARY KEY ({columnList})");
    }

    /// <summary>
    /// Checks whether the table has a primary key.
    /// </summary>
    private bool HasPrimaryKey(string table)
    {
        return this.Db.Scalar<int>(
                   $"SELECT COUNT(*) FROM sys.key_constraints WHERE type = 'PK' AND parent_object_id = OBJECT_ID(N'[{table}]')")
               > 0;
    }

    /// <summary>
    /// Checks whether the column alone is the primary key or unique, only then a foreign key can point to it.
    /// </summary>
    private bool IsKey(string table, string column)
    {
        return this.Db.Scalar<int>(
                   $"""
                    SELECT COUNT(*) FROM sys.indexes i
                    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
                    JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                    WHERE i.object_id = OBJECT_ID(N'[{table}]') AND i.is_unique = 1 AND i.has_filter = 0 AND c.name = '{column}'
                    AND NOT EXISTS (
                        SELECT 1 FROM sys.index_columns o
                        WHERE o.object_id = i.object_id AND o.index_id = i.index_id AND o.is_included_column = 0 AND o.column_id <> ic.column_id)
                    """)
               > 0;
    }

    /// <summary>
    /// Checks whether the column has a foreign key (any name).
    /// </summary>
    private bool HasForeignKey(string table, string column)
    {
        return this.Db.Scalar<int>(
                   $"""
                    SELECT COUNT(*) FROM sys.foreign_key_columns fk
                    JOIN sys.columns c ON c.object_id = fk.parent_object_id AND c.column_id = fk.parent_column_id
                    WHERE fk.parent_object_id = OBJECT_ID(N'[{table}]') AND c.name = '{column}'
                    """)
               > 0;
    }

    /// <summary>
    /// Adds the foreign key (with the name of a new install) when the column has none, all its values are in the
    /// other table and the column of the other table is a key (AddPrimaryKey adds none if there are duplicates).
    /// </summary>
    private void AddForeignKey(string table, string column, string foreignTable, string foreignColumn, string onDelete = null)
    {
        if (this.HasForeignKey(table, column) || !this.IsKey(foreignTable, foreignColumn))
        {
            return;
        }

        if (this.Db.Scalar<int>(
                $"SELECT COUNT(*) FROM [{table}] WHERE [{column}] IS NOT NULL AND [{column}] NOT IN (SELECT [{foreignColumn}] FROM [{foreignTable}])") > 0)
        {
            return;
        }

        this.Db.ExecuteSql(
            $"""
             ALTER TABLE [{table}] ADD CONSTRAINT [FK_{table}_{foreignTable}_{column}]
             FOREIGN KEY ([{column}]) REFERENCES [{foreignTable}] ([{foreignColumn}]){(onDelete != null ? $" ON DELETE {onDelete}" : string.Empty)}
             """);
    }

    /// <summary>
    /// Adds the unique index or constraint (with the name of a new install) when the columns have no unique index
    /// and no rows have the same values.
    /// </summary>
    private void AddUnique(string table, string name, string columns, bool index)
    {
        var columnNames = columns.Split(',').Select(c => c.Trim()).ToArray();

        if (this.UniqueIndexes(table).Exists(u => u.Columns == ColumnKey(columnNames)))
        {
            return;
        }

        var columnList = string.Join(", ", columnNames.Select(c => $"[{c}]"));

        if (this.Db.Scalar<int>(
                $"SELECT COUNT(*) FROM (SELECT 1 AS x FROM [{table}] GROUP BY {columnList} HAVING COUNT(*) > 1) d") > 0)
        {
            return;
        }

        this.Db.ExecuteSql(
            index
                ? $"CREATE UNIQUE INDEX [{name}] ON [{table}] ({columnList})"
                : $"ALTER TABLE [{table}] ADD CONSTRAINT [{name}] UNIQUE ({columnList})");
    }

    /// <summary>
    /// Gets the unique indexes and constraints (not the primary key) of the table, with their columns.
    /// </summary>
    private List<(string Name, bool IsConstraint, string Columns)> UniqueIndexes(string table)
    {
        // the columns are joined here: STRING_AGG needs SQL Server 2017 and its WITHIN GROUP the compatibility level 110
        // of the database, a database of an old server keeps its level
        return this.Db.Select<(string Name, bool IsConstraint, string Column)>(
                $"""
                 SELECT i.name, i.is_unique_constraint, c.name FROM sys.indexes i
                 JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
                 JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                 WHERE i.object_id = OBJECT_ID(N'[{table}]') AND i.is_unique = 1 AND i.is_primary_key = 0
                 """)
            .GroupBy(u => (u.Name, u.IsConstraint))
            .Select(u => (u.Key.Name, u.Key.IsConstraint, ColumnKey(u.Select(c => c.Column))))
            .ToList();
    }

    /// <summary>
    /// Gets the columns as one lower case, sorted, comma separated key, the way <see cref="UniqueIndexes"/> lists them.
    /// </summary>
    private static string ColumnKey(IEnumerable<string> columns)
    {
        return string.Join(",", columns.Order(StringComparer.OrdinalIgnoreCase)).ToLowerInvariant();
    }
}
