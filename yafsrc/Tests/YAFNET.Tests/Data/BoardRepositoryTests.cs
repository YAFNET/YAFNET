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

namespace YAF.Tests.Data;

using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.EventProxies;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Board repository: creating, saving, statistics and deleting boards.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BoardRepositoryTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private int alice;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;

        this.alice = this.db.AddUser("Alice");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Creating a board sets up ranks, access masks, groups, guest and admin user, a forum and a welcome topic")]
    public async Task Create_Test()
    {
        var boardId = await this.CreateBoardAsync(isHostAdmin: false, rolePrefix: "B2 ");

        (await this.Repository<Board>().GetByIdAsync(boardId)).Name.Should().Be("Second");

        (await this.Repository<Rank>().GetAsync(r => r.BoardID == boardId)).Select(r => r.Name).Should()
            .BeEquivalentTo("Administration", "Guest", "Newbie", "Member", "Advanced Member");
        (await this.Repository<AccessMask>().CountAsync(m => m.BoardID == boardId)).Should().Be(5);
        (await this.Repository<Group>().GetAsync(g => g.BoardID == boardId)).Select(g => g.Name).Should()
            .BeEquivalentTo("B2 Administrators", "Guests", "B2 Registered Users");

        var users = await this.Repository<User>().GetAsync(u => u.BoardID == boardId);
        var guest = users.Single(u => u.Name == "Guest");
        guest.UserFlags.IsGuest.Should().BeTrue();

        var admin = users.Single(u => u.Name == "admin2");
        admin.ProviderUserKey.Should().Be("key-2");
        admin.UserFlags.IsHostAdmin.Should().BeFalse();
        admin.UserFlags.IsApproved.Should().BeTrue();

        // all dates are stored in UTC
        admin.Joined.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        guest.LastVisit.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

        var adminGroup = await this.Repository<Group>().GetSingleAsync(g => g.Name == "B2 Administrators");
        (await this.Repository<UserGroup>().GetAsync(x => x.UserID == admin.ID)).Select(x => x.GroupID).Should().Equal(adminGroup.ID);

        var forum = await this.Repository<Forum>().GetSingleAsync(f => f.Name == "Test Forum");
        (await this.Repository<ForumAccess>().CountAsync(a => a.ForumID == forum.ID)).Should().Be(3);

        var welcome = await this.Repository<Topic>().GetSingleAsync(t => t.ForumID == forum.ID);
        welcome.TopicName.Should().Contain("Hello from YAF.NET");
        welcome.UserID.Should().Be(admin.ID);
        (await this.Repository<Message>().CountAsync(m => m.TopicID == welcome.ID)).Should().Be(1);

        this.board.Events.OfType<UpdateUserStylesEvent>().Should().ContainSingle();
    }

    [Test]
    [Description("The start rank of a new board is on the ladder, the new users are promoted with their posts")]
    public async Task Create_Start_Rank_Is_On_The_Ladder_Test()
    {
        var boardId = await this.CreateBoardAsync(isHostAdmin: false, rolePrefix: "B2 ");

        var ranks = await this.Repository<Rank>().GetAsync(r => r.BoardID == boardId);
        var newbie = ranks.Single(r => r.Name == "Newbie");

        newbie.RankFlags.IsStart.Should().BeTrue();
        newbie.RankFlags.IsLadder.Should().BeTrue("the users of the start rank were never promoted");

        // a new user with 10 posts is a member
        var userId = await this.Repository<User>().InsertAsync(
            new User
            {
                BoardID = boardId,
                RankID = newbie.ID,
                Name = "Climber",
                DisplayName = "Climber",
                Email = "climber@example.com",
                Joined = DateTime.UtcNow,
                LastVisit = DateTime.UtcNow,
                NumPosts = 10
            });

        await this.Repository<User>().PromoteAsync(userId);

        (await this.Repository<User>().GetByIdAsync(userId)).RankID.Should().Be(ranks.Single(r => r.Name == "Member").ID);
    }

    [Test]
    [Description("A host admin creating a board makes the new admin a host admin too")]
    public async Task Create_HostAdmin_Test()
    {
        var boardId = await this.CreateBoardAsync(isHostAdmin: true);

        (await this.Repository<User>().GetSingleAsync(u => u.BoardID == boardId && u.Name == "admin2")).UserFlags.IsHostAdmin
            .Should().BeTrue();
    }

    [Test]
    [Description("New forums of a new board get the member access of that board (the default mask id 3 belonged to the first board), and a mask of another board falls back to the member access of the board")]
    public async Task Create_Default_Forum_Access_Mask_Test()
    {
        var boardId = await this.CreateBoardAsync();

        var masks = await this.Repository<AccessMask>().GetByBoardIdAsync(boardId);
        var memberAccess = masks.Single(m => m.Name == "Member Access").ID;

        (await this.Repository<Registry>().GetSingleAsync(r => r.Name == "forumdefaultaccessmask" && r.BoardID == boardId)).Value
            .Should().Be(memberAccess.ToString());

        // a mask of another board (e.g. the default id of the setting)
        var otherBoardId = await this.CreateBoardAsync();
        var otherBoardMask = (await this.Repository<AccessMask>().GetByBoardIdAsync(otherBoardId))[0].ID;

        this.Repository<AccessMask>().GetDefaultForumAccessMaskId(otherBoardMask, boardId)
            .Should().Be(memberAccess, "the mask with the most rights without moderator access");

        var readOnly = masks.Single(m => m.Name == "Read Only Access").ID;

        this.Repository<AccessMask>().GetDefaultForumAccessMaskId(readOnly, boardId).Should().Be(readOnly, "a mask of the board is kept");
    }

    [Test]
    [Description("The culture and language of a new board belong to that board, not to every board")]
    public async Task Create_Saves_Culture_For_New_Board_Test()
    {
        var registry = this.Repository<Registry>();
        registry.Save("culture", "en-US");
        registry.Save("language", "english.json");

        var boardId = await this.CreateBoardAsync(culture: "de-DE", language: "german.json");

        (await registry.GetSingleAsync(r => r.Name == "culture" && r.BoardID == null)).Value
            .Should().Be("en-US", "creating a board must not change the culture of the other boards");
        (await registry.GetSingleAsync(r => r.Name == "language" && r.BoardID == null)).Value.Should().Be("english.json");

        (await registry.GetSingleAsync(r => r.Name == "culture" && r.BoardID == boardId)).Value.Should().Be("de-DE");
        (await registry.GetSingleAsync(r => r.Name == "language" && r.BoardID == boardId)).Value.Should().Be("german.json");
    }

    [Test]
    [Description("Save updates name, description and the board's own culture and language")]
    public void Save_Test()
    {
        this.Repository<Board>().Save(TestDatabase.BoardId, "Renamed", "New description", "german.json", "de-DE");

        var saved = this.Repository<Board>().GetById(TestDatabase.BoardId);
        saved.Name.Should().Be("Renamed");
        saved.Description.Should().Be("New description");

        this.Repository<Registry>().GetSingle(r => r.Name == "culture" && r.BoardID == TestDatabase.BoardId).Value
            .Should().Be("de-DE");
        this.Repository<Registry>().Count(r => r.BoardID == null && r.Name == "culture").Should().Be(0);
    }

    [Test]
    [Description("Stats counts categories, forums, visible topics and posts, and approved members")]
    public async Task Stats_Test()
    {
        var forum = this.db.AddForum();
        var topic = this.db.AddTopic(forum, this.alice);
        this.db.AddMessage(topic, this.alice);
        this.db.AddMessage(topic, this.alice, configure: m => m.Flags |= (int)MessageFlags.Flags.IsDeleted);

        var deletedTopic = this.db.AddTopic(forum, this.alice, configure: t => t.Flags = (int)TopicFlags.Flags.IsDeleted);
        this.db.AddMessage(deletedTopic, this.alice);

        this.db.AddTopic(forum, this.alice, "empty");

        this.db.AddUser("Unapproved", u => u.Flags = 0);
        this.db.AddUser("Guest", u => u.Flags = (int)(UserFlags.Flags.IsApproved | UserFlags.Flags.IsGuest));
        this.db.AddUser("Deleted", u => u.Flags = (int)(UserFlags.Flags.IsApproved | UserFlags.Flags.IsDeleted));

        var stats = await this.Repository<Board>().StatsAsync(TestDatabase.BoardId);

        stats.Categories.Should().Be(1);
        stats.Forums.Should().Be(1);
        stats.Topics.Should().Be(1, "deleted topics and topics without posts are not counted");
        stats.Posts.Should().Be(1, "deleted messages and messages in deleted topics are not counted");
        stats.Users.Should().Be(1, "only approved, not deleted members count");
    }

    [Test]
    [Description("PostStats counts the posts of the board, other boards and inactive categories are ignored")]
    public async Task PostStats_Test()
    {
        var forum = this.db.AddForum();
        var topic = this.db.AddTopic(forum, this.alice);
        this.db.AddMessage(topic, this.alice);
        this.db.AddMessage(topic, this.alice);

        var inactiveCategory = this.db.AddCategory(configure: c => c.Flags = 0);
        var hiddenTopic = this.db.AddTopic(this.db.AddForum(categoryId: inactiveCategory), this.alice);
        this.db.AddMessage(hiddenTopic, this.alice);

        var stats = await this.Repository<Board>().PostStatsAsync(TestDatabase.BoardId, true);

        stats.Posts.Should().Be(2);
        stats.Topics.Should().Be(1);
        stats.Forums.Should().Be(2);
    }

    [Test]
    [Description("PostStats (the public statistics box) does not count deleted posts and topics, like Stats")]
    public async Task PostStats_Excludes_Deleted_Test()
    {
        var forum = this.db.AddForum();
        var topic = this.db.AddTopic(forum, this.alice);
        this.db.AddMessage(topic, this.alice);
        this.db.AddMessage(topic, this.alice, configure: m => m.Flags |= (int)MessageFlags.Flags.IsDeleted);

        var deletedTopic = this.db.AddTopic(forum, this.alice, configure: t => t.Flags = (int)TopicFlags.Flags.IsDeleted);
        this.db.AddMessage(deletedTopic, this.alice);

        var stats = await this.Repository<Board>().PostStatsAsync(TestDatabase.BoardId, true);

        stats.Posts.Should().Be(1);
        stats.Topics.Should().Be(1);

        var adminStats = await this.Repository<Board>().StatsAsync(TestDatabase.BoardId);
        (adminStats.Posts, adminStats.Topics).Should().Be((stats.Posts, stats.Topics), "the public and admin statistics agree");
    }

    [Test]
    [Description("PostStats without countable posts falls back to Stats")]
    public async Task PostStats_No_Posts_Test()
    {
        var noCountForum = this.db.AddForum(configure: f => f.Flags = (int)ForumFlags.Flags.IsTest);
        this.db.AddMessage(this.db.AddTopic(noCountForum, this.alice), this.alice);

        var stats = await this.Repository<Board>().PostStatsAsync(TestDatabase.BoardId, false);

        stats.Should().NotBeNull();
        stats.Users.Should().Be(1, "the fallback statistics include the user count");
    }

    [Test]
    [Description("All board ids are returned")]
    public async Task GetAllBoardIds_Test()
    {
        var boardId = await this.CreateBoardAsync();

        (await this.Repository<Board>().GetAllBoardIdsAsync()).Should().BeEquivalentTo([TestDatabase.BoardId, boardId]);
    }

    [Test]
    [Description("Deleting a board removes all of its data and leaves the other boards alone")]
    public async Task DeleteBoard_Test()
    {
        var keptForum = this.db.AddForum();
        this.db.AddMessage(this.db.AddTopic(keptForum, this.alice), this.alice);

        var boardId = await this.CreateBoardAsync();
        this.Repository<Registry>().Save("theme", "dark", boardId);

        // the board's data with a foreign key to the board (the delete failed on PostgreSQL, SQL Server and MySQL)
        var boardUser = (await this.Repository<User>().GetSingleAsync(u => u.BoardID == boardId)).ID;
        await this.Repository<Tag>().InsertAsync(new Tag { BoardID = boardId, TagName = "tag" });
        await this.Repository<BannedCountry>().InsertAsync(new BannedCountry { BoardID = boardId, Country = "XX" });
        await this.Repository<BannedUserAgent>().InsertAsync(new BannedUserAgent { BoardID = boardId, UserAgent = "bot" });
        var definition = await this.Repository<ProfileDefinition>().InsertAsync(
            new ProfileDefinition { BoardID = boardId, Name = "Field", DataType = "Text", DefaultValue = string.Empty },
            true);
        await this.Repository<ProfileCustom>().InsertAsync(new ProfileCustom { ProfileDefinitionID = definition, UserID = boardUser, Value = "v" });

        var version = await this.Repository<SettingsVersion>().InsertAsync(
            new SettingsVersion { BoardID = boardId, Created = DateTime.UtcNow },
            true);
        await this.Repository<SettingsChange>().InsertAsync(new SettingsChange { SettingsVersionID = version, Name = "theme", IsBoard = true });

        await this.Repository<Board>().DeleteBoardAsync(boardId, this.board.Current.GuestUserID);

        (await this.Repository<SettingsVersion>().CountAsync(v => v.BoardID == boardId)).Should().Be(0);
        (await this.Repository<SettingsChange>().CountAsync(c => c.SettingsVersionID == version)).Should().Be(0);

        (await this.Repository<Tag>().CountAsync(t => t.BoardID == boardId)).Should().Be(0);
        (await this.Repository<BannedCountry>().CountAsync(b => b.BoardID == boardId)).Should().Be(0);
        (await this.Repository<BannedUserAgent>().CountAsync(b => b.BoardID == boardId)).Should().Be(0);
        (await this.Repository<ProfileDefinition>().CountAsync(p => p.BoardID == boardId)).Should().Be(0);

        (await this.Repository<Board>().GetByIdAsync(boardId)).Should().BeNull();
        (await this.Repository<User>().CountAsync(u => u.BoardID == boardId)).Should().Be(0);
        (await this.Repository<Group>().CountAsync(g => g.BoardID == boardId)).Should().Be(0);
        (await this.Repository<Rank>().CountAsync(r => r.BoardID == boardId)).Should().Be(0);
        (await this.Repository<AccessMask>().CountAsync(m => m.BoardID == boardId)).Should().Be(0);
        (await this.Repository<Category>().CountAsync(c => c.BoardID == boardId)).Should().Be(0);
        (await this.Repository<Registry>().CountAsync(r => r.BoardID == boardId)).Should().Be(0);
        (await this.Repository<Forum>().CountAsync(f => f.Name == "Test Forum")).Should().Be(0);

        (await this.Repository<User>().GetByIdAsync(this.alice)).Should().NotBeNull();
        (await this.Repository<Forum>().GetByIdAsync(keptForum)).Should().NotBeNull();
        (await this.Repository<Message>().CountAsync(m => m.UserID == this.alice)).Should().Be(1);
    }

    private IRepository<T> Repository<T>()
        where T : class, IEntity, new()
    {
        return this.board.Current.GetRepository<T>();
    }

    private Task<int> CreateBoardAsync(
        bool isHostAdmin = false,
        string rolePrefix = "",
        string culture = "en-US",
        string language = "english.json")
    {
        return this.Repository<Board>().CreateAsync(
            "Second",
            "Second board",
            "board@example.com",
            culture,
            language,
            "admin2",
            "admin2@example.com",
            "key-2",
            isHostAdmin,
            rolePrefix,
            "127.0.0.1");
    }
}
