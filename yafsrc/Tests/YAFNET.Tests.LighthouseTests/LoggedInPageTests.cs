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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.Playwright;

using YAF.Tests.Utils.Extensions;

namespace YAF.Tests.LighthouseTests;

/// <summary>
/// Runs a lighthouse audit on all forum pages that need a login, as the admin user
/// (who can open the user, moderator and admin pages).
/// </summary>
/// <remarks>
/// The admin is logged in once with playwright, the cookies are saved as storage state file and
/// added to the browser of each audit.
/// Not audited: the install pages, logout, the error and info page and the pages only opened by an
/// email link (approve, reset password, authorize), the site map (xml) and the post link (redirects to the topic).
/// </remarks>
[TestFixture]
public class LoggedInPageTests : Setup
{
    private IPlaywright playwright;

    private IBrowser browser;

    private IBrowserContext context;

    private string storageState;

    /// <summary>
    /// Gets the pages to audit. Either a fixed relative url (the placeholders {forumId} and {topicId}
    /// are replaced with the test forum and topic of the test settings), or a page that is opened by a
    /// link on another page, because it needs the id of a user, message, album, ...
    /// </summary>
    /// <remarks>
    /// The arguments are the url, or the page that contains the link, the regex of the link (or <c>null</c>)
    /// and the text that is added to the link (for the tabs of the edit user page).
    /// </remarks>
    public static IEnumerable<TestCaseData> Pages()
    {
        // Forum
        yield return Page("Members");
        yield return Page("Team");
        yield return Page("ActiveUsers");
        yield return Page("Search");
        yield return Page("Search?search=test", "Search_Results");
        yield return Page("PostTopic/{forumId}", "PostTopic");
        yield return Page("EmailTopic/{topicId}", "EmailTopic");
        yield return Page("PrintTopic/{topicId}", "PrintTopic");
        yield return Linked("PostMessage", "topic/{topicId}/test/1", @"/PostMessage\?");
        yield return Linked("EditMessage", "topic/{topicId}/test/1", "/EditMessage/");
        yield return Linked("MoveMessage", "topic/{topicId}/test/1", "/MoveMessage/");
        yield return Linked("DeleteMessage", "topic/{topicId}/test/1", "/DeleteMessage/");
        yield return Linked("ReportPost", "topic/{topicId}/test/1", "/ReportPost/");
        yield return Linked("MessageHistory", "topic/{topicId}/test/1", "/MessageHistory");
        yield return Linked("PollEdit", "topic/{topicId}/test/1", "/PollEdit");
        yield return Linked("UserProfile", "Members", "/user/[0-9]+/");
        yield return Linked("Email", "Members", "/user/[0-9]+/", null, "/Email/");
        yield return Linked("Albums", "MyAccount", "/Albums/");
        yield return Linked("Album", "MyAccount", "/Albums/", null, "/Album/");
        yield return Linked("EditAlbumImages", "MyAccount", "/Albums/", null, "/EditAlbumImages/");

        // Account and profile
        yield return Page("MyAccount");
        yield return Page("MyAchievements");
        yield return Page("MyFriends");
        yield return Page("MyMessages");
        yield return Page("MyTopics");
        yield return Page("Notification");
        yield return Page("Profile/Attachments");
        yield return Page("Profile/BlockOptions");
        yield return Page("Profile/ChangePassword");
        yield return Page("Profile/DeleteAccount");
        yield return Page("Profile/EditAvatar");
        yield return Page("Profile/EditProfile");
        yield return Page("Profile/EditSettings");
        yield return Page("Profile/EditSignature");
        yield return Page("Profile/Subscriptions");

        // Moderate
        yield return Page("Moderate/Moderate");
        yield return Page("Moderate/Forums/{forumId}", "Moderate_Forums");
        yield return Page("Moderate/ReportedPosts/{forumId}", "Moderate_ReportedPosts");
        yield return Page("Moderate/UnapprovedPosts/{forumId}", "Moderate_UnapprovedPosts");

        // Admin
        foreach (var name in new[]
                 {
                     "Admin", "Boards", "BoardAnnouncement", "Settings", "Forums", "BannedCountries",
                     "BannedEmails", "BannedIps", "BannedNames", "BannedUserAgents", "AccessMasks", "Groups",
                     "Users", "Ranks", "Mail", "MailQueue", "Medals", "Achievements", "PageAccessList", "ProfileDefinitions",
                     "Prune", "Restore", "Pm", "EventLog", "SpamLog", "RegisterUser", "ReplaceWords", "SpamWords",
                     "BBCodes", "Languages", "ReIndex", "RunSql", "Backup", "TestData", "RestartApp", "Digest",
                     "Attachments", "Tags", "EditAccessMask", "EditBoard", "EditCategory", "EditGroup", "EditMedal",
                     "EditAchievement", "EditRank", "EditBBCode"
                 })
        {
            yield return Page($"Admin/{name}", $"Admin_{name}");
        }

        foreach (var tab in new[]
                 {
                     "ServerInfo", "Setup", "Features", "Display", "Adverts", "Permission", "Avatars", "Cache", "Search", "Log"
                 })
        {
            yield return Page($"Admin/HostSettings/{tab}", $"Admin_HostSettings_{tab}");
        }

        yield return Linked("Admin_EditBoard_Existing", "Admin/Boards", "/Admin/EditBoard/[0-9]+");
        yield return Linked("Admin_EditCategory_Existing", "Admin/Forums", "/Admin/EditCategory/[0-9]+");
        yield return Linked("Admin_EditForum", "Admin/Forums", "/Admin/EditForum/false/[0-9]+");
        yield return Linked("Admin_DeleteForum", "Admin/Forums", "/Admin/DeleteForum/");
        yield return Linked("Admin_EditGroup_Existing", "Admin/Groups", "/Admin/EditGroup/[0-9]+");
        yield return Linked("Admin_EditAccessMask_Existing", "Admin/AccessMasks", "/Admin/EditAccessMask/[0-9]+");
        yield return Linked("Admin_EditRank_Existing", "Admin/Ranks", "/Admin/EditRank/[0-9]+");
        yield return Linked("Admin_EditBBCode_Existing", "Admin/BBCodes", "/Admin/EditBBCode/[0-9]+");
        yield return Linked("Admin_EditMedal_Existing", "Admin/Medals", @"/Admin/EditMedal\?");
        yield return Linked("Admin_EditAchievement_Existing", "Admin/Achievements", @"/Admin/EditAchievement\?");
        yield return Linked("Admin_EditLanguage", "Admin/Languages", "/Admin/EditLanguage/");
        yield return Linked("Admin_PageAccessEdit", "Admin/PageAccessList", "/Admin/PageAccessEdit/");

        // the tabs of the edit user page, for an other user than the admin, so that all tabs are shown
        for (var view = 1; view <= 11; view++)
        {
            yield return Linked($"Admin_EditUser_View{view}", "Admin/Users", "/Admin/EditUser/[0-9]+", $"/View{view}");
        }
    }

