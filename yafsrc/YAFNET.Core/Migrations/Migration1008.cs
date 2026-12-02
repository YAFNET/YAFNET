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
using System.Linq;
using System.Text.RegularExpressions;

using ServiceStack.DataAnnotations;

using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// Version 1008 Migrations
/// </summary>
[Description("Removes the unique constraint of the poll votes (a user and a poll) of the databases of YAF.NET 3.x, a user votes for each choice of a poll with multiple choices. Adds the keys and unique indexes that the databases upgraded from YAF.NET 2.x (SQL Server) do not have.")]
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
    /// Migrations
    /// </summary>
    public override void Up()
    {
        this.DropPollVoteUnique();

        if (this.Db.GetDialectProvider().Kind == DbKind.SqlServer)
        {
            this.AddMissingKeysOfVersion2();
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
    /// The tables of YAF.NET 2.x (SQL Server only) did not get the keys and unique indexes of a new install:
    /// the role memberships had no primary and foreign keys (the memberships of a deleted user or role stayed),
    /// the user and role names, the e-mail verification hashes and the forum names in a category were not unique,
    /// the report history had no primary key. Each is only added when the data allows it.
    /// </summary>
    private void AddMissingKeysOfVersion2()
    {
        var userRoles = this.Db.GetTableName<AspNetUserRoles>();
        var users = this.Db.GetTableName<AspNetUsers>();
        var roles = this.Db.GetTableName<AspNetRoles>();

        if (!this.HasPrimaryKey(userRoles))
        {
            // the memberships of deleted users and roles, and the same membership twice
            this.Db.ExecuteSql(
                $"""
                 DELETE FROM [{userRoles}]
                 WHERE UserId NOT IN (SELECT Id FROM [{users}]) OR RoleId NOT IN (SELECT Id FROM [{roles}]);
                 WITH Duplicates AS (
                     SELECT ROW_NUMBER() OVER (PARTITION BY UserId, RoleId ORDER BY UserId) AS RowNumber
                     FROM [{userRoles}])
                 DELETE FROM Duplicates WHERE RowNumber > 1;
                 ALTER TABLE [{userRoles}] ADD CONSTRAINT [PK_{userRoles}] PRIMARY KEY CLUSTERED (UserId, RoleId);
                 """);
        }

        this.AddForeignKey(userRoles, "UserId", users, "Id");
        this.AddForeignKey(userRoles, "RoleId", roles, "Id");

        // the user names of 2.x are NVARCHAR(MAX) NULL, which can not be indexed (2.x allowed 256 characters)
        if (this.Db.Scalar<int>(
                $"""
                 SELECT COUNT(*) FROM sys.columns
                 WHERE object_id = OBJECT_ID(N'[{users}]') AND name = 'UserName' AND (max_length = -1 OR is_nullable = 1)
                 AND NOT EXISTS (SELECT 1 FROM [{users}] WHERE UserName IS NULL OR LEN(UserName) > 256)
                 AND NOT EXISTS (
                     SELECT 1 FROM sys.index_columns ic
                     JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                     WHERE ic.object_id = OBJECT_ID(N'[{users}]') AND c.name = 'UserName')
                 """) > 0)
        {
            this.Db.ExecuteSql($"ALTER TABLE [{users}] ALTER COLUMN UserName NVARCHAR(256) NOT NULL");
        }

        this.AddUnique(users, "uidx_aspnetusers_username", "UserName", true);
        this.AddUnique(roles, "uidx_aspnetroles_name", "Name", true);

        var checkEmail = this.Db.GetTableName<CheckEmail>();
        var forum = this.Db.GetTableName<Forum>();

        this.AddUnique(checkEmail, $"UC_{checkEmail}_Hash", "Hash", false);
        this.AddUnique(forum, $"UC_{forum}_CategoryID_Name", "CategoryID, Name", false);

        var audit = this.Db.GetTableName<MessageReportedAudit>();

        if (!this.HasPrimaryKey(audit)
            && this.Db.Scalar<int>($"SELECT COUNT(*) - COUNT(DISTINCT LogID) FROM [{audit}]") == 0)
        {
            this.Db.ExecuteSql(
                $"""
                 ALTER TABLE [{audit}] ALTER COLUMN LogID INT NOT NULL;
                 ALTER TABLE [{audit}] ADD CONSTRAINT [PK_{audit}] PRIMARY KEY CLUSTERED (LogID);
                 """);
        }
    }

    /// <summary>
    /// If the table has a primary key.
    /// </summary>
    private bool HasPrimaryKey(string table)
    {
        return this.Db.Scalar<int>(
                   $"SELECT COUNT(*) FROM sys.key_constraints WHERE type = 'PK' AND parent_object_id = OBJECT_ID(N'[{table}]')")
               > 0;
    }

    /// <summary>
    /// Adds the foreign key (with the name of a new install) when the column has none.
    /// </summary>
    private void AddForeignKey(string table, string column, string foreignTable, string foreignColumn)
    {
        var exists = this.Db.Scalar<int>(
            $"""
             SELECT COUNT(*) FROM sys.foreign_key_columns fk
             JOIN sys.columns c ON c.object_id = fk.parent_object_id AND c.column_id = fk.parent_column_id
             WHERE fk.parent_object_id = OBJECT_ID(N'[{table}]') AND c.name = '{column}'
             """);

        if (exists > 0)
        {
            return;
        }

        this.Db.ExecuteSql(
            $"""
             ALTER TABLE [{table}] ADD CONSTRAINT [FK_{table}_{foreignTable}_{column}]
             FOREIGN KEY ({column}) REFERENCES [{foreignTable}] ({foreignColumn}) ON DELETE CASCADE
             """);
    }

    /// <summary>
    /// Adds the unique index or constraint (with the name of a new install) when the columns have no unique index
    /// and no rows have the same values.
    /// </summary>
    private void AddUnique(string table, string name, string columns, bool index)
    {
        var wanted = string.Join(",", columns.Split(',').Select(c => c.Trim()).Order(StringComparer.OrdinalIgnoreCase));

        // a unique index or constraint on the same columns (whatever its name)
        var uniqueIndexes = this.Db.Column<string>(
            $"""
             SELECT STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY c.name) FROM sys.indexes i
             JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
             JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
             WHERE i.object_id = OBJECT_ID(N'[{table}]') AND i.is_unique = 1
             GROUP BY i.index_id
             """);

        if (uniqueIndexes.Exists(x => string.Join(",", x.Split(',').Order(StringComparer.OrdinalIgnoreCase)) == wanted))
        {
            return;
        }

        if (this.Db.Scalar<int>($"SELECT COUNT(*) FROM (SELECT 1 AS x FROM [{table}] GROUP BY {columns} HAVING COUNT(*) > 1) d") > 0)
        {
            return;
        }

        this.Db.ExecuteSql(
            index
                ? $"CREATE UNIQUE INDEX [{name}] ON [{table}] ({columns})"
                : $"ALTER TABLE [{table}] ADD CONSTRAINT [{name}] UNIQUE ({columns})");
    }
}
