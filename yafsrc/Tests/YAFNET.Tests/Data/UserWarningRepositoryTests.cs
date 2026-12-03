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
namespace YAF.Tests.Data;

using System;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Core.Migrations;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The warnings of the users: points that count until the warning expires, the limit that suspends.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UserWarningRepositoryTests
{
    private TestBoardContext board;

    private int moderator;

    private int bob;

    private int forum;

    private int topic;

    private int first;

    private int second;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);

        this.moderator = this.board.Database.AddUser("Moderator");
        this.bob = this.board.Database.AddUser("Bob");
        this.forum = this.board.Database.AddForum();
        this.topic = this.board.Database.AddTopic(this.forum, this.bob);
        this.first = this.board.Database.AddMessage(this.topic, this.bob, "first");
        this.second = this.board.Database.AddMessage(this.topic, this.bob, "second");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    private IRepository<UserWarning> Repository => this.board.Current.GetRepository<UserWarning>();

    [Test]
    [Description("A warning returns the active points before and after it; the reason is trimmed and cut to 255 characters, negative points are 0")]
    public async Task Add_Warning_Test()
    {
        (await this.Repository.AddWarningAsync(this.bob, this.first, this.moderator, "  spam  ", 3, 30)).Should().Be((0, 3));
        (await this.Repository.AddWarningAsync(this.bob, this.second, this.moderator, new string('x', 300), 2, 0)).Should().Be((3, 5));
        (await this.Repository.AddWarningAsync(this.bob, null, this.moderator, "nothing", -4, 0)).Should().Be((5, 5));

        var warnings = this.Repository.ListByUser(this.bob);

        warnings.Should().HaveCount(3);
        warnings.Should().OnlyContain(w => w.Item2.ID == this.moderator);

        var spam = warnings.Single(w => w.Item1.MessageID == this.first).Item1;
        spam.Reason.Should().Be("spam");
        spam.Expires.Should().BeCloseTo(DateTime.UtcNow.AddDays(30), TimeSpan.FromMinutes(1));

        var other = warnings.Single(w => w.Item1.MessageID == this.second).Item1;
        other.Reason.Should().HaveLength(255);
        other.Expires.Should().BeNull();

        warnings.Single(w => w.Item1.MessageID == null).Item1.Points.Should().Be(0);

        this.Repository.GetActivePoints(this.moderator).Should().Be(0);
    }

    [Test]
    [Description("Expired warnings are listed, but their points do not count")]
    public async Task Expired_Warnings_Do_Not_Count_Test()
    {
        await this.Repository.AddWarningAsync(this.bob, this.first, this.moderator, "old", 4, 10);
        await this.Repository.AddWarningAsync(this.bob, this.second, this.moderator, "new", 1, 10);

        var old = this.Repository.ListByUser(this.bob).Single(w => w.Item1.Reason == "old").Item1;
        await this.Repository.UpdateOnlyAsync(() => new UserWarning { Expires = DateTime.UtcNow.AddDays(-1) }, w => w.ID == old.ID);

        this.Repository.GetActivePoints(this.bob).Should().Be(1);
        this.Repository.ListByUser(this.bob).Should().HaveCount(2);
    }

    [Test]
    [Description("Only the warning that reaches the limit suspends, a limit of 0 never suspends")]
    public void Reaches_Suspension_Test()
    {
        UserWarningRepositoryExtensions.ReachesSuspension(8, 10, 10).Should().BeTrue();
        UserWarningRepositoryExtensions.ReachesSuspension(9, 12, 10).Should().BeTrue();
        UserWarningRepositoryExtensions.ReachesSuspension(8, 9, 10).Should().BeFalse();
        UserWarningRepositoryExtensions.ReachesSuspension(10, 11, 10).Should().BeFalse();
        UserWarningRepositoryExtensions.ReachesSuspension(0, 50, 0).Should().BeFalse();
    }

    [Test]
    [Description("The warnings of a topic are grouped by post, warnings of other topics and without a post are left out")]
    public async Task Topic_Warnings_Test()
    {
        var otherTopic = this.board.Database.AddTopic(this.forum, this.bob);
        var other = this.board.Database.AddMessage(otherTopic, this.bob, "other");

        await this.Repository.AddWarningAsync(this.bob, this.first, this.moderator, "a", 1, 0);
        await this.Repository.AddWarningAsync(this.bob, this.first, this.moderator, "b", 1, 0);
        await this.Repository.AddWarningAsync(this.bob, other, this.moderator, "c", 1, 0);
        await this.Repository.AddWarningAsync(this.bob, null, this.moderator, "d", 1, 0);

        var warnings = this.Repository.GetTopicWarnings(this.topic);

        warnings.Keys.Should().BeEquivalentTo([this.first]);
        warnings[this.first].Select(w => w.Reason).Should().Equal("a", "b");
    }

    [Test]
    [Description("Erasing the post keeps the warning (its points count) without the post")]
    public async Task Erase_Message_Keeps_Warning_Test()
    {
        await this.Repository.AddWarningAsync(this.bob, this.second, this.moderator, "spam", 2, 0);

        var messages = this.board.Current.GetRepository<Message>();

        await messages.DeleteAsync(this.forum, this.topic, await messages.GetByIdAsync(this.second), true, "spam", false, true);

        this.Repository.ListByUser(this.bob).Single().Item1.MessageID.Should().BeNull();
        this.Repository.GetActivePoints(this.bob).Should().Be(2);
    }

    [Test]
    [Description("Deleting a user removes the warnings of the user; the warnings the user gave stay without the moderator")]
    public async Task Delete_User_Deletes_Warnings_Test()
    {
        var carol = this.board.Database.AddUser("Carol");

        await this.Repository.AddWarningAsync(this.bob, this.first, this.moderator, "spam", 2, 0);
        await this.Repository.AddWarningAsync(carol, null, this.moderator, "rude", 1, 0);

        // the guest user can't be deleted, the user who deletes is another one
        this.board.PageLoad.GuestUserID = this.board.Database.AddUser(
            "Guest",
            u => u.Flags = (int)(UserFlags.Flags.IsGuest | UserFlags.Flags.IsApproved));

        var users = this.board.Current.GetRepository<User>();
        await users.DeleteAsync(await users.GetByIdAsync(this.bob));
        await users.DeleteAsync(await users.GetByIdAsync(this.moderator));

        (await this.Repository.CountAsync(w => w.UserID == this.bob)).Should().Be(0);

        var left = this.Repository.ListByUser(carol).Single();
        left.Item1.Reason.Should().Be("rude");
        left.Item2.Should().BeNull();
    }

    [Test]
    [Description("The upgrade (migration 1008) adds the warning table to a database without it")]
    public void Migration_Creates_UserWarning_Table_Test()
    {
        using var db = this.board.Database.Open();

        db.DropTable<UserWarning>();
        db.TableExists<UserWarning>().Should().BeFalse();

        new Migration1008 { Db = db }.Up();

        db.TableExists<UserWarning>().Should().BeTrue();
    }
}