    /// <summary>
    /// Logs the admin in and saves the cookies as storage state file.
    /// </summary>
    [OneTimeSetUp]
    public async Task LoginAsync()
    {
        this.playwright = await Playwright.CreateAsync();
        this.browser = await this.playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        this.context = await this.browser.NewContextAsync(new BrowserNewContextOptions { IgnoreHTTPSErrors = true });

        var page = await this.context.NewPageAsync();

        Assert.That(
            await page.LoginUserAsync(this.TestSettings, this.TestSettings.AdminUserName, this.TestSettings.AdminPassword),
            Is.True,
            "Login failed");

        await page.CloseAsync();

        this.storageState = Path.Combine(TestContext.CurrentContext.WorkDirectory, "lighthouse-admin-state.json");

        await this.context.StorageStateAsync(new BrowserContextStorageStateOptions { Path = this.storageState });
    }

    /// <summary>
    /// Closes the browser and deletes the storage state file with the login cookies.
    /// </summary>
    [OneTimeTearDown]
    public async Task CloseAsync()
    {
        if (this.context is not null)
        {
            await this.context.CloseAsync();
        }

        if (this.browser is not null)
        {
            await this.browser.CloseAsync();
        }

        this.playwright?.Dispose();

        if (this.storageState is not null && File.Exists(this.storageState))
        {
            File.Delete(this.storageState);
        }
    }

