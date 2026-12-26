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

using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;

using Autofac;

using NSubstitute;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Services;
using YAF.Core.Services.Cache;
using YAF.Core.Tasks;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// The task that updates the search index.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UpdateSearchIndexTaskTests
{
    private const string LastUpdate = "01/02/2026 03:04:05";

    private TestBoardContext board;

    private ILoggerService logger;

    private int message;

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

        this.logger = Substitute.For<ILoggerService>();

        var db = this.board.Database;
        var alice = db.AddUser("Alice");
        var forum = db.AddForum();

        this.message = db.AddMessage(db.AddTopic(forum, alice, "Searchable"), alice, "a post");
        this.board.Current.GetRepository<Forum>().UpdateOnly(() => new Forum { LastPosted = DateTime.UtcNow }, f => f.ID == forum);

        this.board.BoardSettings.LastSearchIndexUpdated = LastUpdate;
        this.board.BoardSettings.UpdateSearchIndexEveryXHours = 24;
        this.board.BoardSettings.ForceUpdateSearchIndex = true;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A forced update indexes all posts")]
    public void Forced_Update_Test()
    {
        this.RunTask();

        this.logger.ReceivedCalls().Should().BeEmpty();
        this.board.Search.Indexed.Keys.Should().Equal(this.message);
        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeFalse();
        this.board.BoardSettings.LastSearchIndexUpdated.Should().NotBe(LastUpdate);
    }

    [Test]
    [Description("An update that could not be written (e.g. the disk is full or the folder is not writable) is done again later, not with every run (it was saved as done)")]
    public void Failed_Update_Is_Done_Again_Test()
    {
        this.board.Search.Error = new IOException("There is not enough space on the disk");

        this.RunTask();

        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeTrue();
        this.board.BoardSettings.LastSearchIndexUpdated.Should().Be(LastUpdate);

        this.RunTask();
        this.board.Search.Writes.Should().Be(1, "it is not tried again with every run");

        // ten minutes later
        var retries = (IDictionary)typeof(UpdateSearchIndexTask).GetField("Retries", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null);
        retries.Clear();

        this.board.Search.Error = null;
        this.RunTask();

        this.board.Search.Indexed.Keys.Should().Equal(this.message);
        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeFalse();
    }

    [Test]
    [Description("If the search index is missing or damaged all posts are indexed again, once")]
    public void Missing_Index_Test()
    {
        this.board.BoardSettings.ForceUpdateSearchIndex = false;
        this.board.BoardSettings.LastSearchIndexUpdated = DateTime.UtcNow.ToString(CultureInfo.InvariantCulture);
        this.board.Search.IndexExists = false;

        this.RunTask();
        this.board.Search.Indexed.Keys.Should().Equal(this.message);

        this.board.Search.Indexed.Clear();
        this.RunTask();
        this.board.Search.Indexed.Should().BeEmpty();
    }

    [Test]
    [Description("During the installation (the board settings of no board) nothing is done")]
    public void No_Board_Yet_Test()
    {
        this.board.BoardSettings.BoardId = 0;

        this.RunTask();

        this.board.BoardSettings.ForceUpdateSearchIndex.Should().BeTrue("the update is done when the board exists");
        this.board.Search.Writes.Should().Be(0);
    }

    private void RunTask()
    {
        new UpdateSearchIndexTask { ServiceLocator = this.board.Resolve<IServiceLocator>(), Logger = this.logger }.RunOnce();
    }
}
