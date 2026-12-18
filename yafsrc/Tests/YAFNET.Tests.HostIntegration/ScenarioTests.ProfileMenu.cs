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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The menu of the account pages: it is shown on the account pages and on the pages with the own content (my topics,
/// my drafts, ...), the link of the current page is active, new messages and friend requests are counted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Profile_Menu_Is_Shown_On_The_Own_Pages()
    {
        var memberId = await this.RegisterAsync("ProfileMenuMember");
        var otherId = await this.RegisterAsync("ProfileMenuOther");

        // before the first page of the member, the counts are cached
        this.Scalar(
            $"insert into yaf_Buddy (FromUserID, ToUserID, Approved, Requested) values ({otherId}, {memberId}, 0, '2026-01-01 00:00:00'); select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        try
        {
            using var member = await this.SignInAsync("ProfileMenuMember");

            string[] pages =
            [
                "/MyAccount", "/Notification", "/MyMessages", "/MyFriends", "/MyTopics", "/MyDrafts", "/MyBookmarks",
                $"/Albums/{memberId}", "/MyAchievements", "/Profile/EditProfile", "/Profile/BlockOptions"
            ];

            foreach (var page in pages)
            {
                var (response, body) = await HtmlForms.GetAsync(member, page);

                OkPage(response, body);

                var active = Regex.Matches(ProfileMenu(body), "<a [^>]*aria-current=\"page\"[^>]*>");

                active.Should().ContainSingle($"{page} is in the menu");
                active[0].Value.Should().ContainEquivalentOf($"href=\"{page}", "the link of the page is active");
            }

            // the first friend request of a member without friends: the link and the number are in the menu
            var (_, account) = await HtmlForms.GetAsync(member, "/MyAccount");

            ProfileMenu(account).Should().Contain("My Content").And.Contain("My Friends").And.Contain("(1 pending)");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });
        }
    }

    [Test]
    public async Task Profile_Menu_Is_Not_Shown_On_The_Albums_Of_Other_Members()
    {
        var ownerId = await this.RegisterAsync("ProfileMenuAlbumOwner");
        await this.RegisterAsync("ProfileMenuAlbumVisitor");

        this.Scalar(
            $"insert into yaf_UserAlbum (UserID, Title, Updated) values ({ownerId}, 'Menu Album', '2026-01-01 00:00:00'); select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        try
        {
            using var visitor = await this.SignInAsync("ProfileMenuAlbumVisitor");

            var (response, body) = await HtmlForms.GetAsync(visitor, $"/Albums/{ownerId}");

            OkPage(response, body);
            body.Should().Contain("Menu Album").And.NotContain("id=\"ProfileMenu\"");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });
        }
    }

    /// <summary>
    /// Returns the html of the profile menu of the page.
    /// </summary>
    private static string ProfileMenu(string page)
    {
        var start = page.IndexOf("id=\"ProfileMenu\"", StringComparison.Ordinal);

        start.Should().BeGreaterThan(0, "the page has the profile menu");

        return page[start..page.IndexOf("</nav>", start, StringComparison.Ordinal)];
    }
}
