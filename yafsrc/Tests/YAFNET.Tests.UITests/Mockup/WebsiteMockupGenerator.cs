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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Configuration;

using YAF.Tests.UITests.Infrastructure;

namespace YAF.Tests.UITests.Mockup;

/// <summary>
/// Creates the multi device mockup image of the website (monitor, laptop, tablet and phone).
/// Installs a new board in docker, fills it with the demo community of <see cref="MockupContent"/>,
/// takes a screenshot per device and puts them into the device frames of mockup.html.
/// <para>
/// Run with <c>dotnet test --filter "Category=Mockup"</c>. The image is written to the file of the
/// YAF_MOCKUP_OUTPUT environment variable (e.g. the Img1.png of the website), without it to
/// <c>mockup-output/Img1.png</c> in the test output folder. The single screenshots are kept next to the image.
/// The screenshots of the app (main.webp, forum.webp, topic.webp and admin.webp, 2560x1440 as in the manifest.json,
/// shown in the README as well) are written to wwwroot/assets of YetAnotherForum.NET, or to the folder of the
/// YAF_MOCKUP_ASSETS environment variable.
/// The preview images of the themes (preview-light.webp and preview-dark.webp, 800x500, shown in Admin > Themes) are
/// written to the folders in wwwroot/css/themes of YetAnotherForum.NET, with the css files of these folders.
/// With the YAF_MOCKUP_PAGES environment variable (an existing folder) no images are created, the pages for the preview
/// of the theme builder (https://github.com/YAFNET/YAFNET.ThemeBuilder) are saved in that folder instead.
/// The image of the theme builder (ThemeBuilder.webp, 1360x850) is taken from its website, without docker. It is written to
/// the file of the YAF_MOCKUP_THEMEBUILDER environment variable, without it to <c>mockup-output/ThemeBuilder.webp</c>.
/// The scenario (database) is Sqlite, set YAF_MOCKUP_SCENARIO to use another one (e.g. SqlServer).
/// Uses the same port as the ui tests, so it can not run at the same time.
/// </para>
/// </summary>
[TestFixture]
[Explicit("Creates the website mockup image, run with --filter Category=Mockup")]
[Category("Mockup")]
public class WebsiteMockupGenerator
{
    /// <summary>
    /// The password of all demo users.
    /// </summary>
    private const string Password = "Mockup1234!Demo";

    /// <summary>
    /// The website of the theme builder.
    /// </summary>
    private const string ThemeBuilderUrl = "https://yafnet.github.io/YAFNET.ThemeBuilder/";

    /// <summary>
    /// The colors of the demo theme in the image of the theme builder (the ids of the settings without the prefix).
    /// </summary>
    private static readonly (string Setting, string Color)[] ThemeBuilderColors =
    [
        ("primary", "#0f766e"),
        ("dark", "#134e4a"),
        ("bodyBg", "#fdfbf7"),
        ("bodyBgDark", "#0c1917")
    ];

    private readonly Dictionary<string, IPage> userPages = new(StringComparer.OrdinalIgnoreCase);

    private DatabaseFixture fixture;

    private TestConfig settings;

    private string workDirectory;

    [Test]
    public async Task CreateMockupImageAsync()
    {
        this.settings = LoadSettings();

        this.CreateWorkDirectory();

        this.fixture = CreateFixture();

        try
        {
            // installs the board and registers the first two users
            await this.fixture.InitializeAsync(this.settings);

            await this.CreateUsersAsync();
            await this.CreateForumsAsync();
            var showcaseTopic = await this.CreateTopicsAsync();

            var pages = Environment.GetEnvironmentVariable("YAF_MOCKUP_PAGES");

            if (!string.IsNullOrWhiteSpace(pages))
            {
                await this.SavePagesAsync(pages, showcaseTopic);

                return;
            }

            await this.TakeScreenshotsAsync(showcaseTopic);

            var output = await this.ComposeImageAsync();

            await TestContext.Progress.WriteLineAsync($"🖼️ Mockup image created: {output}");
        }
        finally
        {
            foreach (var page in this.userPages.Values)
            {
                await page.Context.DisposeAsync();
            }

            await this.fixture.DisposeAsync();
        }
    }

