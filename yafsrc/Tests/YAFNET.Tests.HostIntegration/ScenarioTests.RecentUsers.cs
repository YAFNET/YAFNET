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

using AngleSharp.Html.Parser;

using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;

/// <summary>
/// The recent users of the board index (host setting): the members of the last 30 days, a member hidden from the
/// active users is only shown to the admins (with the icon of the hidden members).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Board_Index_Shows_The_Recent_Users()
    {
        var visibleId = await this.RegisterAsync("RecentVisible");
        var hiddenId = await this.RegisterAsync("RecentHidden");

        this.Scalar(
            $"""
             update yaf_User set LastVisit = '{DateTime.UtcNow.AddHours(-2):yyyy-MM-dd HH:mm:ss}' where UserID in ({visibleId}, {hiddenId});
             update yaf_User set Flags = Flags | 16 where UserID = {hiddenId};
             select 1
             """);

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("RecentVisible");

        void ClearCache() => this.Host.App.Services.GetRequiredService<IDataCache>().Remove(Constants.Cache.VisitorsInTheLast30Days);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowRecentUsers"] = "true" });
        ClearCache();

        try
        {
            async Task<AngleSharp.Dom.IElement> RecentCardAsync(HttpClient browser)
            {
                var (response, body) = await HtmlForms.GetAsync(browser, "/");

                OkPage(response, body);

                var document = await new HtmlParser().ParseDocumentAsync(body);

                return document.QuerySelectorAll(".card").FirstOrDefault(c => c.QuerySelector(".card-header")?.TextContent.Contains("Recent Users") == true);
            }

            var card = await RecentCardAsync(member);

            card.Should().NotBeNull("the recent users are shown");
            card!.TextContent.Should().Contain("RecentVisible");
            card.TextContent.Should().NotContain("RecentHidden", "the hidden member is not shown to the members");
            card.TextContent.Should().Contain("Users were online within the last 24 hours");

            card = await RecentCardAsync(admin);

            var hidden = card!.QuerySelectorAll("li").Single(li => li.TextContent.Contains("RecentHidden"));

            hidden.QuerySelector(".fa-user-secret").Should().NotBeNull("the admin sees the hidden member with the icon");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowRecentUsers"] = "false" });
            ClearCache();
            this.Scalar($"update yaf_User set Flags = Flags & ~16 where UserID = {hiddenId}; select 1");
        }
    }
}
