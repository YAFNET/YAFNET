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
/// The upgrade of a forum that is visited while its database is upgraded, and the names of its old posts.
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

    /// <summary>
    /// The posts without a display name get one: the posts of a member the display name of the member, the posts of
    /// guests (they all belong to the guest user) the name the guest entered. The other names are kept.
    /// </summary>
    [Test]
    public async Task DisplayNamesOfOldPostsAsync()
    {
        var release = ForumRelease.Get("2.2.4.15");

        await using var database = await TestDatabase.RestoreAsync(release, DatabaseType.SqlServer);

        await database.ScalarAsync(
            $"""
            update [yaf_User] set [DisplayName] = N'Member Display' where [Name] = N'{release.Seed.UserName}';

            insert into [yaf_Message] ([TopicID], [Position], [Indent], [UserID], [UserName], [UserDisplayName], [Posted], [Message], [IP], [Flags])
            select m.[TopicID], 1, 0, u.[UserID], p.[UserName], p.[DisplayName], m.[Posted], p.[Text], m.[IP], m.[Flags]
            from (select top 1 * from [yaf_Message] order by [MessageID]) m
            cross join (values
                (1, N'Bob', N'Bob', N'guest Bob'),
                (1, N'Carl', N'Carl', N'guest Carl'),
                (1, N'Dora', null, N'guest Dora'),
                (0, N'{release.Seed.UserName}', null, N'member without'),
                (0, N'{release.Seed.UserName}', N'Earlier Name', N'member earlier')) p ([Guest], [UserName], [DisplayName], [Text])
            join [yaf_User] u on (p.[Guest] = 1 and (u.[Flags] & 4) = 4) or (p.[Guest] = 0 and u.[Name] = p.[UserName])
            """);

        await using var host = await UpgradeHost.StartAsync(database);

        using var browser = host.CreateBrowser();
        using var response = await browser.GetAsync("/");

        OkPage(response, await response.Content.ReadAsStringAsync());

        var names = await database.QueryAsync(
            """
            select cast([Message] as nvarchar(max)), [UserDisplayName] from [yaf_Message]
            where cast([Message] as nvarchar(max)) like 'guest %' or cast([Message] as nvarchar(max)) like 'member %'
            """);

        names.Select(n => $"{n[0]}: {n[1]}").Should().BeEquivalentTo(
            "guest Bob: Bob",
            "guest Carl: Carl",
            "guest Dora: Dora",
            "member without: Member Display",
            "member earlier: Earlier Name");

        Convert.ToInt32(await database.ScalarAsync("select count(*) from [yaf_Message] where [UserDisplayName] is null"))
            .Should().Be(0);
    }
}
