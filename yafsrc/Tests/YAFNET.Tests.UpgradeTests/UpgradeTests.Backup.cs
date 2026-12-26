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

using System.IO.Compression;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

using YAF.Data.SqlServer;
using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Tests.UpgradeTests.Infrastructure;
using YAF.Types.Extensions.Data;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;
using YAF.Types.Objects;

/// <summary>
/// The database backup (Admin > Backup) of the upgraded forum.
/// </summary>
public partial class UpgradeTests
{
    /// <summary>
    /// Makes a backup of the upgraded database: a zip with the dump of the database (pg_dump for PostgreSQL), refused
    /// for SQL Server, which writes the backup on its own disk (the container shares no folder with the forum).
    /// </summary>
    private async static Task BackupAsync(UpgradeHost host, TestDatabase database)
    {
        var backups = host.App.Services.GetRequiredService<IDatabaseBackupService>();

        // the support is cached for all forums of the process
        var support = await backups.GetSupportAsync(refresh: true);

        if (database.ForumConnectionString != database.ConnectionString)
        {
            // only an administrator of the server can check the folder before the first backup
            support.IsSupported.Should().BeTrue();
            support.Reason.Should().Contain("could not be checked");

            return;
        }

        if (database.Type == DatabaseType.SqlServer)
        {
            support.IsSupported.Should().BeFalse();
            support.Reason.Should().Contain("doesn't see the backup folder");

            return;
        }

        support.IsSupported.Should().BeTrue(support.Reason);

        var backup = await backups.CreateBackupAsync();

        var path = backups.GetBackupFilePath(backup.Name);

        path.Should().NotBeNull(backup.Name);

        await using (var zip = await ZipFile.OpenReadAsync(path))
        {
            var dump = zip.Entries.Should().ContainSingle(e => !e.FullName.Contains('/')).Subject;

            dump.Length.Should().BePositive();

            if (database.Type != DatabaseType.Sqlite)
            {
                using var reader = new StreamReader(await dump.OpenAsync());

                (await reader.ReadToEndAsync()).Should().ContainEquivalentOf("yaf_Board", "the dump has the tables of the forum");
            }
        }

        backups.DeleteBackup(backup.Name).Should().BeTrue();
    }

    /// <summary>
    /// SQL Server writes the backup on its own disk (here in the container): the file can be restored.
    /// </summary>
    [Test]
    public async Task SqlServerBackupCanBeRestoredAsync()
    {
        const string Folder = "/var/opt/mssql/data";

        await using var database = await TestDatabase.RestoreAsync(ForumRelease.Get("3.2.19"), DatabaseType.SqlServer);
        await using var host = await UpgradeHost.StartAsync(database);

        var provider = new SqlServerDbBackupProvider(
            host.App.Services.GetRequiredService<IServiceLocator>(),
            new BoardConfiguration { SqlServerBackupFolder = Folder, SqlCommandTimeout = 600 });

        var name = $"yaf-backup-{Guid.NewGuid():N}.bak";
        var restored = $"{database.Name}_restored";
        var hostFile = Path.Combine(Path.GetTempPath(), name);

        try
        {
            // only the name of the file is used, the folder is the one of SQL Server
            await provider.CreateBackupAsync(
                host.App.Services.GetRequiredService<IDbAccess>(),
                Path.Combine(Path.GetTempPath(), name));

            Convert.ToBoolean(
                    await SqlServerContainer.ScalarAsync(
                        "msdb",
                        $"""
                         select top 1 is_copy_only from dbo.backupset s
                         join dbo.backupmediafamily f on f.media_set_id = s.media_set_id
                         where f.physical_device_name = '{Folder}/{name}'
                         """))
                .Should().BeTrue("the other backups of the server are not changed");

            await Docker.RunAsync($"cp {SqlServerContainer.ContainerName}:{Folder}/{name} \"{hostFile}\"");
            await SqlServerContainer.RestoreAsync(hostFile, restored);

            const string Count = "select count(*) from yaf_User";

            (await SqlServerContainer.ScalarAsync(restored, Count)).Should().Be(
                await SqlServerContainer.ScalarAsync(database.Name, Count));
        }
        finally
        {
            await Docker.RunAsync($"exec {SqlServerContainer.ContainerName} rm -f {Folder}/{name}", throwOnError: false);
            await SqlServerContainer.DropDatabaseAsync(restored);

            File.Delete(hostFile);
        }
    }

