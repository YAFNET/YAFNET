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

namespace YAF.Tests.UpgradeTests;

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// Upgrades the database of an old release (a snapshot made by the <see cref="Generator.SnapshotGenerator"/>)
/// with the current version, and compares it with a new install of the current version.
/// The tests run one after the other: the cache and the background tasks of the forum are static.
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Upgrade")]
public partial class UpgradeTests
{
    /// <summary>
    /// The state of a new install of the current version, for each database type.
    /// </summary>
    private readonly static Dictionary<DatabaseType, ForumState> NewInstalls = [];

    [TestCaseSource(typeof(ForumRelease), nameof(ForumRelease.TestCases))]
    public Task UpgradeAsync(string version, DatabaseType databaseType) => RunUpgradeAsync(version, databaseType);

    /// <summary>
    /// A database that was moved from an old SQL Server keeps its compatibility level, newer SQL syntax fails in it
    /// on a new server too (100 is SQL Server 2008).
    /// </summary>
    [TestCase("2.3.1.16")]
    [TestCase("3.2.19")]
    public Task OldCompatibilityLevelUpgradeAsync(string version) =>
        RunUpgradeAsync(
            version,
            DatabaseType.SqlServer,
            database => SqlServerContainer.ExecuteAsync(
                "master",
                $"ALTER DATABASE [{database.Name}] SET COMPATIBILITY_LEVEL = 100"));

    /// <summary>
    /// The login of the forum can have another default schema than the tables (dbo), e.g. on a hosting server: the
    /// upgrade has to find the old tables, otherwise it creates new empty ones in the default schema.
    /// </summary>
    [TestCase("2.3.1.16")]
    [TestCase("3.2.19")]
    public Task OtherDefaultSchemaUpgradeAsync(string version) =>
        RunUpgradeAsync(version, DatabaseType.SqlServer, database => database.UseLoginWithOtherSchemaAsync());

    private async static Task RunUpgradeAsync(
        string version,
        DatabaseType databaseType,
        Func<TestDatabase, Task> prepare = null,
        string schemaBaseline = null,
        Func<TestDatabase, Task> check = null)
    {
        var release = ForumRelease.Get(version);
        var seed = release.Seed;

        var newInstall = await GetNewInstallAsync(databaseType);

        await using var database = await TestDatabase.RestoreAsync(release, databaseType);

        if (prepare != null)
        {
            await prepare(database);
        }

        var eventLogBefore = release.HasEventLog
                                 ? Convert.ToInt32(
                                     await database.ScalarAsync("select coalesce(max([EventLogID]), 0) from [yaf_EventLog]"))
                                 : 0;

        // the files of the attachments of 1.x and 2.x (not in the database) were in the upload folder of the old forum
        var attachments = await database.QueryAsync(
            """
            select a.[AttachmentID], a.[MessageID], a.[FileName], m.[UserID] from [yaf_Attachment] a
            join [yaf_Message] m on m.[MessageID] = a.[MessageID]
            where a.[FileData] is null
            """);

        var uploads = string.Empty;

        await using var host = await UpgradeHost.StartAsync(
            database,
            async webRoot =>
            {
                uploads = Path.Combine(webRoot, "uploads");

                foreach (var attachment in attachments)
                {
                    await File.WriteAllTextAsync(
                        Path.Combine(uploads, $"{attachment[1]}.{attachment[2]}.yafupload"),
                        $"attachment {attachment[0]}");
                }
            });

        using (var browser = host.CreateBrowser())
        {
            // the first request upgrades the database
            using var response = await browser.GetAsync("/");

            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, body.Length > 3000 ? body[..3000] : body);
            body.Should().Contain(seed.ForumName);
        }

        // the forum saves its settings itself (e.g. the search index task 30 seconds after the first request), settings
        // that were cached during the upgrade must not set the old version of the database again
        await host.SaveSettingsAsync();

        var state = await host.GetStateAsync(eventLogBefore);

        state.Errors.Should().BeEmpty("the upgrade writes no errors into the event log");
        state.DbVersion.Should().Be(state.AppVersion);
        state.Boards.Should().Contain(seed.ForumName);
        state.Users.Should().Contain([seed.AdminName, seed.UserName]);
        state.Topics.Should().Contain(seed.TopicSubject);
        state.Messages.Should().Contain(seed.TopicMessages);

        if (check != null)
        {
            await check(database);
        }

