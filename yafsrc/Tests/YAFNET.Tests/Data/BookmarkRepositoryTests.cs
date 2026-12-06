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
/// The bookmarks of the posts: toggled per post, a note per bookmark, listed only for readable forums.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BookmarkRepositoryTests
{
    private TestBoardContext board;

    private int alice;

    private int bob;

    private int forum;

    private int topic;

    private int first;

    private int second;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);

        this.alice = this.board.Database.AddUser("Alice");
        this.bob = this.board.Database.AddUser("Bob");
        this.forum = this.board.Database.AddForum();
        this.topic = this.board.Database.AddTopic(this.forum, this.bob);
        this.first = this.board.Database.AddMessage(this.topic, this.bob, "first");
        this.second = this.board.Database.AddMessage(this.topic, this.bob, "second");

        this.board.GrantAccess(this.alice, this.forum);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A click bookmarks the post, the next click removes the bookmark; the bookmarks of a topic are per user")]
    public async Task Toggle_Test()
    {
        (await this.Repository.ToggleAsync(this.alice, this.first)).Should().BeTrue();
        (await this.Repository.ToggleAsync(this.alice, this.second)).Should().BeTrue();
        (await this.Repository.ToggleAsync(this.bob, this.first)).Should().BeTrue();

        this.Repository.GetTopicBookmarks(this.alice, this.topic).Should().BeEquivalentTo([this.first, this.second]);

        (await this.Repository.ToggleAsync(this.alice, this.first)).Should().BeFalse();

        this.Repository.GetTopicBookmarks(this.alice, this.topic).Should().BeEquivalentTo([this.second]);
        this.Repository.GetTopicBookmarks(this.bob, this.topic).Should().BeEquivalentTo([this.first]);
        this.Repository.GetTopicBookmarks(this.alice, this.board.Database.AddTopic(this.forum, this.bob)).Should().BeEmpty();
    }

    [Test]
    [Description("The note is trimmed and cut to 255 characters, an empty note is removed, the note of another user is not changed")]
    public async Task Note_Test()
    {
        await this.Repository.ToggleAsync(this.alice, this.first);

        var id = this.Repository.ListByUser(this.alice).Single().Item1.ID;

        await this.Repository.SetNoteAsync(this.alice, id, "  read later  ");
        (await this.Repository.GetByIdAsync(id)).Note.Should().Be("read later");

        await this.Repository.SetNoteAsync(this.alice, id, new string('x', 300));
        (await this.Repository.GetByIdAsync(id)).Note.Should().HaveLength(255);

        await this.Repository.SetNoteAsync(this.bob, id, "bob");
        (await this.Repository.GetByIdAsync(id)).Note.Should().HaveLength(255);

        await this.Repository.SetNoteAsync(this.alice, id, "   ");
        (await this.Repository.GetByIdAsync(id)).Note.Should().BeNull();
    }

    [Test]
    [Description("The list has the newest bookmark first and only posts of forums the user can read")]
    public async Task List_Test()
    {
        var hidden = this.board.Database.AddForum();
        var hiddenMessage = this.board.Database.AddMessage(this.board.Database.AddTopic(hidden, this.bob), this.bob, "secret");

        await this.Repository.ToggleAsync(this.alice, this.first);
        await this.Repository.ToggleAsync(this.alice, this.second);
        await this.Repository.ToggleAsync(this.alice, hiddenMessage);

        using (var db = this.board.Database.Open())
        {
            db.UpdateOnly(() => new Bookmark { Created = DateTime.UtcNow.AddHours(-1) }, b => b.MessageID == this.first);
        }

        var list = this.Repository.ListByUser(this.alice);

        list.Select(row => row.Item2.MessageText).Should().Equal("second", "first");
        list.Should().AllSatisfy(row => row.Item3.ID.Should().Be(this.topic));
        list[0].Item5.ID.Should().Be(this.bob, "the author of the post");

        this.Repository.ListByUser(this.bob).Should().BeEmpty("Bob has no bookmarks");
    }

    [Test]
    [Description("Erasing a post removes its bookmarks")]
    public async Task Erase_Message_Deletes_Bookmarks_Test()
    {
        await this.Repository.ToggleAsync(this.alice, this.first);
        await this.Repository.ToggleAsync(this.alice, this.second);

        var messages = this.board.Current.GetRepository<Message>();

        await messages.DeleteAsync(this.forum, this.topic, await messages.GetByIdAsync(this.second), true, "spam", false, true);

        this.Repository.GetTopicBookmarks(this.alice, this.topic).Should().BeEquivalentTo([this.first]);
    }

    [Test]
    [Description("Erasing a topic and deleting a forum remove the bookmarks of their posts")]
    public async Task Erase_Topic_And_Forum_Delete_Bookmarks_Test()
    {
        var otherTopic = this.board.Database.AddTopic(this.forum, this.bob);
        var other = this.board.Database.AddMessage(otherTopic, this.bob, "other");

        await this.Repository.ToggleAsync(this.alice, this.first);
        await this.Repository.ToggleAsync(this.alice, other);

        await this.board.Current.GetRepository<Topic>().DeleteAsync(this.forum, this.topic, true);

        (await this.Repository.CountAsync(b => b.UserID == this.alice)).Should().Be(1);

        await this.board.Current.GetRepository<Forum>().DeleteAsync(this.forum);

        (await this.Repository.CountAsync(b => b.UserID == this.alice)).Should().Be(0);
    }

    [Test]
    [Description("Deleting a user removes the bookmarks of the user only")]
    public async Task Delete_User_Deletes_Bookmarks_Test()
    {
        await this.Repository.ToggleAsync(this.alice, this.first);
        await this.Repository.ToggleAsync(this.bob, this.first);

        // the guest user can't be deleted, the user who deletes is another one
        this.board.PageLoad.GuestUserID = this.board.Database.AddUser(
            "Guest",
            u => u.Flags = (int)(UserFlags.Flags.IsGuest | UserFlags.Flags.IsApproved));

        var users = this.board.Current.GetRepository<User>();
        await users.DeleteAsync(await users.GetByIdAsync(this.alice));

        (await this.Repository.CountAsync(b => b.UserID == this.alice)).Should().Be(0);
        (await this.Repository.CountAsync(b => b.UserID == this.bob)).Should().Be(1);
    }

    [Test]
    [Description("The upgrade (migration 1008) adds the bookmark table to a database without it")]
    public void Migration_Creates_Bookmark_Table_Test()
    {
        using var db = this.board.Database.Open();

        db.DropTable<Bookmark>();
        db.TableExists<Bookmark>().Should().BeFalse();

        new Migration1008 { Db = db }.Up();

        db.TableExists<Bookmark>().Should().BeTrue();
    }

    private IRepository<Bookmark> Repository => this.board.Current.GetRepository<Bookmark>();
}