    /// <summary>
    /// Creates the image of the theme builder: the board index with a demo theme in the light and the dark mode.
    /// </summary>
    [Test]
    public async Task CreateThemeBuilderImageAsync()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("YAF_MOCKUP_PAGES")))
        {
            Assert.Ignore("Only the pages for the preview of the theme builder are saved");
        }

        this.CreateWorkDirectory();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });

        var page = await browser.NewPageAsync(
                       new BrowserNewPageOptions
                       {
                           ViewportSize = new ViewportSize { Width = 1360, Height = 850 },
                           ColorScheme = ColorScheme.Light,
                           Locale = "en-US"
                       });

        await page.GotoAsync(ThemeBuilderUrl);

        // the summary gets its text after the theme was compiled and the preview is shown
        var summary = page.Locator("#contrastSummary");
        await Assertions.Expect(summary).ToContainTextAsync("Readability:", new() { Timeout = 60_000 });

        foreach (var (setting, color) in ThemeBuilderColors)
        {
            var hex = page.Locator($".color:has(#setting-{setting}) .hex");

            await hex.FillAsync(color);
            await hex.BlurAsync();
        }

        // the preview has the colors after the theme was compiled again
        foreach (var (mode, background) in new[] { ("light", "bodyBg"), ("dark", "bodyBgDark") })
        {
            var root = page.FrameLocator($"iframe[data-mode='{mode}']").Locator("html");

            await Assertions.Expect(root).ToHaveCSSAsync(
                "--bs-primary",
                ThemeBuilderColors.First(c => c.Setting == "primary").Color,
                new() { Timeout = 60_000 });
            await Assertions.Expect(root).ToHaveCSSAsync(
                "--bs-body-bg",
                ThemeBuilderColors.First(c => c.Setting == background).Color,
                new() { Timeout = 60_000 });
        }

        await Assertions.Expect(page.Locator("#status")).ToBeEmptyAsync();

        // the settings were scrolled to the last color
        await page.Locator("#settings").EvaluateAsync("e => e.scrollTo(0, 0)");

        // the readability is checked 400 ms after the last change
        await page.WaitForTimeoutAsync(1500);
        await page.EvaluateAsync("() => document.fonts.ready");

        var png = Path.Combine(this.workDirectory, "themebuilder.png");

        await page.ScreenshotAsync(new PageScreenshotOptions { Path = png, Animations = ScreenshotAnimations.Disabled });

        var output = Environment.GetEnvironmentVariable("YAF_MOCKUP_THEMEBUILDER");

        if (string.IsNullOrWhiteSpace(output))
        {
            output = Path.Combine(this.workDirectory, "ThemeBuilder.webp");
        }

        await SaveAsWebpAsync(browser, png, output);

        await TestContext.Progress.WriteLineAsync($"🎨 Theme builder image created: {output}");
    }

    private void CreateWorkDirectory()
    {
        // not "mockup", that is the folder of the template (the same folder on windows)
        this.workDirectory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "mockup-output");
        Directory.CreateDirectory(this.workDirectory);
    }

    /// <summary>
    /// The settings of the ui tests, with the board and the users of the demo community.
    /// Always a new board in docker, the demo content is not created in a local forum.
    /// </summary>
    private static TestConfig LoadSettings()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath($"{Directory.GetCurrentDirectory()}..//..//..//.//..//")
            .AddJsonFile("appSettings.json", false, false)
            .AddEnvironmentVariables()
            .Build();

        var settings = configuration.GetSection("TestSettings").Get<TestConfig>();

        settings.UseDocker = true;
        settings.NewInstall = true;
        settings.RecordVideos = false;

        settings.TestApplicationName = MockupContent.BoardName;
        settings.AdminUserName = MockupContent.Admin;
        settings.AdminEmail = $"{MockupContent.Admin.ToLower()}@example.com";
        settings.AdminPassword = Password;

        // registered by the fixture after the install
        settings.TestUserName = MockupContent.Members[0];
        settings.TestUserPassword = Password;
        settings.TestUserName2 = MockupContent.Members[1];
        settings.TestUser2Password = Password;

        return settings;
    }

    private static DatabaseFixture CreateFixture()
    {
        var scenario = Environment.GetEnvironmentVariable("YAF_MOCKUP_SCENARIO") ?? "Sqlite";

        return scenario.ToLowerInvariant() switch
        {
            "sqlserver" => new SqlServerFixture(),
            "mysql" => new MySqlFixture(),
            "postgresql" => new PostgreSQLFixture(),
            _ => new SqliteFixture()
        };
    }

    /// <summary>
    /// Registers the other members and logs in every user in an own browser context,
    /// so all of them are shown as active users.
    /// </summary>
    private async Task CreateUsersAsync()
    {
        foreach (var member in MockupContent.Members.Skip(2))
        {
            Assert.That(
                await this.fixture.Page.RegisterUserAsync(this.settings, this.fixture.SmtpServer, member, Password),
                Is.True,
                $"Registering {member} failed");
        }

        foreach (var user in MockupContent.Members.Prepend(MockupContent.Admin))
        {
            var context = await this.fixture.Context.Browser!.NewContextAsync(
                              new BrowserNewContextOptions
                              {
                                  BaseURL = this.settings.TestForumUrl,
                                  ViewportSize = new ViewportSize { Width = 1440, Height = 900 }
                              });

            // the cookie banner covers the buttons (and the screenshots)
            await context.AddCookiesAsync(
                [new Cookie { Name = "YAF-AcceptCookies", Value = "true", Url = this.settings.TestForumUrl }]);

            var page = await context.NewPageAsync();

            Assert.That(await page.LoginUserAsync(this.settings, user, Password), Is.True, $"Login of {user} failed");

            this.userPages[user] = page;
        }

        await TestContext.Progress.WriteLineAsync("👥 users created");
    }

    /// <summary>
    /// Renames the test category and forum of the install and creates the other categories and forums.
    /// </summary>
    private async Task CreateForumsAsync()
    {
        var page = this.userPages[MockupContent.Admin];

        // the members are not flood controlled while the content is created
        await page.GotoAsync($"{this.settings.TestForumUrl}Admin/HostSettings");
        await page.EvaluateAsync("() => document.querySelector('#Input_PostFloodDelay').value = '0'");
        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'Save')]").First);

        // all categories first, the list of the admin page is paged (the categories are not found after the forums)
        var categoryIds = new List<int>();

        for (var i = 0; i < MockupContent.Categories.Length; i++)
        {
            var name = MockupContent.Categories[i].Name;

            if (i == 0)
            {
                // the category of the install
                await this.SaveCategoryAsync(page, 1, name, 1);
                categoryIds.Add(1);
            }
            else
            {
                await this.SaveCategoryAsync(page, 0, name, i + 1);
                categoryIds.Add(await this.CategoryIdAsync(page, name));
            }
        }

        for (var i = 0; i < MockupContent.Categories.Length; i++)
        {
            var forumSortOrder = 1;

            foreach (var forum in MockupContent.Categories[i].Forums)
            {
                // the first forum is the forum of the install
                await this.SaveForumAsync(
                    page,
                    i == 0 && forumSortOrder == 1 ? 1 : null,
                    categoryIds[i],
                    forum,
                    forumSortOrder++);
            }
        }

        await TestContext.Progress.WriteLineAsync("🗂️ forums created");
    }

    private async Task SaveCategoryAsync(IPage page, int categoryId, string name, int sortOrder)
    {
        await page.GotoAsync($"{this.settings.TestForumUrl}Admin/EditCategory/{categoryId}");
        await page.Locator("#Input_Name").FillAsync(name);
        await page.Locator("#Input_SortOrder").FillAsync(sortOrder.ToString());
        await page.SubmitAndWaitAsync(page.Locator("button[formaction*='Save']"));
    }

    private async Task<int> CategoryIdAsync(IPage page, string name)
    {
        await page.GotoAsync($"{this.settings.TestForumUrl}Admin/Forums");

        var categoryId = await page.EvaluateAsync<string>(
                             """
                             name => [...document.querySelectorAll('[data-category-id]')]
                                 .find(card => card.querySelector('.category-name')?.textContent.trim() === name)?.dataset.categoryId ?? null
                             """,
                             name);

        Assert.That(categoryId, Is.Not.Null, $"The category {name} was not created");

        return int.Parse(categoryId);
    }

    private async Task SaveForumAsync(IPage page, int? forumId, int categoryId, MockupForum forum, int sortOrder)
    {
        await page.GotoAsync(
            $"{this.settings.TestForumUrl}Admin/EditForum/false{(forumId.HasValue ? $"/{forumId}" : string.Empty)}");

        await page.Locator("#Input_Name").FillAsync(forum.Name);
        await page.Locator("#Input_Description").FillAsync(forum.Description);
        await page.Locator("#Input_SortOrder").FillAsync(sortOrder.ToString());

        // the select is a Choices.js select (only the selected option is in the form)
        await page.EvaluateAsync(
            """
            id => {
                const select = document.querySelector('#Input_CategoryID');
                select.add(new Option('', id, true, true));
                select.value = id;
            }
            """,
            categoryId.ToString());

        await page.SubmitAndWaitAsync(page.Locator("button[formaction*='Save']"));

        Assert.That(page.Url, Does.Contain("Admin/Forums"), $"The forum {forum.Name} was not saved");
    }

    /// <summary>
    /// Creates the topics and replies, returns the id of the topic shown on the phone.
    /// </summary>
    private async Task<int> CreateTopicsAsync()
    {
        var forumIds = await this.ForumIdsAsync();
        var showcaseTopic = 0;

        foreach (var topic in MockupContent.Topics)
        {
            var topicId = await this.userPages[topic.Author].CreateTopicAsync(
                              this.settings,
                              forumIds[topic.Forum],
                              topic.Subject,
                              topic.Message);

            Assert.That(topicId, Is.Not.Null, $"The topic {topic.Subject} was not created");

            foreach (var (author, message) in topic.Replies)
            {
                await this.ReplyAsync(this.userPages[author], topicId!.Value, message);
            }

            if (topic.Showcase)
            {
                showcaseTopic = topicId!.Value;
            }
        }

        await TestContext.Progress.WriteLineAsync("💬 topics created");

        return showcaseTopic;
    }

    private async Task<Dictionary<string, int>> ForumIdsAsync()
    {
        var page = this.userPages[MockupContent.Admin];

        await page.GotoAsync(this.settings.TestForumUrl);

        var links = await page.EvaluateAsync<string[][]>(
                        """
                        () => [...document.querySelectorAll("a[href*='/forum/']")]
                            .map(a => [a.textContent.trim(), a.getAttribute('href')])
                        """);

        var forumIds = new Dictionary<string, int>();

        foreach (var link in links)
        {
            var match = Regex.Match(link[1], @"/forum/(\d+)/");

            if (match.Success)
            {
                forumIds.TryAdd(link[0], int.Parse(match.Groups[1].Value));
            }
        }

        foreach (var forum in MockupContent.Categories.SelectMany(c => c.Forums))
        {
            Assert.That(forumIds, Does.ContainKey(forum.Name), $"The forum {forum.Name} is not shown on the index");
        }

        return forumIds;
    }

    private async Task ReplyAsync(IPage page, int topicId, string message)
    {
        await page.GotoAsync($"{this.settings.TestForumUrl}topic/{topicId}/topic");

        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'ReplyLink')]").First);

        await page.FrameLocator(".sceditor-container >> iframe").Locator("body").ClickAsync();
        await page.FrameLocator(".sceditor-container >> iframe").Locator("body").FillAsync(message);

        await page.SubmitAndWaitAsync(page.Locator("//*[contains(@formaction,'PostReply')]"));

        // a new post is shown with its id (not approved posts are not)
        Assert.That(page.Url, Does.Contain("/post/"), $"The reply in the topic {topicId} was not created");
    }

    /// <summary>
    /// Saves pages of the forum as a member sees them for the preview of the theme builder: only the html of the body,
    /// without scripts, dialogs, links and tokens, the images are included as data urls. The style sheet of the forum and
    /// its fonts are saved as well.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="showcaseTopic">The id of the showcase topic.</param>
    private async Task SavePagesAsync(string folder, int showcaseTopic)
    {
        Assert.That(Directory.Exists(folder), Is.True, $"The folder {folder} does not exist");

        var forumIds = await this.ForumIdsAsync();
        var showcaseForum = MockupContent.Topics.First(t => t.Showcase).Forum;
        var member = this.userPages.First(user => user.Key != MockupContent.Admin).Value;

        var pages = new (string Name, string Url)[]
                    {
                        ("index", string.Empty),
                        ("forum", $"forum/{forumIds[showcaseForum]}/forum"),
                        ("topic", $"topic/{showcaseTopic}/topic"),
                        ("settings", "Profile/EditSettings")
                    };

        foreach (var (name, url) in pages)
        {
            await member.GotoAsync($"{this.settings.TestForumUrl}{url}");
            await member.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var html = await member.EvaluateAsync<string>(
                           """
                           async () => {
                               const body = document.body.cloneNode(true);

                               body.querySelectorAll('script, link, style, template, .modal, .modal-backdrop, .offcanvas, .toast-container, [data-notify="container"], .cookie-consent, #modal-placeholder, input[type="hidden"], iframe')
                                   .forEach(e => e.remove());

                               for (const image of body.querySelectorAll('img')) {
                                   const response = await fetch(image.src);
                                   const blob = await response.blob();

                                   image.src = await new Promise(resolve => {
                                       const reader = new FileReader();
                                       reader.onload = () => resolve(reader.result);
                                       reader.readAsDataURL(blob);
                                   });
                                   image.removeAttribute('srcset');
                                   image.removeAttribute('loading');
                               }

                               for (const element of [body, ...body.querySelectorAll('*')]) {
                                   for (const { name } of [...element.attributes]) {
                                       if (name.startsWith('on') || name.startsWith('data-') && !name.startsWith('data-bs-') ||
                                           ['action', 'formaction', 'style'].includes(name) && element === body ||
                                           ['action', 'formaction', 'target'].includes(name)) {
                                           element.removeAttribute(name);
                                       }
                                   }

                                   if (element.hasAttribute('href')) {
                                       element.setAttribute('href', '#');
                                   }
                               }

                               body.className = '';

                               return body.innerHTML.replace(/[ \t]*\r?\n\s*/g, '\n').trim();
                           }
                           """);

            Assert.That(html, Does.Not.Contain("__RequestVerificationToken"), $"The page {name} contains a token");

            await File.WriteAllTextAsync(Path.Combine(folder, $"{name}.html"), $"{html}\n");
        }

        File.Copy(WebRootFolder("css", "forum.min.css"), Path.Combine(folder, "forum.min.css"), true);

        foreach (var font in Directory.GetFiles(WebRootFolder("webfonts"), "*.woff2"))
        {
            File.Copy(font, Path.Combine(folder, Path.GetFileName(font)), true);
        }

        await TestContext.Progress.WriteLineAsync($"📄 pages saved in {folder}");
    }

    /// <summary>
    /// Takes the screenshots of the devices as the admin.
    /// </summary>
    private async Task TakeScreenshotsAsync(int showcaseTopic)
    {
        var admin = this.userPages[MockupContent.Admin];

        // the statistics of the dashboard are cached since the install
        await admin.GotoAsync($"{this.settings.TestForumUrl}Admin/HostSettings");
        await admin.RunAndWaitForNextPageAsync(
            () => admin.Locator("button[formaction*='ResetCacheAll']").First
                .EvaluateAsync("b => b.form.requestSubmit(b)"));

        var storageState = await admin.Context.StorageStateAsync();

        // Monitor: the admin dashboard
        await this.ScreenshotAsync(
            storageState,
            "monitor.png",
            new ViewportSize { Width = 1600, Height = 900 },
            false,
            async page => await page.GotoAsync($"{this.settings.TestForumUrl}Admin/Admin"));

        // Laptop: the board index
        await this.ScreenshotAsync(
            storageState,
            "laptop.png",
            new ViewportSize { Width = 1440, Height = 900 },
            false,
            async page => await page.GotoAsync(this.settings.TestForumUrl));

        // Tablet: a new topic is written
        await this.ScreenshotAsync(
            storageState,
            "tablet.png",
            new ViewportSize { Width = 820, Height = 1180 },
            true,
            async page =>
            {
                var forumIds = await this.ForumIdsAsync();

                await page.GotoAsync($"{this.settings.TestForumUrl}PostTopic/{forumIds[MockupContent.Draft.Forum]}");
                await page.Locator("//input[contains(@id,'_TopicSubject')]").FillAsync(MockupContent.Draft.Subject);
                await page.FrameLocator(".sceditor-container >> iframe").Locator("body")
                    .FillAsync(MockupContent.Draft.Message);

                // no focus outline in the screenshot
                await page.EvaluateAsync("() => document.activeElement?.blur()");
            });

        // Phone: the showcase topic
        await this.ScreenshotAsync(
            storageState,
            "phone.png",
            new ViewportSize { Width = 390, Height = 844 },
            true,
            async page => await page.GotoAsync($"{this.settings.TestForumUrl}topic/{showcaseTopic}/topic"));

        await TestContext.Progress.WriteLineAsync("📸 screenshots taken");

        await this.TakeAssetScreenshotsAsync(storageState, showcaseTopic);
        await this.TakeThemeScreenshotsAsync(storageState);
    }

    /// <summary>
    /// Takes the preview images of the themes: the board index in the light and in the dark mode.
    /// </summary>
    private async Task TakeThemeScreenshotsAsync(string storageState)
    {
        var themes = WebRootFolder("css", "themes");

        foreach (var theme in Directory.GetDirectories(themes).OrderBy(folder => folder))
        {
            var name = Path.GetFileName(theme);
            var css = await File.ReadAllTextAsync(Path.Combine(theme, "bootstrap-forum.min.css"));

            foreach (var mode in new[] { "light", "dark" })
            {
                var png = $"theme-{name}-{mode}.png";

                await this.ScreenshotAsync(
                    storageState,
                    png,
                    new ViewportSize { Width = 1280, Height = 800 },
                    false,
                    async page =>
                    {
                        await page.Context.AddCookiesAsync(
                            [new Cookie { Name = "YAF-Theme", Value = mode, Url = this.settings.TestForumUrl }]);

                        // the board keeps its theme, only the style sheet is replaced
                        await page.RouteAsync(
                            "**/css/themes/*/bootstrap-forum.min.css*",
                            route => route.FulfillAsync(
                                new RouteFulfillOptions { ContentType = "text/css; charset=utf-8", Body = css }));

                        await page.GotoAsync(this.settings.TestForumUrl);

                        Assert.That(
                            await page.Locator("html").GetAttributeAsync("data-bs-theme"),
                            Is.EqualTo(mode),
                            "The color mode was not set");
                    });

                await SaveAsWebpAsync(
                    this.fixture.Context.Browser!,
                    Path.Combine(this.workDirectory, png),
                    Path.Combine(theme, $"preview-{mode}.webp"),
                    800);
            }
        }

        await TestContext.Progress.WriteLineAsync($"🎨 preview images of the themes saved in {themes}");
    }

    /// <summary>
    /// Gets a folder in the wwwroot of YetAnotherForum.NET.
    /// </summary>
    /// <param name="folders">The folders below wwwroot.</param>
    /// <returns>The full path.</returns>
    private static string WebRootFolder(params string[] folders)
    {
        // bin/Debug/net10.0 of the ui tests > yafsrc
        return Path.GetFullPath(
            Path.Combine(
            [
                TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "YetAnotherForum.NET", "wwwroot",
                .. folders
            ]));
    }

    /// <summary>
    /// Takes the screenshots of the app in wwwroot/assets (the screenshots of the manifest.json and the README):
    /// the board index, the forum and the topic of the showcase topic and the admin dashboard.
    /// </summary>
    private async Task TakeAssetScreenshotsAsync(string storageState, int showcaseTopic)
    {
        var assets = Environment.GetEnvironmentVariable("YAF_MOCKUP_ASSETS");

        if (string.IsNullOrWhiteSpace(assets))
        {
            assets = WebRootFolder("assets");
        }

        Assert.That(Directory.Exists(assets), Is.True, $"The assets folder {assets} does not exist");

        var forumIds = await this.ForumIdsAsync();
        var showcaseForum = MockupContent.Topics.First(t => t.Showcase).Forum;

        var screens = new (string Name, string Url)[]
                      {
                          ("main", this.settings.TestForumUrl),
                          ("forum", $"{this.settings.TestForumUrl}forum/{forumIds[showcaseForum]}/forum"),
                          ("topic", $"{this.settings.TestForumUrl}topic/{showcaseTopic}/topic"),
                          ("admin", $"{this.settings.TestForumUrl}Admin/Admin")
                      };

        foreach (var (name, url) in screens)
        {
            // 1280x720 with a scale of 2: the 2560x1440 of the manifest.json
            await this.ScreenshotAsync(
                storageState,
                $"{name}.png",
                new ViewportSize { Width = 1280, Height = 720 },
                false,
                async page => await page.GotoAsync(url),
                2);

            await SaveAsWebpAsync(
                this.fixture.Context.Browser!,
                Path.Combine(this.workDirectory, $"{name}.png"),
                Path.Combine(assets, $"{name}.webp"));
        }

        await TestContext.Progress.WriteLineAsync($"📸 screenshots of the app saved in {assets}");
    }

    /// <summary>
    /// Converts a png to webp with the browser (Playwright only takes png and jpeg screenshots).
    /// </summary>
    /// <param name="browser">The browser.</param>
    /// <param name="png">The path of the png.</param>
    /// <param name="webp">The path of the webp.</param>
    /// <param name="width">The width of the webp, the width of the png if it is not set.</param>
    private static async Task SaveAsWebpAsync(IBrowser browser, string png, string webp, int? width = null)
    {
        await using var context = await browser.NewContextAsync();

        var page = await context.NewPageAsync();

        var dataUrl = await page.EvaluateAsync<string>(
                          """
                          async ([png, width]) => {
                              const image = new Image();
                              image.src = 'data:image/png;base64,' + png;
                              await image.decode();

                              const canvas = document.createElement('canvas');
                              canvas.width = Number(width) || image.naturalWidth;
                              canvas.height = Math.round(image.naturalHeight * canvas.width / image.naturalWidth);

                              const context = canvas.getContext('2d');
                              context.imageSmoothingQuality = 'high';
                              context.drawImage(image, 0, 0, canvas.width, canvas.height);

                              return canvas.toDataURL('image/webp', 0.85);
                          }
                          """,
                          new[] { Convert.ToBase64String(await File.ReadAllBytesAsync(png)), $"{width}" });

        Assert.That(dataUrl, Does.StartWith("data:image/webp;base64,"), $"{png} was not converted to webp");

        await File.WriteAllBytesAsync(webp, Convert.FromBase64String(dataUrl[(dataUrl.IndexOf(',') + 1)..]));
    }

    private async Task ScreenshotAsync(
        string storageState,
        string fileName,
        ViewportSize viewport,
        bool mobile,
        Func<IPage, Task> show,
        float? scale = null)
    {
        await using var context = await this.fixture.Context.Browser!.NewContextAsync(
                                      new BrowserNewContextOptions
                                      {
                                          BaseURL = this.settings.TestForumUrl,
                                          StorageState = storageState,
                                          ViewportSize = viewport,
                                          DeviceScaleFactor = scale ?? (mobile ? 2 : 1),
                                          IsMobile = mobile,
                                          HasTouch = mobile
                                      });

        var page = await context.NewPageAsync();

        await show(page);

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.EvaluateAsync("() => document.fonts.ready");

        // the topic jumps to the last post, the screenshot shows the top of the page
        await page.EvaluateAsync("() => window.scrollTo(0, 0)");
        await page.WaitForTimeoutAsync(500);

        // the numbers of the dashboard count up to their value
        await page.WaitForFunctionAsync(
            """
            () => [...document.querySelectorAll('.stats[data-count-target]')]
                .every(el => el.textContent.trim().replace(/\D/g, '') === el.dataset.countTarget.replace(/\D/g, ''))
            """);

        // no blinking caret, no scrollbar
        await page.AddStyleTagAsync(
            new PageAddStyleTagOptions
            {
                Content = "* { caret-color: transparent !important; } ::-webkit-scrollbar { display: none; }"
            });

        await page.ScreenshotAsync(
            new PageScreenshotOptions { Path = Path.Combine(this.workDirectory, fileName), Animations = ScreenshotAnimations.Disabled });
    }

    /// <summary>
    /// Puts the screenshots into the device frames and saves the image with a transparent background.
    /// </summary>
    /// <returns>The path of the image.</returns>
    private async Task<string> ComposeImageAsync()
    {
        var template = Path.Combine(TestContext.CurrentContext.TestDirectory, "Mockup", "mockup.html");
        var html = Path.Combine(this.workDirectory, "mockup.html");

        File.Copy(template, html, true);

        var output = Environment.GetEnvironmentVariable("YAF_MOCKUP_OUTPUT");

        if (string.IsNullOrWhiteSpace(output))
        {
            output = Path.Combine(this.workDirectory, "Img1.png");
        }

        await using var context = await this.fixture.Context.Browser!.NewContextAsync(
                                      new BrowserNewContextOptions
                                      {
                                          ViewportSize = new ViewportSize { Width = 2000, Height = 1160 },
                                          DeviceScaleFactor = 1
                                      });

        var page = await context.NewPageAsync();

        await page.GotoAsync(new Uri(html).AbsoluteUri);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.Locator("#stage").ScreenshotAsync(
            new LocatorScreenshotOptions { Path = output, OmitBackground = true });

        return output;
    }
}
