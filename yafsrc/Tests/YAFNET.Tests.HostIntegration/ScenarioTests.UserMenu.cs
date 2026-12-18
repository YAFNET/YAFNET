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
/// The user menu in the header: the same links as the menu of the account pages on every page, the link of the
/// current page is active; the profile of another member is not the own profile.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task User_Menu_Has_The_Links_Of_The_Profile_Menu()
    {
        var memberId = await this.RegisterAsync("UserMenuMember");
        var otherId = await this.RegisterAsync("UserMenuOther");

        using var guest = this.Host.CreateBrowser();

        (await guest.GetStringAsync("/")).Should().NotContain("dropdown-menu-user");

        using var member = await this.SignInAsync("UserMenuMember");

        var (response, body) = await HtmlForms.GetAsync(member, "/MyDrafts");

        OkPage(response, body);

        static List<string> Links(string html) =>
            [.. Regex.Matches(html, "<a [^>]*href=\"([^\"]+)\"").Select(m => m.Groups[1].Value)];

        var menu = UserMenu(body);

        menu.Should().Contain("UserMenuMember").And.Contain("My Content").And.Contain("My Settings");
        Links(menu).Should().Contain("/MyDrafts").And.Contain("/Profile/DeleteAccount")
            .And.StartWith(Links(ProfileMenu(body)), "both menus have the same links");
        ActiveLinks(menu).Should().ContainSingle().Which.Should().Contain("href=\"/MyDrafts\"");

        // the own profile and the profile of another member
        (_, body) = await HtmlForms.GetAsync(member, $"/UserProfile/{memberId}/UserMenuMember");
        ActiveLinks(UserMenu(body)).Should().ContainSingle();

        (_, body) = await HtmlForms.GetAsync(member, $"/UserProfile/{otherId}/UserMenuOther");
        ActiveLinks(UserMenu(body)).Should().BeEmpty("it is not the profile of the user");
    }

    /// <summary>
    /// Returns the links of the current page.
    /// </summary>
    private static List<string> ActiveLinks(string html) =>
        [.. Regex.Matches(html, "<a [^>]*aria-current=\"page\"[^>]*>").Select(m => m.Value)];

    /// <summary>
    /// Returns the html of the user menu of the page, up to the log out link.
    /// </summary>
    private static string UserMenu(string page)
    {
        var start = page.IndexOf("dropdown-menu-user", StringComparison.Ordinal);

        start.Should().BeGreaterThan(0, "the page has the user menu");

        return page[start..page.IndexOf("id=\"LogOutLink\"", start, StringComparison.Ordinal)];
    }
}
