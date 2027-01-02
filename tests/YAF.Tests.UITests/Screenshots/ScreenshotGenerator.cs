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

namespace YAF.Tests.Screenshots;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Playwright;

using YAF.Tests.UITests.Infrastructure;
using YAF.Tests.UITests.Pages;

/// <summary>
/// Creates the screenshots of the README (main.webp, forum.webp, topic.webp and admin.webp, 2560x1440): installs a new
/// forum like the UI tests (IIS Express and LocalDB), fills it with the demo community of <see cref="DemoContent"/> and
/// takes the screenshots as the admin.
/// <para>
/// Run with <c>npm run updateScreenshots</c> in yafsrc\YetAnotherForum.NET or <c>dotnet test --filter "Category=Screenshots"</c>.
/// The images are written to the folder screenshots of the repository, or to the folder of the YAF_SCREENSHOTS_OUTPUT
/// environment variable. They are also shown in the README of the DNN module (repository YAFNET-DNN).
/// Uses the same port, site copy and database as the UI tests, so it can not run at the same time. This class is not in
/// the namespace of the UI tests, because their setup would install the test forum first.
/// </para>
/// </summary>
[TestFixture]
[Explicit("Creates the screenshots of the README, run with --filter Category=Screenshots")]
[Category("Screenshots")]
public class ScreenshotGenerator
{
    /// <summary>
    /// The pages of the users, every user has an own browser context, so all of them are shown as active users.
    /// </summary>
    private readonly Dictionary<string, IPage> userPages = new(StringComparer.OrdinalIgnoreCase);

    private TestSite site;

    private IBrowser browser;

    [Test]
    public async Task CreateScreenshotsAsync()
    {
        var output = OutputFolder();

        using var playwright = await Playwright.CreateAsync();

        this.browser = await playwright.Chromium.LaunchAsync(
                           new BrowserTypeLaunchOptions { Headless = !TestConfig.Headed });

        try
        {
            this.site = await TestSite.StartAsync();

            await this.InstallAsync();
            await this.RegisterMembersAsync();

            var forumIds = await this.CreateForumsAsync();
            var showcaseTopic = await this.CreateTopicsAsync(forumIds);

            await this.TakeScreenshotsAsync(output, forumIds, showcaseTopic);
        }
        finally
        {
            await this.browser.CloseAsync();

            this.site?.Dispose();
        }
    }

    /// <summary>
    /// Gets the folder of the images: the folder screenshots in the repository, or the one of the environment variable.
    /// </summary>
    private static string OutputFolder()
    {
        var output = Environment.GetEnvironmentVariable("YAF_SCREENSHOTS_OUTPUT");

        if (string.IsNullOrWhiteSpace(output))
        {
            output = Path.GetFullPath(Path.Combine(TestSite.FindSiteSource(), "..", "..", "screenshots"));
        }

        Directory.CreateDirectory(output);

        return output;
    }

    /// <summary>
    /// Gets a control of the page by its server id (the client id of a WebForms control ends with it).
    /// </summary>
    private static ILocator Control(IPage page, string id)
    {
        return page.Locator($"[id$='_{id}'], [id='{id}']").First;
    }

    /// <summary>
    /// Clicks a button (with script, some buttons are in a tab that is not shown) and waits for the post back.
    /// </summary>
    private static Task PostBackAsync(IPage page, string id)
    {
        return page.RunAndWaitForPostBackAsync(() => Control(page, id).EvaluateAsync("e => e.click()"));
    }

    private async Task<IPage> NewUserPageAsync(string userName)
    {
        var context = await this.browser.NewContextAsync(
                          new BrowserNewContextOptions
                              {
                                  BaseURL = TestConfig.BaseUrl,
                                  ViewportSize = new ViewportSize { Width = 1280, Height = 900 }
                              });

        context.SetDefaultTimeout(60000);
        context.SetDefaultNavigationTimeout(120000);

        // the cookie notice covers the buttons (and the screenshots)
        await context.AddCookiesAsync(
            [new Cookie { Name = "YAF-AcceptCookies", Value = "true", Url = TestConfig.BaseUrl }]);

        var page = await context.NewPageAsync();

        this.userPages[userName] = page;

        return page;
    }

