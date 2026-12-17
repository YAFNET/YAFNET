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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.Data;

using ServiceStack.OrmLite;

using YAF.Core.Migrations;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Models;

/// <summary>
/// The upgrade removing the unique constraint of the poll votes (YAF.NET 3.x) and the one-sided friendships.
/// </summary>
[TestFixture]
[NonParallelizable]
public class Migration1008Tests
{
    private TestDatabase db;

    [SetUp]
    public void SetUp()
    {
        this.db = new TestDatabase();
    }

    [TearDown]
    public void TearDown()
    {
        this.db?.Dispose();
    }

    [Test]
    [Description("The upgrade adds the index of the user of the achievements, which version 4.1.1 didn't create")]
    public void Adds_The_Index_Of_The_User_Achievements_Test()
    {
        using var connection = this.db.Open();

        connection.Scalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'idx_userachievement_userid'")
            .Should().Be(1, "a new database has the index");

        connection.ExecuteSql("DROP INDEX idx_userachievement_userid");

        new Migration1008 { Db = connection }.Up();

        connection.Scalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'idx_userachievement_userid'")
            .Should().Be(1);
        connection.GetSchemaDiff<UserAchievement>().Changes.Should().BeEmpty();
    }

    [Test]
    [Description("The upgrade adds the indexes of the notifications, private messages and attachments of a user and of the user of a sign-in; an index on the same columns under another name (YAF.NET 1.x) is replaced by the index of the model")]
    public void Adds_The_Indexes_Of_The_User_Lookups_Test()
    {
        using var connection = this.db.Open();

        string[] added =
            [
                "idx_activity_userid", "idx_activity_topicid", "idx_activity_messageid", "idx_privatemessage_fromuserid",
                "idx_privatemessage_touserid", "idx_attachment_userid", "idx_attachment_messageid"
            ];

        int IndexCount(string name) =>
            connection.Scalar<int>("SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = @name", new { name });

        foreach (var name in added.Append("idx_user_provideruserkey"))
        {
            IndexCount(name).Should().Be(1, $"a new database has the index {name}");
            connection.ExecuteSql($"DROP INDEX {name}");
        }

        // the index of YAF.NET 1.x
        var userTable = connection.GetDialectProvider().GetQuotedTableName(typeof(User));
        connection.ExecuteSql($"CREATE INDEX IX_User_ProviderUserKey ON {userTable} (ProviderUserKey)");

        new Migration1008 { Db = connection }.Up();

        foreach (var name in added)
        {
            IndexCount(name).Should().Be(1, $"the upgrade adds the index {name}");
        }

        IndexCount("idx_user_provideruserkey").Should().Be(1);
        IndexCount("IX_User_ProviderUserKey").Should().Be(0, "the index is not there twice");
        connection.GetSchemaDiff<Activity>().Changes.Should().BeEmpty();
        connection.GetSchemaDiff<PrivateMessage>().Changes.Should().BeEmpty();
        connection.GetSchemaDiff<Attachment>().Changes.Should().BeEmpty();
        connection.GetSchemaDiff<User>().Changes.Should().BeEmpty();
    }

    [Test]
    [Description("The upgrade adds the mail queue")]
    public void Adds_The_Mail_Queue_Test()
    {
        using var connection = this.db.Open();

        connection.DropTable<MailQueue>();

        new Migration1008 { Db = connection }.Up();

        connection.TableExists<MailQueue>().Should().BeTrue();
        connection.Insert(
            new MailQueue
                {
                    Created = DateTime.UtcNow, NextAttempt = DateTime.UtcNow, ToEmail = "a@example.com", Message = "m"
                });
        connection.Count<MailQueue>().Should().Be(1);
    }

