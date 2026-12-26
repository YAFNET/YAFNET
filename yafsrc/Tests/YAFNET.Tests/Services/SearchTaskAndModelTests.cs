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

namespace YAF.Tests.Services;

using System.Threading.Tasks;

using Autofac;

using Microsoft.Extensions.Logging.Abstractions;

using YAF.Core.Extensions;
using YAF.Core.Handlers;
using YAF.Core.Helpers;
using YAF.Core.Services;
using YAF.Core.Services.Cache;
using YAF.Core.Tasks;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The search index task, the message model built from a post row and the localization provider.
/// </summary>
[TestFixture]
[NonParallelizable]
public class SearchTaskAndModelTests
{
    private TestBoardContext board;

    private TestDatabase db;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterType<BoardSettingsService>().AsSelf();
                b.RegisterType<CurrentBoardSettings>().AsSelf();
                b.RegisterType<TreatCacheKeyWithBoard>().As<ITreatCacheKey>();
            },
            useDatabase: true);

        this.db = this.board.Database;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A forced update indexes the posts of all forums and resets the flag")]
    public async Task Forced_Search_Index_Update_Test()
    {
        var alice = this.db.AddUser("Alice");
        var forum = this.db.AddForum();
        var topic = this.db.AddTopic(forum, alice, "Searchable");
        var first = this.db.AddMessage(topic, alice, "first post");
        var second = this.db.AddMessage(topic, alice, "second post");
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { LastPosted = DateTime.UtcNow }, f => f.ID == forum);

        this.board.BoardSettings.ForceUpdateSearchIndex = true;

        await this.NewTask().RunOnceAsync();

        this.board.Search.Indexed.Keys.Should().BeEquivalentTo([first, second]);
        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeFalse();
        this.board.BoardSettings.LastSearchIndexUpdated.Should().NotBeNullOrEmpty();
    }

    [Test]
    [Description("An update that is interrupted by the stop of the application is done again (it is saved as done when it starts)")]
    public async Task Interrupted_Update_Test()
    {
        var alice = this.db.AddUser("Alice");
        var forum = this.db.AddForum();
        this.db.AddMessage(this.db.AddTopic(forum, alice, "Searchable"), alice, "a post");
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { LastPosted = DateTime.UtcNow }, f => f.ID == forum);

        this.board.BoardSettings.LastSearchIndexUpdated = "01/02/2026 03:04:05";
        this.board.BoardSettings.ForceUpdateSearchIndex = true;

        var task = this.NewTask();
        task.Dispose();

        await task.RunOnceAsync();

        this.board.Search.Indexed.Should().BeEmpty();
        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeTrue();
        this.board.BoardSettings.LastSearchIndexUpdated.Should().Be("01/02/2026 03:04:05");
    }

    [Test]
    [Description("A forced update works with an unreadable time of the last update, forums without posts are skipped")]
    public async Task Forced_Update_Invalid_Last_Update_Test()
    {
        var alice = this.db.AddUser("Alice");
        var forum = this.db.AddForum();
        var topic = this.db.AddTopic(forum, alice, "Searchable");
        var message = this.db.AddMessage(topic, alice, "a post");
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { LastPosted = DateTime.UtcNow }, f => f.ID == forum);

        // a forum without posts (no last post time)
        var empty = this.db.AddForum();
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { LastPosted = null }, f => f.ID == empty);

        this.board.BoardSettings.LastSearchIndexUpdated = "not a date";
        this.board.BoardSettings.ForceUpdateSearchIndex = true;

        var task = this.NewTask();
        await task.RunOnceAsync();

        this.board.Search.Indexed.Keys.Should().BeEquivalentTo([message]);
        DateTime.Parse(this.board.BoardSettings.LastSearchIndexUpdated, System.Globalization.CultureInfo.InvariantCulture)
            .Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

        task.TaskName.Should().Be(nameof(UpdateSearchIndexTask));
        task.TaskDescription.Should().NotBeNullOrEmpty();
    }

    [Test]
    [Description("Without a forced update nothing is indexed outside of the nightly window")]
    public async Task Not_Due_Test()
    {
        this.board.BoardSettings.LastSearchIndexUpdated = DateTime.UtcNow.ToString(System.Globalization.CultureInfo.InvariantCulture);
        this.board.BoardSettings.UpdateSearchIndexEveryXHours = 24;

        // the index is up to date
        this.board.BoardSettings.SearchIndexFormat = "1:en";

        await this.NewTask().RunOnceAsync();

        this.board.Search.Indexed.Should().BeEmpty();
    }

    [TestCase(5, 25, true)]
    [TestCase(5, 23, false)]
    [TestCase(6, 25, false)]
    [Description("The update is due when the last one is older than the hours of the setting, and only before 6 am (server time)")]
    public async Task Nightly_Window_Test(int hour, int hoursSinceUpdate, bool due)
    {
        var clock = new ManualTimeProvider
        {
            UtcNow = new DateTimeOffset(new DateTime(2026, 11, 20, hour, 30, 0, DateTimeKind.Local)).ToUniversalTime()
        };

        var lastUpdate = clock.UtcNow.UtcDateTime.AddHours(-hoursSinceUpdate).ToString(System.Globalization.CultureInfo.InvariantCulture);

        this.board.BoardSettings.LastSearchIndexUpdated = lastUpdate;
        this.board.BoardSettings.UpdateSearchIndexEveryXHours = 24;
        this.board.BoardSettings.SearchIndexFormat = "1:en";

        var task = this.NewTask();

        task.TimeProvider = clock;

        await task.RunOnceAsync();

        this.board.BoardSettings.LastSearchIndexUpdated.Should().Be(
            due ? clock.UtcNow.UtcDateTime.ToString(System.Globalization.CultureInfo.InvariantCulture) : lastUpdate);
    }

    [Test]
    [Description("After the update of the forum or a change of its language all posts are indexed again, once")]
    public async Task Outdated_Index_Test()
    {
        var alice = this.db.AddUser("Alice");
        var forum = this.db.AddForum();
        var message = this.db.AddMessage(this.db.AddTopic(forum, alice, "Searchable"), alice, "a post");
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { LastPosted = DateTime.UtcNow.AddDays(-9) }, f => f.ID == forum);

        this.board.BoardSettings.LastSearchIndexUpdated = DateTime.UtcNow.ToString(System.Globalization.CultureInfo.InvariantCulture);
        this.board.BoardSettings.UpdateSearchIndexEveryXHours = 24;

        // an older version
        this.board.BoardSettings.SearchIndexFormat = null;
        await this.NewTask().RunOnceAsync();
        this.board.Search.Indexed.Keys.Should().BeEquivalentTo([message]);
        this.board.BoardSettings.SearchIndexFormat.Should().Be("1:en");

        this.board.Search.Indexed.Clear();
        await this.NewTask().RunOnceAsync();
        this.board.Search.Indexed.Should().BeEmpty();

        // another language
        this.board.BoardSettings.Culture = "de-DE";
        await this.NewTask().RunOnceAsync();
        this.board.Search.Indexed.Keys.Should().BeEquivalentTo([message]);
        this.board.BoardSettings.SearchIndexFormat.Should().Be("1:de");
    }

    [Test]
    [Description("If the search index is missing (e.g. its folder was deleted) all posts are indexed again, once")]
    public async Task Missing_Index_Test()
    {
        var alice = this.db.AddUser("Alice");
        var forum = this.db.AddForum();
        var message = this.db.AddMessage(this.db.AddTopic(forum, alice, "Searchable"), alice, "a post");
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { LastPosted = DateTime.UtcNow.AddDays(-9) }, f => f.ID == forum);

        this.board.BoardSettings.LastSearchIndexUpdated = DateTime.UtcNow.ToString(System.Globalization.CultureInfo.InvariantCulture);
        this.board.BoardSettings.UpdateSearchIndexEveryXHours = 24;
        this.board.BoardSettings.SearchIndexFormat = "1:en";
        this.board.Search.IndexExists = false;

        await this.NewTask().RunOnceAsync();
        this.board.Search.Indexed.Keys.Should().BeEquivalentTo([message]);

        // still no index (e.g. the folder is not writable): it isn't tried again with every run
        this.board.Search.Indexed.Clear();
        await this.NewTask().RunOnceAsync();
        this.board.Search.Indexed.Should().BeEmpty();
    }

    [TestCase(true, true)]
    [TestCase(false, true)]
    [Description("An update that could not be written (e.g. the disk is full or the folder is not writable) is done again later, not with every run (it was saved as done)")]
    public async Task Failed_Update_Is_Done_Again_Test(bool forced, bool indexExists)
    {
        var alice = this.db.AddUser("Alice");
        var forum = this.db.AddForum();
        var message = this.db.AddMessage(this.db.AddTopic(forum, alice, "Searchable"), alice, "a post");
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(() => new Forum { LastPosted = DateTime.UtcNow }, f => f.ID == forum);

        // at night
        var clock = new ManualTimeProvider
        {
            UtcNow = new DateTimeOffset(new DateTime(2026, 11, 20, 2, 30, 0, DateTimeKind.Local)).ToUniversalTime()
        };

        const string LastUpdate = "01/02/2026 03:04:05";

        this.board.BoardSettings.LastSearchIndexUpdated = LastUpdate;
        this.board.BoardSettings.UpdateSearchIndexEveryXHours = 24;
        this.board.BoardSettings.SearchIndexFormat = "1:en";
        this.board.BoardSettings.ForceUpdateSearchIndex = forced;
        this.board.Search.IsWritable = false;
        this.board.Search.IndexExists = indexExists;

        var task = this.NewTask();
        task.TimeProvider = clock;

        await task.RunOnceAsync();

        this.board.BoardSettings.ForceUpdateSearchIndex.Should().Be(forced);
        this.board.BoardSettings.LastSearchIndexUpdated.Should().Be(LastUpdate);

        var writes = this.board.Search.Writes;

        clock.UtcNow = clock.UtcNow.AddMinutes(9);
        await task.RunOnceAsync();
        this.board.Search.Writes.Should().Be(writes, "it is not tried again with every run");

        this.board.Search.IsWritable = true;
        clock.UtcNow = clock.UtcNow.AddMinutes(2);
        await task.RunOnceAsync();

        this.board.Search.Indexed.Keys.Should().BeEquivalentTo([message]);
        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeFalse();
        this.board.BoardSettings.LastSearchIndexUpdated.Should().NotBe(LastUpdate);
    }

    [Test]
    [Description("During the installation (the board settings of no board, the task is started by the first page) nothing is done, the settings were saved for the board 0")]
    public async Task No_Board_Yet_Test()
    {
        this.board.BoardSettings.BoardId = 0;
        this.board.BoardSettings.ForceUpdateSearchIndex = true;

        await this.NewTask().RunOnceAsync();

        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeTrue("the update is done when the board exists");
        (await this.board.Current.GetRepository<Registry>().CountAsync(r => r.BoardID == 0)).Should().Be(0);
        this.board.Search.Indexed.Should().BeEmpty();
    }

    [Test]
    [Description("A message built from a post row has the values of the row")]
    public void Message_From_Row_Test()
    {
        var posted = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var row = new PagedMessage
        {
            MessageID = 5,
            UserID = 2,
            UserName = "alice",
            Message = "text",
            TopicID = 3,
            Topic = "Thread",
            Posted = posted,
            Edited = posted.AddHours(1),
            EditReason = "typo",
            Flags = 16,
            Position = 4,
            IsModeratorChanged = true,
            DeleteReason = "spam",
            IP = "127.0.0.1",
            Signature = "sig",
            AnswerMessageId = 7
        };

        var message = new Message(row);

        message.ID.Should().Be(5);
        message.UserID.Should().Be(2);
        message.MessageText.Should().Be("text");
        message.TopicName.Should().Be("Thread");
        message.Edited.Should().Be(posted.AddHours(1));
        message.Position.Should().Be(4);
        message.IsModeratorChanged.Should().BeTrue();
        message.DeleteReason.Should().Be("spam");
        message.Signature.Should().Be("sig");
        message.AnswerMessageId.Should().Be(7);
        message.MessageFlags.IsApproved.Should().BeTrue();
    }

    [Test]
    [Description("The localization provider creates the localization once, a new page re-creates it")]
    public void Localization_Provider_Test()
    {
        var provider = new LocalizationProvider { TranslationPage = "TOPICS" };
        var before = 0;
        var after = 0;
        provider.BeforeInit += (_, _) => before++;
        provider.AfterInit += (_, _) => after++;

        var first = provider.Localization;
        provider.Localization.Should().BeSameAs(first);
        first.TransPage.Should().Be("TOPICS");

        provider.TranslationPage = "POSTS";
        provider.Localization.TransPage.Should().Be("POSTS");

        before.Should().Be(2);
        after.Should().Be(2);
    }

    private UpdateSearchIndexTask NewTask()
    {
        return new UpdateSearchIndexTask
        {
            ServiceLocator = this.board.Resolve<IServiceLocator>(),
            Logger = NullLogger<BaseBackgroundTask>.Instance
        };
    }
}