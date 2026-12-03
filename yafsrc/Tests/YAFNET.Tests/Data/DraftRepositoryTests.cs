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
/// The drafts of new topics (per forum) and replies (per topic) of the users.
/// </summary>
[TestFixture]
[NonParallelizable]
public class DraftRepositoryTests
{
    private TestBoardContext board;

    private int alice;

    private int bob;

    private int forum;

    private int topic;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);

        this.alice = this.board.Database.AddUser("Alice");
        this.bob = this.board.Database.AddUser("Bob");
        this.forum = this.board.Database.AddForum();
        this.topic = this.board.Database.AddTopic(this.forum, this.bob);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A user has one draft of a new topic per forum: saving again replaces it, other users have their own")]
    public async Task Topic_Draft_Is_Replaced_Test()
    {
        await this.Repository.SaveDraftAsync(this.alice, this.forum, null, "Subject", "Description", "first");
        await this.Repository.SaveDraftAsync(this.alice, this.forum, null, "Subject 2", null, "second");
        await this.Repository.SaveDraftAsync(this.bob, this.forum, null, "Bob", null, "bob");

        var draft = this.Repository.GetTopicDraft(this.alice, this.forum);

        draft.Subject.Should().Be("Subject 2");
        draft.Description.Should().BeNull();
        draft.MessageText.Should().Be("second");
        draft.TopicID.Should().BeNull();
        draft.Updated.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

        (await this.Repository.CountAsync(d => d.UserID == this.alice)).Should().Be(1);
        this.Repository.GetTopicDraft(this.bob, this.forum).MessageText.Should().Be("bob");
    }

    [Test]
    [Description("The draft of a reply belongs to the topic, not to the forum (the new topic draft of the forum is another one)")]
    public async Task Reply_Draft_Is_Separate_From_Topic_Draft_Test()
    {
        await this.Repository.SaveDraftAsync(this.alice, this.forum, null, "New topic", null, "topic text");
        await this.Repository.SaveDraftAsync(this.alice, null, this.topic, null, null, "reply text");

        this.Repository.GetReplyDraft(this.alice, this.topic).MessageText.Should().Be("reply text");
        this.Repository.GetReplyDraft(this.alice, this.topic).ForumID.Should().BeNull();
        this.Repository.GetTopicDraft(this.alice, this.forum).MessageText.Should().Be("topic text");
        this.Repository.ListByUser(this.alice).Should().HaveCount(2);

        await this.Repository.DeleteReplyDraftAsync(this.alice, this.topic);

        this.Repository.GetReplyDraft(this.alice, this.topic).Should().BeNull();
        this.Repository.GetTopicDraft(this.alice, this.forum).Should().NotBeNull();

        await this.Repository.DeleteTopicDraftAsync(this.alice, this.forum);

        this.Repository.ListByUser(this.alice).Should().BeEmpty();
    }

    [Test]
    [Description("The list of a user has the last saved draft first")]
    public async Task List_Newest_First_Test()
    {
        var otherTopic = this.board.Database.AddTopic(this.forum, this.bob);

        await this.Repository.SaveDraftAsync(this.alice, null, this.topic, null, null, "older");
        await this.Repository.SaveDraftAsync(this.alice, null, otherTopic, null, null, "newer");

        using (var db = this.board.Database.Open())
        {
            db.UpdateOnly(() => new Draft { Updated = DateTime.UtcNow.AddHours(-1) }, d => d.TopicID == this.topic);
        }

        this.Repository.ListByUser(this.alice).Select(d => d.MessageText).Should().Equal("newer", "older");
        this.Repository.ListByUser(this.bob).Should().BeEmpty();
    }

    [Test]
    [Description("Erasing a topic removes the reply drafts of the topic")]
    public async Task Erase_Topic_Deletes_Reply_Drafts_Test()
    {
        await this.Repository.SaveDraftAsync(this.alice, null, this.topic, null, null, "reply");
        await this.Repository.SaveDraftAsync(this.alice, this.forum, null, "New", null, "topic");

        await this.board.Current.GetRepository<Topic>().DeleteAsync(this.forum, this.topic, true);

        this.Repository.GetReplyDraft(this.alice, this.topic).Should().BeNull();
        this.Repository.GetTopicDraft(this.alice, this.forum).Should().NotBeNull();
    }

    [Test]
    [Description("Deleting a forum removes the drafts of new topics in it and the reply drafts of its topics")]
    public async Task Delete_Forum_Deletes_Drafts_Test()
    {
        await this.Repository.SaveDraftAsync(this.alice, null, this.topic, null, null, "reply");
        await this.Repository.SaveDraftAsync(this.alice, this.forum, null, "New", null, "topic");

        await this.board.Current.GetRepository<Forum>().DeleteAsync(this.forum);

        this.Repository.ListByUser(this.alice).Should().BeEmpty();
    }

    [Test]
    [Description("Moving the content of a forum to another forum moves the drafts of new topics too")]
    public async Task Move_Forum_Moves_Topic_Drafts_Test()
    {
        var target = this.board.Database.AddForum();

        await this.Repository.SaveDraftAsync(this.alice, this.forum, null, "New", null, "topic");

        await this.board.Current.GetRepository<Forum>().MoveAsync(this.forum, target);

        this.Repository.GetTopicDraft(this.alice, target).MessageText.Should().Be("topic");
    }

    [Test]
    [Description("Deleting a user removes the drafts of the user only")]
    public async Task Delete_User_Deletes_Drafts_Test()
    {
        await this.Repository.SaveDraftAsync(this.alice, this.forum, null, "New", null, "alice");
        await this.Repository.SaveDraftAsync(this.bob, this.forum, null, "New", null, "bob");

        // the guest user can't be deleted, the user who deletes is another one
        this.board.PageLoad.GuestUserID = this.board.Database.AddUser(
            "Guest",
            u => u.Flags = (int)(UserFlags.Flags.IsGuest | UserFlags.Flags.IsApproved));

        var users = this.board.Current.GetRepository<User>();
        await users.DeleteAsync(await users.GetByIdAsync(this.alice));

        this.Repository.ListByUser(this.alice).Should().BeEmpty();
        this.Repository.ListByUser(this.bob).Should().ContainSingle();
    }

    [Test]
    [Description("The upgrade (migration 1008) adds the draft table to a database without it")]
    public void Migration_Creates_Draft_Table_Test()
    {
        using var db = this.board.Database.Open();

        db.DropTable<Draft>();
        db.TableExists<Draft>().Should().BeFalse();

        new Migration1008 { Db = db }.Up();

        db.TableExists<Draft>().Should().BeTrue();
    }

    private IRepository<Draft> Repository => this.board.Current.GetRepository<Draft>();
}