    [Test]
    [Description("The friendships removed for one member only are deleted, friendships and requests stay")]
    public void Deletes_One_Sided_Friendships_Test()
    {
        using var connection = this.db.Open();

        var requested = DateTime.UtcNow;

        // friends (2 and 3), a friend removed by 4 (5 still listed 4), a request of 6 to 7
        connection.InsertAll(
            [
                new Buddy { FromUserID = 2, ToUserID = 3, Approved = true, Requested = requested },
                new Buddy { FromUserID = 3, ToUserID = 2, Approved = true, Requested = requested },
                new Buddy { FromUserID = 5, ToUserID = 4, Approved = true, Requested = requested },
                new Buddy { FromUserID = 6, ToUserID = 7, Approved = false, Requested = requested }
            ]);

        new Migration1008 { Db = connection }.Up();

        connection.Select<Buddy>().Select(b => (b.FromUserID, b.ToUserID)).Should().BeEquivalentTo(
            [(2, 3), (3, 2), (6, 7)]);
    }

    [Test]
    [Description("A new database (no unique constraint) is not changed by the upgrade")]
    public void New_Database_Test()
    {
        using var connection = this.db.Open();

        connection.Insert(new PollVote { PollID = 1, UserID = 2, ChoiceID = 3 });

        new Migration1008 { Db = connection }.Up();

        connection.Select<PollVote>().Should().ContainSingle(v => v.ChoiceID == 3);
    }

    [Test]
    [Description("The poll votes of YAF.NET 3.x (one vote of a user per poll) keep their votes and allow a vote for each choice")]
    public void User_Votes_For_Two_Choices_After_The_Upgrade_Test()
    {
        using var connection = this.db.Open();

        var table = connection.GetQuotedTableName<PollVote>();

        // the table of YAF.NET 3.x
        connection.DropTable<PollVote>();
        connection.ExecuteSql(
            $"""
             CREATE TABLE {table} (
                 "PollVoteID" INTEGER PRIMARY KEY AUTOINCREMENT,
                 "PollID" INTEGER NOT NULL,
                 "UserID" INTEGER NULL,
                 "ChoiceID" INTEGER NULL,
                 CONSTRAINT "UC_yaf_PollVote_PollID_UserID" UNIQUE ("PollID", "UserID"))
             """);

        connection.Insert(new PollVote { PollID = 1, UserID = 2, ChoiceID = 3 });

        FluentActions.Invoking(() => connection.Insert(new PollVote { PollID = 1, UserID = 2, ChoiceID = 4 }))
            .Should().Throw<Exception>("the constraint of YAF.NET 3.x allows one vote of a user in a poll");

        new Migration1008 { Db = connection }.Up();

        connection.Insert(new PollVote { PollID = 1, UserID = 2, ChoiceID = 4 });

        connection.Select<PollVote>(v => v.PollID == 1 && v.UserID == 2).Select(v => v.ChoiceID)
            .Should().BeEquivalentTo([3, 4]);
    }

    [Test]
    [Description("The setting AllowUsersHidePollResults saved under its old name keeps its value under the new name, a value saved under the new name is kept, a second run changes nothing")]
    public void Renames_The_Hide_Poll_Results_Setting_Test()
    {
        using var connection = this.db.Open();

        const string OldName = "allowviewpollvotesifnopollacces";
        const string NewName = "allowusershidepollresults";

        connection.Delete<Registry>(r => r.Name == OldName || r.Name == NewName);

        // the board turned the setting off (old name), the settings without a board have both names
        connection.InsertAll(
            [
                new Registry { BoardID = TestDatabase.BoardId, Name = OldName, Value = "False" },
                new Registry { BoardID = null, Name = OldName, Value = "True" },
                new Registry { BoardID = null, Name = NewName, Value = "False" }
            ]);

        for (var run = 0; run < 2; run++)
        {
            new Migration1008 { Db = connection }.Up();

            connection.Count<Registry>(r => r.Name == OldName).Should().Be(0, "the old name is deleted");

            connection.Select<Registry>(r => r.Name == NewName).Select(r => (r.BoardID, r.Value)).Should()
                .BeEquivalentTo([((int?)TestDatabase.BoardId, "False"), ((int?)null, "False")]);
        }
    }
}
