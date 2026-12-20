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
/// The upgrade of a forum that is visited while its database is upgraded.
/// </summary>
public partial class UpgradeTests
{
    /// <summary>
    /// The upgrade of a big forum takes minutes: other visitors (or a reload of the page) send requests while it runs.
    /// Only one request upgrades the database, the others wait for it.
    /// </summary>
    [Test]
    public async Task ParallelRequestsUpgradeOnceAsync()
    {
        var release = ForumRelease.Get("2.2.4.15");

        await using var database = await TestDatabase.RestoreAsync(release, DatabaseType.SqlServer);

        // enough posts that the upgrade takes a while
        await database.ScalarAsync(
            """
            insert into [yaf_Message] ([TopicID], [Position], [Indent], [UserID], [UserName], [Posted], [Message], [IP], [Flags])
            select top 20000 m.[TopicID], 1, 0, m.[UserID], m.[UserName], m.[Posted], N'one of many posts', m.[IP], m.[Flags]
            from (select top 1 * from [yaf_Message] order by [MessageID]) m cross join sys.all_columns a cross join sys.all_columns b
            """);

        await using var host = await UpgradeHost.StartAsync(database);

        var requests = Enumerable.Range(0, 5).Select(_ => Task.Run(
            async () =>
            {
                using var browser = host.CreateBrowser();
                using var response = await browser.GetAsync("/");

                return (response.StatusCode, Body: await response.Content.ReadAsStringAsync());
            }));

        foreach (var (statusCode, body) in await Task.WhenAll(requests))
        {
            statusCode.Should().Be(HttpStatusCode.OK, body.Length > 3000 ? body[..3000] : body);
            body.Should().Contain(release.Seed.ForumName);
        }

        var state = await host.GetStateAsync(0);

        state.DbVersion.Should().Be(state.AppVersion);

        Convert.ToInt32(
                await database.ScalarAsync(
                    "select count(*) from [yaf_EventLog] where [Description] like '%YAF.NET Upgraded to Version%'"))
            .Should().Be(1, "only one request upgrades the database");
    }
}
