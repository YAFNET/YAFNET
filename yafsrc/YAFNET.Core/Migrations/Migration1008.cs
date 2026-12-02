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

/// <summary>
/// Version 1008 Migrations
/// </summary>
[Description("Removes the unique constraint of the poll votes (a user and a poll) of the databases of YAF.NET 3.x, a user votes for each choice of a poll with multiple choices.")]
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
}
