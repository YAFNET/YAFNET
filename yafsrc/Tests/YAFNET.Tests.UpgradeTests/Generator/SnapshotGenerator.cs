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

namespace YAF.Tests.UpgradeTests.Generator;

using Microsoft.Playwright;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// Creates the database snapshots of the old releases: downloads the release, runs it in IIS Express,
/// installs it with the wizard, creates the seed data in the browser and saves the database into the
/// Snapshots folder. Only run on demand (Windows, IIS Express, Docker, Chromium for Playwright):
/// <code>dotnet test Tests/YAFNET.Tests.UpgradeTests --filter "TestCategory=SnapshotGenerator"</code>
/// </summary>
[TestFixture]
[Explicit("Creates the snapshots of the old releases, only run on demand.")]
[Category("SnapshotGenerator")]
[NonParallelizable]
public class SnapshotGenerator
{
    private IPlaywright playwright;

    private IBrowser browser;

    [OneTimeSetUp]
    public async Task OneTimeSetUpAsync()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("The old releases need IIS Express (Windows).");
        }

        this.playwright = await Playwright.CreateAsync();
        this.browser = await this.playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = Environment.GetEnvironmentVariable("HEADED") == null });
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDownAsync()
    {
        if (this.browser != null)
        {
            await this.browser.DisposeAsync();
        }

        this.playwright?.Dispose();
    }

    /// <summary>
    /// Creates the snapshot of a release for a database type.
    /// </summary>
    [TestCaseSource(typeof(ForumRelease), nameof(ForumRelease.GeneratorCases))]
    public async Task GenerateAsync(string version, DatabaseType database)
    {
        var release = ForumRelease.Get(version);
        var databaseName = "yaf_snapshot_" + version.Replace('.', '_');
        var sqliteFile = Path.Combine(SnapshotStore.WorkFolder, "databases", $"{release.SnapshotName(database)}.db");

        string connectionString;

        switch (database)
        {
            case DatabaseType.SqlServer:
                await SqlServerContainer.EnsureStartedAsync();
                await SqlServerContainer.CreateDatabaseAsync(databaseName);
                connectionString = SqlServerContainer.LegacyConnectionString(databaseName);
                break;
            case DatabaseType.Sqlite:
                Directory.CreateDirectory(Path.GetDirectoryName(sqliteFile)!);
                SnapshotStore.DeleteSqlite(sqliteFile);
                connectionString = $"Data Source={sqliteFile};Version=3;";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(database));
        }

        async Task<int> ScalarAsync(string sql)
        {
            if (database == DatabaseType.SqlServer)
            {
                return Convert.ToInt32(await SqlServerContainer.ScalarAsync(databaseName, sql));
            }

            await using var connection = new System.Data.SQLite.SQLiteConnection(connectionString);

            await connection.OpenAsync();

            await using var command = connection.CreateCommand();

            command.CommandText = sql;

            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        await using (var site = await LegacySite.CreateAsync(release, database, connectionString, 8090))
        {
            await site.StartAsync();

            await this.InBrowserAsync(
                site,
                release,
                database,
                async driver =>
                {
                    await driver.InstallAsync();

                    await driver.SignInAsync(SeedData.AdminName, SeedData.Password);
                    await driver.RegisterUserAsync(SeedData.UserName, SeedData.UserEmail, SeedData.Password);

                    var forumId = await ScalarAsync("select min(ForumID) from yaf_Forum");

                    await driver.PostTopicAsync(forumId, SeedData.TopicSubject, SeedData.TopicMessage);
                });

            if (release.Version.StartsWith('3'))
            {
                // 3.x: the user registered by the admin verifies the e-mail address first (the link of the mail)
                await ScalarAsync(
                    $"""
                     update yaf_AspNetUsers set EmailConfirmed = 1, IsApproved = 1 where UserName = '{SeedData.UserName}';
                     update yaf_User set Flags = Flags | 2 where Name = '{SeedData.UserName}';
                     select 0
                     """);
            }

            var forumId = await ScalarAsync("select min(ForumID) from yaf_Forum");
            var topicId = await ScalarAsync($"select max(TopicID) from yaf_Topic where Topic = '{SeedData.TopicSubject}'");

            topicId.Should().BeGreaterThan(0, "the admin posted the topic");

            await this.InBrowserAsync(
                site,
                release,
                database,
                async driver =>
                {
                    await driver.SignInAsync(SeedData.UserName, SeedData.Password);
                    await driver.PostReplyAsync(forumId, topicId, SeedData.ReplyMessage);
                });

            (await ScalarAsync($"select count(*) from yaf_Message where TopicID = {topicId}"))
                .Should().Be(2, "the user replied to the topic");
        }

        // the connections of the old forum to the SQLite file
        System.Data.SQLite.SQLiteConnection.ClearAllPools();

        var snapshot = SnapshotStore.GetFile(release, database);

        switch (database)
        {
            case DatabaseType.SqlServer:
                await SqlServerContainer.BackupAsync(databaseName, snapshot);
                await SqlServerContainer.DropDatabaseAsync(databaseName);
                break;
            case DatabaseType.Sqlite:
                await SnapshotStore.SaveSqliteAsync(sqliteFile, snapshot);
                break;
        }

        TestContext.Progress.WriteLine($"Snapshot: {snapshot} ({new FileInfo(snapshot).Length / 1024} KB)");
    }

    /// <summary>
    /// Runs the steps in a new browser session (its own cookies), with a screenshot when a step fails.
    /// </summary>
    private async Task InBrowserAsync(LegacySite site, ForumRelease release, DatabaseType database, Func<LegacyForumDriver, Task> steps)
    {
        var context = await this.browser.NewContextAsync(new BrowserNewContextOptions { Locale = "en-US" });
        var page = await context.NewPageAsync();

        page.SetDefaultTimeout(60_000);

        try
        {
            await steps(new LegacyForumDriver(page, site, release));
        }
        catch
        {
            var screenshot = Path.Combine(SnapshotStore.WorkFolder, $"{release.SnapshotName(database)}-failed.png");

            await page.ScreenshotAsync(new PageScreenshotOptions { Path = screenshot, FullPage = true });

            TestContext.Progress.WriteLine($"Screenshot: {screenshot}, page: {page.Url}");

            throw;
        }
        finally
        {
            await context.DisposeAsync();
        }
    }
}
