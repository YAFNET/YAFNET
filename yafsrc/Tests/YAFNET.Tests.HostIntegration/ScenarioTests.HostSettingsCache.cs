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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
namespace YAF.Tests.HostIntegration;

using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;

/// <summary>
/// Admin > Host Settings: the buttons that clear a cache (after the board index filled the caches) and the page is
/// only for the host admin.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Host_Admin_Clears_The_Caches()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/HostSettings";

        foreach (var handler in new[]
                 {
                     "ForumStatisticsCacheReset", "BoardUserStatsCacheReset", "ActiveDiscussionsCacheReset",
                     "BoardModeratorsCacheReset", "UserLazyDataCacheReset"
                 })
        {
            // the board index fills the caches
            var (index, indexBody) = await HtmlForms.GetAsync(admin, "/");

            OkPage(index, indexBody);

            var (response, body) = await HtmlForms.SubmitAsync(admin, Page, handler);

            OkPage(response, body);
            body.Should().Contain("The cache was cleared.", handler);
        }
    }

    [Test]
    public async Task Host_Admin_Clears_The_Cache_Of_The_Current_Board_And_Of_All_Boards()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/HostSettings";

        var cache = this.Host.App.Services.GetRequiredService<IDataCache>();

        // an entry of another board (the keys end with $boardId)
        const string OtherBoardKey = $"{Constants.Cache.YafCacheKey}$HostSettingsCacheTest$999";

        foreach (var (handler, message, otherBoardKept) in new[]
                 {
                     ("ResetCacheBoard", "The cache of the current board was cleared.", true),
                     ("ResetCacheAllBoards", "The cache of all boards was cleared.", false)
                 })
        {
            // the board index fills the caches
            var (index, indexBody) = await HtmlForms.GetAsync(admin, "/");

            OkPage(index, indexBody);

            System.Runtime.Caching.MemoryCache.Default[OtherBoardKey] = "other board";

            cache.Count().Should().BeGreaterThan(0, handler);

            var (response, body) = await HtmlForms.SubmitAsync(admin, Page, handler);

            OkPage(response, body);
            body.Should().Contain(message, handler);

            System.Runtime.Caching.MemoryCache.Default.Contains(OtherBoardKey).Should().Be(otherBoardKept, handler);
        }
    }

    [Test]
    public async Task Host_Admin_Sets_The_Days_After_Which_The_Ip_Addresses_Of_The_Event_Log_Are_Removed()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Setting = "select Value from yaf_Registry where lower(Name) = 'eventloganonymizedays' and BoardID = 1";

        try
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/HostSettings",
                "Save",
                new Dictionary<string, string> { ["Input.EventLogAnonymizeDays"] = "30" });

            OkPage(response, body);

            this.Value(Setting)?.ToString().Should().Be("30");

            (_, body) = await HtmlForms.GetAsync(admin, "/Admin/HostSettings");
            body.Should().Contain("Remove IP addresses after (days)").And.Contain("id=\"Input_EventLogAnonymizeDays\"");
        }
        finally
        {
            this.Scalar("delete from yaf_Registry where lower(Name) = 'eventloganonymizedays'; select 1");
        }
    }

    [Test]
    public async Task Host_Settings_Are_Only_For_The_Host_Admin()
    {
        var boardAdminId = await this.RegisterAsync("BoardAdminHostSettings");

        using var host = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            host,
            "/Admin/Users",
            "BulkAddRole",
            new Dictionary<string, string> { ["SelectedUsers"] = boardAdminId.ToString(), ["BulkRole"] = this.AdministratorsGroupId() });

        OkPage(response, body);

        using var boardAdmin = await this.SignInAsync("BoardAdminHostSettings");

        (response, _) = await HtmlForms.GetAsync(boardAdmin, "/Admin/HostSettings");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "only the host admin can change the host settings");
    }
}
