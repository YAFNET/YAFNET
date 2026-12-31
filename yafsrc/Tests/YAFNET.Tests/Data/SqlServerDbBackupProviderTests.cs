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

namespace YAF.Tests.Data;

using System.Data;
using System.IO;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;

using NSubstitute;

using YAF.Data.SqlServer;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Objects;

/// <summary>
/// The backup folder of the SQL Server database backup: the path SQL Server gets for BACKUP DATABASE and xp_fileexist.
/// </summary>
[TestFixture]
public class SqlServerDbBackupProviderTests
{
    [Test]
    [Description("A relative SqlServerBackupFolder (SQL Server on the same machine) is passed to SQL Server as a full path in the content root of the application, not relative (SQL Server would resolve it in its own folder)")]
    public void Relative_Folder_Is_Resolved_In_The_Content_Root_Test()
    {
        var contentRoot = Path.Combine(Path.GetTempPath(), "yaf-content-root");

        var provider = CreateProvider("App_Data/Backups", contentRoot);

        var expectedFolder = Path.GetFullPath(Path.Combine(contentRoot, "App_Data", "Backups"));

        provider.SqlServerBackupFolder.Should().Be(expectedFolder);

        var path = provider.SqlServerPath("yaf-backup-20261114-010000.bak");

        Path.IsPathRooted(path).Should().BeTrue();
        path.Should().Be(Path.Combine(expectedFolder, "yaf-backup-20261114-010000.bak"));
    }

    [Test]
    [Description("Azure SQL has no backup to a disk")]
    public async Task Azure_Is_Not_Supported_Test()
    {
        var access = Substitute.For<IDbAccess>();

        // the engine edition of Azure SQL
        access.ExecuteAsync(Arg.Any<Func<IDbConnection, Task<int>>>()).ReturnsForAnyArgs(Task.FromResult(5));

        var support = await CreateProvider("App_Data/Backups", Path.GetTempPath()).CheckSupportAsync(access, Path.GetTempPath());

        support.IsSupported.Should().BeFalse();
        support.Reason.Should().Be("Azure SQL doesn't support backups to a disk.");
    }

    [Test]
    [Description("Without a configured folder it is the default backup folder of the application")]
    public void Default_Folder_Test()
    {
        var contentRoot = Path.Combine(Path.GetTempPath(), "yaf-content-root");

        CreateProvider(null, contentRoot).SqlServerBackupFolder
            .Should().Be(Path.GetFullPath(Path.Combine(contentRoot, "App_Data", "Backups")));
    }

    /// <summary>
    /// Creates the provider with the backup folder and the content root of the application.
    /// </summary>
    /// <param name="sqlServerBackupFolder">The SqlServerBackupFolder of the board configuration.</param>
    /// <param name="contentRoot">The content root of the application.</param>
    /// <returns>The <see cref="SqlServerDbBackupProvider"/>.</returns>
    private static SqlServerDbBackupProvider CreateProvider(string sqlServerBackupFolder, string contentRoot)
    {
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.ContentRootPath.Returns(contentRoot);

        var serviceLocator = Substitute.For<IServiceLocator>();
        serviceLocator.TryGet(typeof(IWebHostEnvironment), out Arg.Any<object>()).Returns(
            x =>
            {
                x[1] = environment;
                return true;
            });

        return new SqlServerDbBackupProvider(
            serviceLocator,
            new BoardConfiguration { SqlServerBackupFolder = sqlServerBackupFolder });
    }
}
