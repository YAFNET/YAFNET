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

using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.UpgradeTests.Infrastructure;
using YAF.Types.Extensions.Data;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;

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
    /// The maintenance of the database (Admin > Reindex): the statistics of the indexes (SQL Server) and the optimize
    /// of the tables (MySQL).
    /// </summary>
    private async static Task MaintenanceAsync(UpgradeHost host, DatabaseType databaseType)
    {
        var access = host.App.Services.GetRequiredService<IDbAccess>();

        switch (databaseType)
        {
            case DatabaseType.SqlServer:
                (await access.GetDatabaseFragmentationInfoAsync()).Should().NotStartWith("Not Supported").And.Contain(" : ");
                break;
            case DatabaseType.MySql:
                (await access.ReIndexDatabaseAsync("yaf_")).Should().MatchRegex(@"^\d+ tables optimized$");
                (await access.ShrinkDatabaseAsync("nosuchtable_")).Should().Be("No tables found");
                break;
        }
    }
}
