/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

using System.Linq;

using Autofac;

using YAF.Orm;

using YAF.Configuration;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Services.Cache;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The history of the settings (<see cref="SettingsHistory"/>): a save of a settings page keeps the changed values,
/// a version or a single value is rolled back, board admins see only the settings of the board.
/// </summary>
[TestFixture]
[NonParallelizable]
public class SettingsHistoryTests
{
    private TestBoardContext board;

    private BoardSettingsService service;

    private SettingsHistory history;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
                {
                    b.RegisterType<BoardSettingsService>().AsSelf();
                    b.RegisterType<CurrentBoardSettings>().AsSelf();
                    b.RegisterType<TreatCacheKeyWithBoard>().As<ITreatCacheKey>();
                    b.RegisterType<SettingsHistory>().AsSelf();
                },
            useDatabase: true);

        this.service = this.board.Resolve<BoardSettingsService>();
        this.history = this.board.Resolve<SettingsHistory>();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A board that does not exist has no settings")]
    public void Unknown_Board_Test()
    {
        this.service.Invoking(s => s.LoadBoardSettings(9999, null))
            .Should().Throw<YAF.Types.Exceptions.EmptyBoardSettingException>().WithMessage("*9999*");
    }

    [Test]
    [Description("The values the forum saves itself (e.g. the search index task) don't overwrite a setting that was saved in the meantime, and the state of the tasks is not in the history")]
    public void SaveValues_Keeps_The_Other_Settings_Test()
    {
        // the settings a task loaded before the admin saves
        var loaded = this.Load();
        var settings = this.Load();

        settings.AppealDays = 30;
        settings.SearchIndexFormat = "new format";
        this.service.SaveRegistry(settings, "Admin_HostSettings");

        var version = this.board.Current.GetRepository<SettingsVersion>().GetSingle(v => v.BoardID == TestDatabase.BoardId);

        this.Changes(version.ID).Select(c => c.Name).Should().BeEquivalentTo("appealdays");

        loaded.AppealDays = 7;
        loaded.LastSearchIndexUpdated = "01/02/2027 03:04:05";
        loaded.ForceUpdateSearchIndex = false;
        this.service.SaveValues(loaded, nameof(loaded.LastSearchIndexUpdated), nameof(loaded.ForceUpdateSearchIndex));

        var saved = this.Load();

        saved.AppealDays.Should().Be(30);
        saved.LastSearchIndexUpdated.Should().Be("01/02/2027 03:04:05");
        saved.ForceUpdateSearchIndex.Should().BeFalse();
        saved.SearchIndexFormat.Should().Be("new format");
    }

    [Test]
    [Description("A save of a settings page keeps the changed values (a value that was never saved had its default), not the unchanged values, the statistics and the saves of the forum itself")]
    public void SaveRegistry_Records_The_Changed_Values_Test()
    {
        var settings = this.Load();

        settings.AppealDays = 30;
        settings.TopicsFeedItemsCount = 50;
        settings.MaxUsers = 99;

        this.service.SaveRegistry(settings, "Admin_HostSettings");

        var version = this.board.Current.GetRepository<SettingsVersion>().GetSingle(v => v.BoardID == TestDatabase.BoardId);

        version.Source.Should().Be("Admin_HostSettings");
        version.UserID.Should().Be(this.board.PageUser.ID);
        version.RevertOf.Should().BeNull();

        var changes = this.Changes(version.ID);

        changes.Select(c => c.Name).Should().BeEquivalentTo("appealdays", "topicsfeeditemscount");
        changes.Single(c => c.Name == "appealdays").Should().BeEquivalentTo(new { IsBoard = false, OldValue = "14", NewValue = "30" });
        changes.Single(c => c.Name == "topicsfeeditemscount").Should().BeEquivalentTo(new { IsBoard = true, OldValue = "20", NewValue = "50" });

        // nothing changed
        this.service.SaveRegistry(this.Load(), "Admin_HostSettings");

        // the forum saves the settings itself
        settings = this.Load();
        settings.AppealDays = 1;
        this.service.SaveRegistry(settings);

        this.board.Current.GetRepository<SettingsVersion>().Count(v => v.BoardID == TestDatabase.BoardId).Should().Be(1);

        // a switch is saved as 1 / 0
        settings = this.Load();
        settings.ShowModeratorNamesInLog = true;
        this.service.SaveRegistry(settings, "Admin_HostSettings");

        var last = this.board.Current.GetRepository<SettingsVersion>().Get(v => v.BoardID == TestDatabase.BoardId).MaxBy(v => v.ID);

        this.Changes(last.ID).Should().ContainSingle().Which.Should()
            .BeEquivalentTo(new { Name = "showmoderatornamesinlog", OldValue = "0", NewValue = "1" });
    }

    [Test]
    [Description("The settings contain the version of the database: settings that were loaded before an upgrade and are saved after it (e.g. by the search index task) don't set the old version again")]
    public void SaveRegistry_Keeps_The_Database_Version_Test()
    {
        var registry = this.board.Current.GetRepository<Registry>();

        registry.Save("version", 22);

        var settings = this.Load();

        // the upgrade
        registry.Save("version", 1008);

        settings.AppealDays = 30;
        this.service.SaveRegistry(settings);

        registry.GetDbVersion().Should().Be(1008);
        this.Load().AppealDays.Should().Be(30);
    }

    [Test]
    [Description("A rollback gives the settings of a version their old values as a new version, a setting that was changed again later keeps its value, a single value can be restored")]
    public void Revert_Test()
    {
        var settings = this.Load();

        settings.AppealDays = 30;
        settings.TopicsFeedItemsCount = 50;
        settings.ShowModerationLogTo = 2;
        this.service.SaveRegistry(settings, "Admin_HostSettings");

        var first = this.Versions().Single();

        // changed again later
        settings = this.Load();
        settings.AppealDays = 7;
        this.service.SaveRegistry(settings, "Admin_HostSettings");

        // one value
        var (restored, skipped) = this.history.Revert(first.ID, "showmoderationlogto", false, 5);

        restored.Should().Equal("showmoderationlogto");
        skipped.Should().BeEmpty();
        this.Load().ShowModerationLogTo.Should().Be(1);

        // the others: the days were changed again
        (restored, skipped) = this.history.Revert(first.ID, null, false, 5);

        restored.Should().Equal("topicsfeeditemscount");
        skipped.Should().BeEquivalentTo("appealdays", "showmoderationlogto");

        var reloaded = this.Load();

        reloaded.TopicsFeedItemsCount.Should().Be(20);
        reloaded.AppealDays.Should().Be(7);

        var rollback = this.Versions().MaxBy(v => v.ID);

        rollback.RevertOf.Should().Be(first.ID);
        rollback.UserID.Should().Be(5);
        rollback.Source.Should().Be(nameof(ForumPages.Admin_SettingsHistory));
        this.Changes(rollback.ID).Should().ContainSingle().Which.Should()
            .BeEquivalentTo(new { Name = "topicsfeeditemscount", OldValue = "50", NewValue = "20" });

        // a version that doesn't exist
        this.history.Revert(-1, null, false, 5).Restored.Should().BeEmpty();
    }

    [Test]
    [Description("The cached rules of the BB codes contain settings (e.g. the height of the images): they are created again after a save of a settings page and after a rollback, not for the saves of the forum itself")]
    public void Cached_Replace_Rules_Test()
    {
        var key = string.Format(Constants.Cache.ReplaceRules, 1);

        var settings = this.Load();

        this.board.Cache.Set(key, "rules");
        settings.ImageThumbnailMaxHeight = 321;
        this.service.SaveRegistry(settings, "Admin_HostSettings");

        this.board.Cache.Get(key).Should().BeNull("the settings were saved");

        this.board.Cache.Set(key, "rules");
        this.service.SaveRegistry(this.Load());

        this.board.Cache.Get(key).Should().Be("rules", "a background task saved its state");

        this.history.Revert(this.Versions().Single().ID, null, false, 5).Restored.Should().Equal("imagethumbnailmaxheight");

        this.board.Cache.Get(key).Should().BeNull("the settings were rolled back");
    }

    [Test]
    [Description("Board admins see and roll back only the settings of the board; the history can be searched by the name of a setting")]
    public void Board_Only_And_Search_Test()
    {
        var settings = this.Load();

        settings.AppealDays = 30;
        this.service.SaveRegistry(settings, "Admin_HostSettings");

        settings = this.Load();
        settings.AppealDays = 20;
        settings.TopicsFeedItemsCount = 50;
        this.service.SaveRegistry(settings, "Admin_Settings");

        var (all, total) = this.history.GetVersions(null, false, null, 0, 10);

        total.Should().Be(2);
        all[0].Changes.Should().HaveCount(2, "the newest first");

        var (boardVersions, boardTotal) = this.history.GetVersions(TestDatabase.BoardId, true, null, 0, 10);

        boardTotal.Should().Be(1, "the first version changed only a setting of the installation");
        boardVersions.Single().Changes.Should().ContainSingle().Which.Name.Should().Be("topicsfeeditemscount");

        this.history.GetVersions(null, false, "appeal days", 0, 10).Total.Should().Be(2);
        this.history.GetVersions(null, false, "feed", 0, 10).Total.Should().Be(1);
        this.history.GetVersions(null, false, "feed", 1, 10).Versions.Should().BeEmpty();

        var (restored, _) = this.history.Revert(all[0].Version.ID, null, true, 5);

        restored.Should().Equal("topicsfeeditemscount");
        this.Load().AppealDays.Should().Be(20, "a board admin can't roll back the settings of the installation");
    }

    [Test]
    [Description("Passwords and keys are secrets; a setting has the property of the board settings with its name")]
    public void Secret_And_Label_Test()
    {
        SettingsHistory.IsSecret("recaptchaprivatekey").Should().BeTrue();
        SettingsHistory.IsSecret("smtppassword").Should().BeTrue();
        SettingsHistory.IsSecret("appealdays").Should().BeFalse();

        SettingsHistory.GetProperty("showmoderationlogto").Name.Should().Be("ShowModerationLogTo");
        SettingsHistory.GetProperty("nosuchsetting").Should().BeNull();
    }

    private BoardSettings Load()
    {
        return this.service.LoadBoardSettings(TestDatabase.BoardId, null);
    }

    private System.Collections.Generic.List<SettingsVersion> Versions()
    {
        return this.board.Current.GetRepository<SettingsVersion>().Get(v => v.BoardID == TestDatabase.BoardId);
    }

    private System.Collections.Generic.List<SettingsChange> Changes(int versionId)
    {
        return this.board.Current.GetRepository<SettingsChange>().Get(c => c.SettingsVersionID == versionId);
    }
}