    /// <summary>
    /// Audits the page as logged-in admin.
    /// </summary>
    /// <param name="path">The relative url of the page, or of the page that contains the link.</param>
    /// <param name="link">The regex of the link to the page, or <c>null</c> to audit the <paramref name="path"/>.</param>
    /// <param name="suffix">The text that is added to the link.</param>
    /// <param name="nextLink">The regex of the link to the page, that is on the page opened by the <paramref name="link"/>.</param>
    [TestCaseSource(nameof(Pages))]
    public async Task LoggedInPagePerformanceTest(string path, string link, string suffix, string nextLink)
    {
        path = path.Replace("{forumId}", this.TestSettings.TestForumId.ToString())
            .Replace("{topicId}", this.TestSettings.TestTopicId.ToString());

        if (link is not null)
        {
            path = await this.FindLinkAsync(path, link);

            if (nextLink is not null)
            {
                path = await this.FindLinkAsync(path, nextLink);
            }

            path += suffix;
        }

        await this.CheckAccessAsync(path);

        // the search, user and seo pages have a noindex robots meta tag for logged-in users too
        await this.AuditAsync(path, false, this.storageState);
    }

    /// <summary>
    /// Ignores the test if the admin can not open the page (the forum redirects to the info page,
    /// e.g. access denied, when the board settings hide the page or a host admin can not delete the own account),
    /// otherwise lighthouse would audit the info page.
    /// </summary>
    private async Task CheckAccessAsync(string path)
    {
        var page = await this.context.NewPageAsync();

        try
        {
            await page.GotoAsync($"{this.TestSettings.TestForumUrl}{path.TrimStart('/')}");

            var finalPath = new Uri(page.Url).AbsolutePath;

            if (finalPath.Contains("/Info/", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Ignore($"/{path} redirects to {finalPath}");
            }
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    /// <summary>
    /// A page with a fixed url.
    /// </summary>
    private static TestCaseData Page(string path, string name = null)
    {
        return new TestCaseData(path, null, null, null).SetName($"Lighthouse_User_{name ?? path.Replace('/', '_')}");
    }

    /// <summary>
    /// A page that is opened by the first link that matches the regex on an other page.
    /// </summary>
    private static TestCaseData Linked(string name, string page, string link, string suffix = null, string nextLink = null)
    {
        return new TestCaseData(page, link, suffix, nextLink).SetName($"Lighthouse_User_{name}");
    }

    /// <summary>
    /// Opens the page as admin and returns the relative url of the first link that matches the regex,
    /// the test is ignored if the page has no such link (e.g. the feature is disabled or there is no data).
    /// </summary>
    private async Task<string> FindLinkAsync(string path, string link)
    {
        var page = await this.context.NewPageAsync();

        try
        {
            await page.GotoAsync($"{this.TestSettings.TestForumUrl}{path.TrimStart('/')}");

            var hrefs = await page.EvaluateAsync<string[]>(
                "() => [...document.querySelectorAll('a[href]')].map(a => a.pathname + a.search)");

            var regex = new Regex(link, RegexOptions.IgnoreCase);

            var href = hrefs.FirstOrDefault(regex.IsMatch);

            if (href is null)
            {
                Assert.Ignore($"No link that matches {link} on /{path}");
            }

            var root = new Uri(this.TestSettings.TestForumUrl).AbsolutePath;

            return href.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? href[root.Length..] : href;
        }
        finally
        {
            await page.CloseAsync();
        }
    }
}