    /// <summary>
    /// Installs the forum, logs in the admin and turns off the flood control.
    /// </summary>
    private async Task InstallAsync()
    {
        var setupContext = await this.browser.NewContextAsync(
                               new BrowserNewContextOptions { BaseURL = TestConfig.BaseUrl });

        await new InstallWizard(await setupContext.NewPageAsync()).InstallAsync(
            DemoContent.BoardName,
            DemoContent.Admin);

        await setupContext.CloseAsync();

        var page = await this.NewUserPageAsync(DemoContent.Admin);

        await page.GotoAsync("Account/Login");
        await Control(page, "UserName").FillAsync(DemoContent.Admin);
        await Control(page, "Password").FillAsync(TestConfig.AdminPassword);
        await PostBackAsync(page, "LoginButton");

        await page.GotoAsync("Admin/HostSettings");
        await Control(page, "PostFloodDelay").EvaluateAsync("e => e.value = '0'");
        await PostBackAsync(page, "Save");
    }

    private async Task RegisterMembersAsync()
    {
        foreach (var member in DemoContent.Members)
        {
            var page = await this.NewUserPageAsync(member);
            var email = $"{member.ToLowerInvariant()}@localhost.com";
            var started = DateTime.UtcNow;

            await page.GotoAsync("Account/Register");
            await Control(page, "UserName").FillAsync(member);
            await Control(page, "Email").FillAsync(email);
            await Control(page, "Password").FillAsync(TestConfig.TestUserPassword);
            await Control(page, "ConfirmPassword").FillAsync(TestConfig.TestUserPassword);
            await PostBackAsync(page, "CreateUser");

            // the member is logged in after the e-mail address is confirmed
            var mail = await TestMail.WaitForAsync(email, started, this.site);
            await page.GotoAsync(mail.GetLink("Approve"));

            (await page.Locator("[id$='_UserDropDown']").CountAsync()).Should().BePositive($"{member} is logged in");
        }

        await TestContext.Progress.WriteLineAsync("[screenshots] members registered");
    }

    /// <summary>
    /// Renames the category and the forum of the install and creates the others.
    /// </summary>
    /// <returns>Returns the ids of the forums by name.</returns>
    private async Task<Dictionary<string, string>> CreateForumsAsync()
    {
        var page = this.userPages[DemoContent.Admin];

        for (var i = 0; i < DemoContent.Categories.Length; i++)
        {
            var category = DemoContent.Categories[i];

            await page.GotoAsync(i == 0 ? "Admin/EditCategory?c=1" : "Admin/EditCategory");
            await Control(page, "Name").FillAsync(category.Name);
            await Control(page, "SortOrder").FillAsync($"{i + 1}");
            await PostBackAsync(page, "Save");

            for (var j = 0; j < category.Forums.Length; j++)
            {
                var forum = category.Forums[j];

                await page.GotoAsync(i == 0 && j == 0 ? "Admin/EditForum?fa=1" : "Admin/EditForum");
                await Control(page, "Name").FillAsync(forum.Name);
                await Control(page, "Description").FillAsync(forum.Description);
                await Control(page, "CategoryList").SelectOptionAsync(
                    new SelectOptionValue { Label = category.Name },
                    new LocatorSelectOptionOptions { Force = true });
                await Control(page, "SortOrder").FillAsync($"{j + 1}");
                await PostBackAsync(page, "Save");

                page.Url.Should().Contain("Admin/Forums", $"the forum {forum.Name} was saved");
            }
        }

        // the links of the board index have the ids
        await page.GotoAsync(string.Empty);

        var links = await page.EvaluateAsync<string[][]>(
                        "() => [...document.querySelectorAll(\"a[href*='/Topics/']\")].map(a => [a.textContent.trim(), a.getAttribute('href')])");

        var forumIds = new Dictionary<string, string>();

        foreach (var link in links)
        {
            forumIds[link[0]] = Regex.Match(link[1], @"/Topics/(\d+)").Groups[1].Value;
        }

        forumIds.Keys.Should().Contain(DemoContent.Categories.SelectMany(c => c.Forums).Select(f => f.Name));

        await TestContext.Progress.WriteLineAsync("[screenshots] forums created");

        return forumIds;
    }

