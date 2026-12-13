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

namespace YAF.Tests.HostIntegration;

using YAF.Core.Plugins;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The menu links of the plugins: the main menu for everyone, the user menu for members and the host menu for
/// host admins, links to pages and to other sites, the link of the current page is active; a plugin whose links
/// fail is logged and left out, the page is still shown.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Plugin_Menu_Links_Are_Shown_In_The_Menus()
    {
        await this.RegisterAsync("PluginMenuMember");

        this.PluginMenuItems.Items = () =>
            [
                new ForumMenuItem { Text = "Plugin Help", Page = "/Help", Icon = "book", SortOrder = 2 },
                new ForumMenuItem
                {
                    Text = "Plugin Docs",
                    Url = "https://docs.example.com/",
                    Title = "The plugin docs",
                    NewWindow = true,
                    SortOrder = 1
                },
                new ForumMenuItem { Text = "Plugin Missing Page", Page = "/Does/Not/Exist" },
                new ForumMenuItem { Text = "", Url = "https://empty.example.com/" },
                null,
                new ForumMenuItem { Menu = ForumMenu.User, Text = "Plugin User Link", Url = "/plugin/user" },
                new ForumMenuItem { Menu = ForumMenu.Host, Text = "Plugin Host Link", Url = "/plugin/host" }
            ];

        try
        {
            // a guest: only the main menu
            using var guest = this.Host.CreateBrowser();

            var index = await guest.GetStringAsync("/");

            index.Should().Contain("Plugin Docs").And.Contain("Plugin Help");
            index.IndexOf("Plugin Docs", StringComparison.Ordinal).Should()
                .BeLessThan(index.IndexOf("Plugin Help", StringComparison.Ordinal), "sorted by the sort order");

            var docs = Link(index, "Plugin Docs");

            docs.Should().Contain("href=\"https://docs.example.com/\"").And.Contain("target=\"_blank\"")
                .And.Contain("rel=\"noopener\"").And.Contain("title=\"The plugin docs\"")
                .And.Contain("data-plugin-menu-item=\"Main\"").And.Contain("class=\"nav-link\"");

            var help = Link(index, "Plugin Help");

            help.Should().Contain("fa-book").And.NotContain("active");

            index.Should().NotContain("Plugin Missing Page", "the page does not exist")
                .And.NotContain("empty.example.com", "a link without a text is left out")
                .And.NotContain("Plugin User Link").And.NotContain("Plugin Host Link");

            // the link of the current page is active
            var helpPage = await guest.GetStringAsync("/Help");

            Link(helpPage, "Plugin Help").Should().Contain("nav-link active").And.Contain("aria-current=\"page\"");

            // a member: the user menu after a divider, no host menu
            using var member = await this.SignInAsync("PluginMenuMember");

            index = await member.GetStringAsync("/");

            Link(index, "Plugin User Link").Should().Contain("class=\"dropdown-item\"")
                .And.Contain("data-plugin-menu-item=\"User\"");
            index.Should().NotContain("Plugin Host Link");

            // the host admin: the host menu
            using var admin = await this.SignInAsync(HostApplication.AdminName);

            index = await admin.GetStringAsync("/");

            Link(index, "Plugin Host Link").Should().Contain("data-plugin-menu-item=\"Host\"");
            index.Should().Contain("<li><hr class=\"dropdown-divider\"></li>");

            // a plugin whose links fail: logged, the page is shown without them
            this.PluginMenuItems.Items = () => throw new InvalidOperationException("plugin menu broken");

            using var response = await guest.GetAsync("/");
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            body.Should().NotContain("Plugin Docs");
            this.EventLogErrors().Should().Contain(e => e.Contains("plugin menu broken") || e.Contains("FakeMenuItemProvider"));
        }
        finally
        {
            this.PluginMenuItems.Items = null;
            this.Scalar("delete from yaf_EventLog where Description like '%FakeMenuItemProvider%'; select 1");
        }
    }

    /// <summary>
    /// Returns the start tag of the link with the text.
    /// </summary>
    private static string Link(string page, string text)
    {
        var end = page.IndexOf(text, StringComparison.Ordinal);

        end.Should().BeGreaterThan(0, $"the page has the link {text}");

        var start = page.LastIndexOf("<a ", end, StringComparison.Ordinal);

        return page[start..end];
    }
}