        if (databaseType == DatabaseType.MySql)
        {
            // NVARCHAR is utf8mb3 in MySQL: a text with an emoji could not be saved
            var otherCharacterSets = await database.QueryAsync(
                """
                select TABLE_NAME, COLUMN_NAME, COLLATION_NAME from information_schema.COLUMNS
                where TABLE_SCHEMA = DATABASE() and CHARACTER_SET_NAME is not null
                and (CHARACTER_SET_NAME <> 'utf8mb4' or COLLATION_NAME <> 'utf8mb4_unicode_ci')
                """);

            otherCharacterSets.Select(c => $"{c[0]}.{c[1]} {c[2]}").Should()
                .BeEmpty("the upgrade converts every table to utf8mb4");
        }

        if (databaseType == DatabaseType.SqlServer)
        {
            var functions = await database.QueryAsync(
                "select name from sys.objects where type in ('FN', 'IF', 'TF') and name like 'yaf[_]%'");

            functions.Select(f => f[0]).Should().BeEmpty("the upgrade deletes the functions of 1.x and 2.x");

            var otherSchemas = await database.QueryAsync(
                "select schema_name(schema_id), name from sys.objects where type in ('U', 'V') and schema_id <> schema_id('dbo')");

            otherSchemas.Select(o => $"{o[0]}.{o[1]}").Should().BeEmpty("all tables and views are in the schema of the forum");
        }

        // the upgrade renames the files of the attachments (user and attachment id)
        foreach (var attachment in attachments)
        {
            File.Exists(Path.Combine(uploads, $"u{attachment[3]}-{attachment[0]}.{attachment[2]}.yafupload"))
                .Should().BeTrue($"the file of the attachment {attachment[2]} is renamed");
        }

        // the forum works with the upgraded database
        await AdminSignsInAndPostsAsync(host, database, seed, state.Forums[0]);
        await UserRepliesToOldTopicAsync(host, database, seed);
        await GuestRegistersAsync(host);
        await BackupAsync(host, database);
        await MaintenanceAsync(host, database, seed);

        (await host.GetStateAsync(eventLogBefore)).Errors.Should().BeEmpty("the pages write no errors into the event log");