    /// <summary>
    /// Creates the topics and the replies.
    /// </summary>
    /// <returns>Returns the id of the showcase topic.</returns>
    private async Task<string> CreateTopicsAsync(Dictionary<string, string> forumIds)
    {
        string showcaseTopic = null;

        foreach (var topic in DemoContent.Topics)
        {
            var forumId = forumIds[topic.Forum];
            var page = this.userPages[topic.Author];

            await page.GotoAsync($"PostTopic?f={forumId}");
            await Control(page, "TopicSubjectTextBox").FillAsync(topic.Subject);
            await Control(page, "YafTextEditor").FillAsync(topic.Message);
            await PostBackAsync(page, "PostReply");

            // the list of the topics has the link with the id
            await page.GotoAsync($"Topics/{forumId}-forum");

            var href = await page.Locator("a[href*='/Posts/t']", new PageLocatorOptions { HasTextString = topic.Subject })
                           .First.GetAttributeAsync("href");
            var topicId = Regex.Match(href!, @"Posts/t(\d+)").Groups[1].Value;

            foreach (var (author, message) in topic.Replies)
            {
                var replyPage = this.userPages[author];

                await replyPage.GotoAsync($"PostMessage?t={topicId}&f={forumId}");
                await Control(replyPage, "YafTextEditor").FillAsync(message);
                await PostBackAsync(replyPage, "PostReply");

                replyPage.Url.Should().Contain("/Posts/", $"the reply of {author} in {topic.Subject} was saved");
            }

            if (topic.Showcase)
            {
                showcaseTopic = topicId;
            }
        }

        await TestContext.Progress.WriteLineAsync("[screenshots] topics created");

        return showcaseTopic;
    }

    private async Task TakeScreenshotsAsync(string output, Dictionary<string, string> forumIds, string showcaseTopic)
    {
        var admin = this.userPages[DemoContent.Admin];

        // the statistics are cached since the install
        await admin.GotoAsync("Admin/HostSettings");
        await PostBackAsync(admin, "ResetCacheAll");

        var showcaseForum = DemoContent.Topics.Single(t => t.Showcase).Forum;

        // 1280x720 with a scale of 2: 2560x1440 like the screenshots of YAF.NET 4.x
        await using var context = await this.browser.NewContextAsync(
                                      new BrowserNewContextOptions
                                          {
                                              BaseURL = TestConfig.BaseUrl,
                                              StorageState = await admin.Context.StorageStateAsync(),
                                              ViewportSize = new ViewportSize { Width = 1280, Height = 720 },
                                              DeviceScaleFactor = 2,
                                              ColorScheme = ColorScheme.Light,
                                              Locale = "en-US"
                                          });

        var page = await context.NewPageAsync();

        foreach (var (name, url) in new[]
                     {
                         ("main", string.Empty), ("forum", $"Topics/{forumIds[showcaseForum]}-forum"),
                         ("topic", $"Posts/t{showcaseTopic}-topic"), ("admin", "Admin/Admin")
                     })
        {
            var response = await page.GotoAsync(url);

            response!.Ok.Should().BeTrue($"{url} is shown");

            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await page.EvaluateAsync("() => document.fonts.ready");

            // no blinking caret, no scrollbar
            await page.AddStyleTagAsync(
                new PageAddStyleTagOptions
                    {
                        Content = "* { caret-color: transparent !important; } ::-webkit-scrollbar { display: none; }"
                    });

            // the topic jumps to the last post, the screenshot shows the top of the page
            await page.EvaluateAsync("() => window.scrollTo(0, 0)");
            await page.WaitForTimeoutAsync(500);

            var png = await page.ScreenshotAsync(
                          new PageScreenshotOptions { Animations = ScreenshotAnimations.Disabled });

            File.WriteAllBytes(Path.Combine(output, $"{name}.webp"), await this.ConvertToWebpAsync(png));
        }

        await TestContext.Progress.WriteLineAsync($"[screenshots] saved in {output}");
    }

    /// <summary>
    /// Converts a png to webp with the browser (Playwright only takes png and jpeg screenshots).
    /// </summary>
    private async Task<byte[]> ConvertToWebpAsync(byte[] png)
    {
        await using var context = await this.browser.NewContextAsync();

        var page = await context.NewPageAsync();

        var dataUrl = await page.EvaluateAsync<string>(
                          """
                          async png => {
                              const image = new Image();
                              image.src = 'data:image/png;base64,' + png;
                              await image.decode();

                              const canvas = document.createElement('canvas');
                              canvas.width = image.naturalWidth;
                              canvas.height = image.naturalHeight;
                              canvas.getContext('2d').drawImage(image, 0, 0);

                              return canvas.toDataURL('image/webp', 0.85);
                          }
                          """,
                          Convert.ToBase64String(png));

        dataUrl.Should().StartWith("data:image/webp;base64,");

        return Convert.FromBase64String(dataUrl.Substring(dataUrl.IndexOf(',') + 1));
    }
}
