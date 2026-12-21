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
namespace YAF.Tests.UpgradeTests;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// The upgrade of old databases (SQL Server) whose tables were changed by the admin, and of a database whose last
/// upgrade failed.
/// </summary>
public partial class UpgradeTests
{
    /// <summary>
    /// The tables of the old versions without a primary key could get a clustered index by the admin (e.g. with the
    /// SQL Server Management Studio), a table can only have one: the primary key is added next to it.
    /// </summary>
    [TestCase("1.9.6.1")]
    [TestCase("2.2.4.15")]
    public async Task OwnClusteredIndexesAsync(string version)
    {
        var release = ForumRelease.Get(version);

        await using var database = await TestDatabase.RestoreAsync(release, DatabaseType.SqlServer);

        // all tables that get a primary key and have no clustered index
        var tables = (await database.QueryAsync(
                """
                select t.name, (select top 1 c.name from sys.columns c where c.object_id = t.object_id order by c.column_id)
                from sys.tables t
                where t.name in ('yaf_ForumReadTracking', 'yaf_TopicReadTracking', 'yaf_ActiveAccess', 'yaf_GroupMedal',
                    'yaf_UserMedal', 'yaf_MessageHistory', 'yaf_MessageReported', 'yaf_MessageReportedAudit', 'yaf_ReputationVote')
                and not exists (select 1 from sys.indexes i where i.object_id = t.object_id and i.type = 1)
                """))
            .Select(t => (Table: t[0], Column: t[1])).ToList();

        TestContext.Out.WriteLine(string.Join(", ", tables));

        tables.Select(t => t.Table).Should().Contain("yaf_MessageReportedAudit");

        foreach (var (table, column) in tables)
        {
            await database.ScalarAsync($"create clustered index [ClusteredIndex-{table}] on [{table}] ([{column}])");
        }

        await UpgradeWithFirstRequestAsync(database);

        foreach (var (table, _) in tables)
        {
            Convert.ToInt32(
                    await database.ScalarAsync(
                        $"select count(*) from sys.key_constraints where type = 'PK' and parent_object_id = object_id('{table}')"))
                .Should().Be(1, $"{table} has a primary key");

            Convert.ToInt32(
                    await database.ScalarAsync(
                        $"select count(*) from sys.indexes where type = 1 and name = 'ClusteredIndex-{table}'"))
                .Should().Be(1, $"the index of the admin on {table} is kept");
        }
    }

    /// <summary>
    /// Two reports of the same post: the table gets no primary key, so no foreign key can point to it.
    /// </summary>
    [Test]
    public async Task DuplicateReportsAsync()
    {
        await using var database = await TestDatabase.RestoreAsync(ForumRelease.Get("1.9.6.1"), DatabaseType.SqlServer);

        await database.ScalarAsync(
            """
            delete from [yaf_MessageReportedAudit];
            delete from [yaf_MessageReported];
            insert into [yaf_MessageReported] ([MessageID], [Message]) values (1, N'first'), (1, N'second');
            """);

        await UpgradeWithFirstRequestAsync(database);

        Convert.ToInt32(await database.ScalarAsync("select count(*) from [yaf_MessageReported]"))
            .Should().Be(2, "no report is deleted");
    }

    /// <summary>
    /// The last migration failed: the next start of the forum continues the upgrade.
    /// </summary>
    [Test]
    public async Task ContinuesAfterFailedMigrationAsync()
    {
        await using var database = await TestDatabase.RestoreAsync(ForumRelease.Get("2.2.4.15"), DatabaseType.SqlServer);

        await database.ScalarAsync(
            """
            create trigger [StopUpgrade] on database for alter_table as
            if eventdata().value('(/EVENT_INSTANCE/TSQLCommand/CommandText)[1]', 'nvarchar(max)') like '%PK_yaf_MessageReportedAudit%'
                throw 50000, 'stopped by the test', 1;
            """);

        await using (var host = await UpgradeHost.StartAsync(database))
        {
            using var browser = host.CreateBrowser();

            try
            {
                using var response = await browser.GetAsync("/");
            }
            catch (Exception exception)
            {
                TestContext.Out.WriteLine(exception.Message);
            }
        }

        Convert.ToInt32(
                await database.ScalarAsync(
                    "select count(*) from [yaf_Migration] where [Name] = 'Migration1008' and [CompletedDate] is null and [ErrorMessage] like '%stopped by the test%'"))
            .Should().Be(1, "the migration failed");

        await database.ScalarAsync("drop trigger [StopUpgrade] on database");

        await UpgradeWithFirstRequestAsync(database);
    }

    /// <summary>
    /// Opens the forum, the first request upgrades the database.
    /// </summary>
    private static async Task UpgradeWithFirstRequestAsync(TestDatabase database)
    {
        await using var host = await UpgradeHost.StartAsync(database);

        using var browser = host.CreateBrowser();
        using var response = await browser.GetAsync("/");

        OkPage(response, await response.Content.ReadAsStringAsync());

        var state = await host.GetStateAsync(0);

        state.DbVersion.Should().Be(state.AppVersion);
    }
}