    /// <summary>
    /// The user of the database has not all rights (e.g. on a shared server): the pages show what is not possible.
    /// </summary>
    [Test]
    public async Task DatabaseUserWithoutRightsAsync()
    {
        var release = ForumRelease.Get("3.2.19");

        await using var database = await TestDatabase.RestoreAsync(release, DatabaseType.SqlServer);

        await database.UseLoginWithOtherSchemaAsync();

        await using var host = await UpgradeHost.StartAsync(database);

        using (var browser = host.CreateBrowser())
        {
            using var response = await browser.GetAsync("/");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var backups = host.App.Services.GetRequiredService<IDatabaseBackupService>();

        // the folder is not checked for this user: SQL Server writes the file, but not into the folder of the forum
        host.App.Services.GetRequiredService<BoardConfiguration>().SqlServerBackupFolder = "/var/opt/mssql/data";

        (await backups.GetSupportAsync(refresh: true)).IsSupported.Should().BeTrue();

        await backups.Awaiting(b => b.CreateBackupAsync()).Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("The backup file was not created in the backup folder of the application*");

        await Docker.RunAsync($"exec {SqlServerContainer.ContainerName} sh -c \"rm -f /var/opt/mssql/data/yaf-backup-*.bak\"");

        backups.GetBackups().Should().BeEmpty();
        (await backups.GetSupportAsync()).IsSupported.Should().BeFalse("the first backup has checked the folder");

        var user = new SqlConnectionStringBuilder(database.ForumConnectionString).UserID;

        await database.ScalarAsync($"DENY BACKUP DATABASE TO [{user}]; DENY VIEW DATABASE STATE TO [{user}]");

        var support = await backups.GetSupportAsync(refresh: true);

        support.IsSupported.Should().BeFalse();
        support.Reason.Should().Contain("not allowed to back up");

        const string Page = "/Admin/ReIndex";

        using var admin = await SignInAdminAsync(host, release.Seed);

        var (page, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(page, body);
        body.Should().NotContain("id=\"DatabaseSize\"", "the user can not read the size");

        (page, body) = await HtmlForms.SubmitAsync(admin, Page, "GetStats");

        OkPage(page, body);
        body.Should().Contain("Failure: ").And.Contain("permission").And.NotContain("Not Supported by");

        (page, body) = await HtmlForms.SubmitAsync(admin, Page, "Shrink");

        OkPage(page, body);
        HtmlForms.PageMessages(body).Should().EndWith("Done", "the database is shrunk, only the size is not known");
    }

    /// <summary>
    /// The maintenance of the database: the admin clicks every button of Admin &gt; Reindex.
    /// </summary>
    private async static Task MaintenanceAsync(UpgradeHost host, TestDatabase database, ForumSeed seed)
    {
        const string Page = "/Admin/ReIndex";

        using var admin = await SignInAdminAsync(host, seed);

        async Task<string> ClickAsync(string handler, string mode = "FULL")
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                handler,
                new Dictionary<string, string> { ["RecoveryMode"] = mode });

            OkPage(response, body);

            return handler == "GetStats" ? body : HtmlForms.PageMessages(body);
        }

        (await ClickAsync("GetStats")).Should().Contain(
            database.Type switch
            {
                DatabaseType.SqlServer => "IndexName : ",
                DatabaseType.Sqlite => "Not Supported by SQLite",
                _ => "table_name : yaf_User"
            });

        (await ClickAsync("ReIndex")).Should().MatchRegex(database.Type == DatabaseType.MySql ? @"\] \d+ tables optimized$" : @"\] Done$");

        (await ClickAsync("Shrink")).Should().MatchRegex(
            database.Type == DatabaseType.MySql
                ? @"\] \d+ tables optimized\. Shrink operation was Successful\. Your database size is now: \d+MB$"
                : @"\] Shrink operation was Successful\. Your database size is now: \d+MB$");

        if (database.Type == DatabaseType.SqlServer)
        {
            foreach (var mode in new[] { "SIMPLE", "FULL" })
            {
                (await ClickAsync("RecoveryMode", mode)).Should().EndWith("] Done");

                (await database.ScalarAsync("select recovery_model_desc from sys.databases where name = db_name()"))
                    .Should().Be(mode);
            }
        }

        if (database.Type == DatabaseType.MySql)
        {
            (await host.App.Services.GetRequiredService<IDbAccess>().ShrinkDatabaseAsync("nosuchtable_"))
                .Should().Be("No tables found");
        }
    }

    private async static Task<HttpClient> SignInAdminAsync(UpgradeHost host, ForumSeed seed)
    {
        var admin = host.CreateBrowser();

        await HtmlForms.SubmitAsync(
            admin,
            "/Account/Login",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = seed.AdminName,
                ["Input.Password"] = seed.Password
            });

        return admin;
    }
}
