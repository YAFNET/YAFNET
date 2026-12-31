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

using NSubstitute;

using YAF.Data.PostgreSQL;
using YAF.Types.Interfaces.Data;
using YAF.Types.Objects;

/// <summary>
/// The backup of PostgreSQL with a pg_dump that is missing, too old, fails or hangs (a script instead of the program).
/// </summary>
[TestFixture]
public class PostgreSQLDbBackupProviderTests
{
    private string folder;

    [SetUp]
    public void SetUp()
    {
        this.folder = Directory.CreateTempSubdirectory("yaf-pgdump-").FullName;
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(this.folder, true);
    }

    [Test]
    public async Task Missing_Program_Is_Not_Supported_Test()
    {
        var missing = Path.Combine(this.folder, "missing", "pg_dump");

        var support = await Provider(missing).CheckSupportAsync(Database(180001), this.folder);

        support.IsSupported.Should().BeFalse();
        support.Reason.Should().StartWith($"pg_dump was not found ({missing})").And.Contain("BoardConfiguration:PgDumpPath");
    }

    [TestCase("pg_dump (PostgreSQL) 17.2 (Debian 17.2-1.pgdg120+1)", 170002, null)]
    [TestCase("pg_dump (PostgreSQL) 18.0", 170002, null)]
    [TestCase("pg_dump (PostgreSQL) 16.9", 170002, "pg_dump 16 is older than the PostgreSQL server 17")]
    [TestCase("another program 1.0", 170002, "The version of pg_dump is unknown: another program 1.0")]
    public async Task Version_Is_Compared_With_The_Server_Test(string version, int server, string reason)
    {
        var program = this.Script($"echo '{version}'", $"echo {version.Replace("(", "^(").Replace(")", "^)")}");

        var support = await Provider(program).CheckSupportAsync(Database(server), this.folder);

        support.IsSupported.Should().Be(reason is null, support.Reason);

        if (reason != null)
        {
            support.Reason.Should().StartWith(reason);
        }
    }

    [Test]
    public async Task Error_Of_The_Program_Is_Shown_Test()
    {
        var program = this.Script("echo 'no permission for table' >&2; exit 3", "echo no permission for table>&2\r\nexit /b 3");

        await Provider(program).Awaiting(p => p.CreateBackupAsync(Database(180001), Path.Combine(this.folder, "backup.sql")))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("pg_dump failed (3): no permission for table");
    }

    [TestCase("Disable", "disable")]
    [TestCase("Allow", "allow")]
    [TestCase("Prefer", "prefer")]
    [TestCase("Require", "require")]
    [TestCase("VerifyCA", "verify-ca")]
    [TestCase("VerifyFull", "verify-full")]
    public async Task Program_Gets_The_Ssl_Mode_Of_The_Connection_Test(string mode, string expected)
    {
        // the program answers with the mode as its error
        var program = this.Script("echo \"mode $PGSSLMODE\" >&2; exit 3", "echo mode %PGSSLMODE%>&2\r\nexit /b 3");
        var access = Database(180001);

        access.Information.ConnectionString.Returns(() => $"Host=localhost;Database=yafnet;Username=yaf;SSL Mode={mode}");

        await Provider(program).Awaiting(p => p.CreateBackupAsync(access, Path.Combine(this.folder, "backup.sql")))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"pg_dump failed (3): mode {expected}");
    }

    [Test]
    public async Task Program_That_Hangs_Is_Stopped_Test()
    {
        var program = this.Script("sleep 60", "ping -n 60 127.0.0.1 >nul");

        var started = DateTime.UtcNow;

        await Provider(program, 1).Awaiting(p => p.CreateBackupAsync(Database(180001), Path.Combine(this.folder, "backup.sql")))
            .Should().ThrowAsync<TimeoutException>();

        (DateTime.UtcNow - started).Should().BeLessThan(TimeSpan.FromSeconds(30));
    }

    private static PostgreSQLDbBackupProvider Provider(string program, int timeout = 60)
    {
        return new PostgreSQLDbBackupProvider(new BoardConfiguration { PgDumpPath = program, SqlCommandTimeout = timeout });
    }

    /// <summary>
    /// The database access of a server with the version number, e.g. 170002 for 17.2.
    /// </summary>
    private static IDbAccess Database(int version)
    {
        var access = Substitute.For<IDbAccess>();

        access.ExecuteAsync(Arg.Any<Func<IDbConnection, Task<string>>>()).ReturnsForAnyArgs(Task.FromResult(version.ToString()));
        access.Information.ConnectionString.Returns(() => "Host=localhost;Database=yafnet;Username=yaf;Password=secret");

        return access;
    }

    /// <summary>
    /// Writes a script that runs instead of pg_dump.
    /// </summary>
    private string Script(string shell, string batch)
    {
        if (OperatingSystem.IsWindows())
        {
            var file = Path.Combine(this.folder, "pg_dump.cmd");

            File.WriteAllText(file, $"@echo off\r\n{batch}\r\n");

            return file;
        }

        var script = Path.Combine(this.folder, "pg_dump.sh");

        File.WriteAllText(script, $"#!/bin/sh\n{shell}\n");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        return script;
    }
}