        await CompareSchemaAsync(schemaBaseline ?? release.SnapshotName(databaseType), state, newInstall);
    }

    /// <summary>
    /// The admin of the old version signs in with the old password (the login page), posts a topic and a reply.
    /// </summary>
    private async static Task AdminSignsInAndPostsAsync(UpgradeHost host, TestDatabase database, ForumSeed seed, int forumId)
    {
        using var admin = host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Account/Login",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = seed.AdminName,
                ["Input.Password"] = seed.Password
            });

        OkPage(response, body);

        (await UpgradeHost.WhoAmIAsync(admin)).Should().Be(
            seed.AdminName,
            $"the admin of the old version signs in with the old password: {HtmlForms.PageMessages(body)}");

        const string Subject = "Topic after the upgrade";

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.TopicSubject"] = Subject,
                ["Input.Editor"] = "A [i]new[/i] topic in the upgraded forum."
            });

        OkPage(response, body);

        var topicId = Convert.ToInt32(await database.ScalarAsync($"select max([TopicID]) from [yaf_Topic] where [Topic] = '{Subject}'"));

        topicId.Should().BeGreaterThan(0, $"the topic is posted: {HtmlForms.PageMessages(body)}");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostMessage?t={topicId}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "A reply in the upgraded forum." });

        OkPage(response, body);

        Convert.ToInt32(await database.ScalarAsync($"select count(*) from [yaf_Message] where [TopicID] = {topicId}"))
            .Should().Be(2, $"the reply is posted: {HtmlForms.PageMessages(body)}");
    }

    /// <summary>
    /// The user of the old version signs in with the old password, opens the old topic and replies to it.
    /// </summary>
    private async static Task UserRepliesToOldTopicAsync(UpgradeHost host, TestDatabase database, ForumSeed seed)
    {
        using var user = host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            user,
            "/Account/Login",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = seed.UserName,
                ["Input.Password"] = seed.Password
            });

        OkPage(response, body);

        (await UpgradeHost.WhoAmIAsync(user)).Should().Be(
            seed.UserName,
            $"the user of the old version signs in with the old password: {HtmlForms.PageMessages(body)}");

        var topicId = Convert.ToInt32(
            await database.ScalarAsync($"select max([TopicID]) from [yaf_Topic] where [Topic] = '{seed.TopicSubject}'"));

        var forumId = Convert.ToInt32(await database.ScalarAsync($"select [ForumID] from [yaf_Topic] where [TopicID] = {topicId}"));

        (response, body) = await HtmlForms.GetAsync(user, $"/topic/{topicId}/old-topic");

        OkPage(response, body);

        body.Should().ContainAll(seed.TopicPageTexts, "the old posts are shown");

        for (var attempt = 0; ; attempt++)
        {
            (response, body) = await HtmlForms.SubmitAsync(
                user,
                $"/PostMessage?t={topicId}&f={forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "A reply to the old topic after the upgrade." });

            OkPage(response, body);

            // a snapshot that was just made: the reply of the user in the old version is only seconds old
            var wait = FloodDelayRegex().Match(HtmlForms.PageMessages(body));

            if (!wait.Success || attempt > 0)
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(int.Parse(wait.Groups[1].Value) + 1));
        }

        Convert.ToInt32(await database.ScalarAsync($"select count(*) from [yaf_Message] where [TopicID] = {topicId}"))
            .Should().Be(seed.TopicMessages.Count + 1, $"the reply is posted: {HtmlForms.PageMessages(body)}");
    }

    /// <summary>
    /// A guest registers a new account (new rows in the user tables of the upgraded database).
    /// </summary>
    private async static Task GuestRegistersAsync(UpgradeHost host)
    {
        using var guest = host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/Register",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = "NewAfterUpgrade",
                ["Input.DisplayName"] = "NewAfterUpgrade",
                ["Input.Email"] = "newafterupgrade@example.com",
                ["Input.Password"] = SeedData.Password,
                ["Input.ConfirmPassword"] = SeedData.Password
            });

        OkPage(response, body);

        var state = await host.GetStateAsync(0);

        state.Users.Should().Contain(
            "NewAfterUpgrade",
            $"the guest registers: {HtmlForms.PageMessages(body)} {string.Join(" | ", state.Errors)}");
    }

    /// <summary>
    /// Compares the differences between the models and the upgraded database (that a new install does not have)
    /// with the approved list of the snapshot: a change of the migrations that changes them fails the test.
    /// Set UPDATE_SCHEMA_BASELINE=1 to write the list again.
    /// </summary>
    private async static Task CompareSchemaAsync(
        string baselineName,
        ForumState upgraded,
        ForumState newInstall)
    {
        var lines = new List<string> { "# Only in the upgraded database (differences to the models)" };

        lines.AddRange(upgraded.SchemaChanges.Except(newInstall.SchemaChanges).Order());
        lines.Add("# Only in a new install (differences to the models)");
        lines.AddRange(newInstall.SchemaChanges.Except(upgraded.SchemaChanges).Order());

        var actual = string.Join(Environment.NewLine, lines) + Environment.NewLine;

        var baseline = Path.Combine(SnapshotStore.Folder, $"{baselineName}.schema.txt");
        var received = Path.ChangeExtension(baseline, ".received.txt");

        TestContext.Out.WriteLine(actual);

        if (Environment.GetEnvironmentVariable("UPDATE_SCHEMA_BASELINE") == "1")
        {
            await File.WriteAllTextAsync(baseline, actual);
        }

        var expected = File.Exists(baseline) ? await File.ReadAllTextAsync(baseline) : string.Empty;

        if (expected.ReplaceLineEndings() == actual.ReplaceLineEndings())
        {
            File.Delete(received);
            return;
        }

        await File.WriteAllTextAsync(received, actual);

        Assert.Fail(
            $"The schema differences of the upgraded database changed, compare {received} with {baseline}. "
            + "If the change is expected, run the test with UPDATE_SCHEMA_BASELINE=1.");
    }

    [GeneratedRegex(@"post in the next (\d+) seconds")]
    private static partial Regex FloodDelayRegex();

    private static void OkPage(HttpResponseMessage response, string body)
    {
        response.StatusCode.Should().Be(
            HttpStatusCode.OK,
            $"{response.RequestMessage?.RequestUri}: {(body.Length > 3000 ? body[..3000] : body)}");
    }

    private async static Task<ForumState> GetNewInstallAsync(DatabaseType databaseType)
    {
        if (NewInstalls.TryGetValue(databaseType, out var state))
        {
            return state;
        }

        await using var database = await TestDatabase.CreateEmptyAsync(databaseType);
        await using var host = await UpgradeHost.StartAsync(database);

        await host.InstallAsync();

        state = await host.GetStateAsync(0);

        TestContext.Out.WriteLine(
            $"Schema differences of a new install ({databaseType}): {string.Join(", ", state.SchemaChanges)}");

        NewInstalls[databaseType] = state;

        return state;
    }
}
