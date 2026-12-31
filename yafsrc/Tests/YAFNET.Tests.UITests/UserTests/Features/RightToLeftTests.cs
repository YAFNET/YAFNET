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

using YAF.Tests.UITests.Infrastructure;
using YAF.Types.Constants;

namespace YAF.Tests.UITests.UserTests.Features;

/// <summary>
/// The pages of the forum in Hebrew, they are mirrored (right to left).
/// </summary>
public class RightToLeftTests(ComposeScenario scenario) : DatabaseTestBase(scenario)
{
    /// <summary>
    /// The admin pages that can't be opened without an id, or that start something.
    /// </summary>
    private readonly static ForumPages[] SkippedPages =
    [
        ForumPages.Admin_PageAccessEdit, ForumPages.Admin_EditForum, ForumPages.Admin_DeleteForum,
        ForumPages.Admin_EditLanguage, ForumPages.Admin_EditUser, ForumPages.Admin_TestData
    ];

    /// <summary>
    /// The widths of a desktop and a phone.
    /// </summary>
    private readonly static (int Width, int Height)[] Sizes = [(1280, 900), (390, 844)];

    /// <summary>
    /// Every page is mirrored, has only the style sheets for right-to-left languages and is not wider than the
    /// window: nothing can be scrolled sideways, and nothing is outside of the window.
    /// </summary>
    [Test]
    [Description("The pages are mirrored in Hebrew and fit into the window of a desktop and a phone")]
    public Task PagesFitIntoTheWindowTest()
    {
        return this.InHebrewAsync(
            async page =>
            {
                var paths = Enum.GetValues<ForumPages>().Except(SkippedPages)
                    .Select(name => name.ToString())
                    .Where(name => name.StartsWith("Admin_"))
                    .Select(name => name.Replace('_', '/'))
                    .Concat(
                    [
                        "",
                        $"Topics/{this.TestSettings.TestForumId}/forum",
                        $"topic/{this.TestSettings.TestTopicId}/topic",
                        $"PostTopic/{this.TestSettings.TestForumId}",
                        $"PostMessage?t={this.TestSettings.TestTopicId}",
                        "Search", "Members", "Calendar", "Help", "Team", "ActiveUsers", "Privacy",
                        "MyAccount", "MyTopics", "MyMessages", "MyFriends",
                        "Profile/EditProfile", "Profile/EditSettings", "Profile/EditSignature", "Profile/EditAvatar",
                        "Profile/ChangePassword", "Profile/BlockOptions", "Profile/Subscriptions", "Profile/Attachments"
                    ])
                    .ToList();

                var failures = new List<string>();

                foreach (var path in paths)
                {
                    var response = await page.GotoAsync($"{this.TestSettings.TestForumUrl}{path}");

                    if (response is not { Ok: true })
                    {
                        failures.Add($"/{path}: {response?.Status}");
                        continue;
                    }

                    foreach (var (width, height) in Sizes)
                    {
                        await page.SetViewportSizeAsync(width, height);

                        // the menus and the editor follow the new size
                        await Task.Delay(300);

                        var problems = await FindProblemsAsync(page);

                        if (problems.Length == 0)
                        {
                            continue;
                        }

                        failures.Add($"/{path} ({width} px): {string.Join("; ", problems)}");

                        var screenshot = Path.Combine(
                            TestContext.CurrentContext.WorkDirectory,
                            $"rtl-{this.Scenario}-{Regex.Replace(path, "[^A-Za-z0-9]+", "-")}-{width}.png");

                        await page.ScreenshotAsync(new PageScreenshotOptions { Path = screenshot });
                        TestContext.AddTestAttachment(screenshot);
                    }
                }

                Assert.That(failures, Is.Empty, string.Join(Environment.NewLine, failures));
            });
    }

    /// <summary>
    /// The text of the quick reply starts at the right edge, and so does the list of the users for a mention.
    /// </summary>
    [Test]
    [Description("The list of the mentioned users opens at the right edge in Hebrew")]
    public Task MentionsOpenAtTheRightEdgeTest()
    {
        return this.InHebrewAsync(
            async page =>
            {
                await page.GotoAsync($"{this.TestSettings.TestForumUrl}topic/{this.TestSettings.TestTopicId}/topic");

                var editor = page.Locator("textarea.BBCodeEditor");

                try
                {
                    // the users are loaded after 3 letters
                    await editor.PressSequentiallyAsync(
                        $"@{this.TestSettings.AdminUserName[..3]}",
                        new LocatorPressSequentiallyOptions { Delay = 50 });

                    var users = page.Locator(".dropdown-mentions");

                    await Assertions.Expect(users.Locator("li").First).ToBeVisibleAsync();

                    var editorBox = await editor.BoundingBoxAsync();
                    var usersBox = await users.BoundingBoxAsync();

                    Assert.That(
                        usersBox!.X + usersBox.Width,
                        Is.EqualTo(editorBox!.X + editorBox.Width - 20).Within(2),
                        "The list is not at the right edge");
                }
                finally
                {
                    // no draft for the next test
                    await editor.FillAsync(string.Empty);
                }
            });
    }

    /// <summary>
    /// The list of the users for a mention opens at the right edge of the WYSIWYG editor, its content is a page of
    /// its own.
    /// </summary>
    [Test]
    [Description("The list of the mentioned users opens at the right edge of the WYSIWYG editor in Hebrew")]
    public Task MentionsOpenAtTheRightEdgeOfTheWysiwygEditorTest()
    {
        return this.InHebrewAsync(
            async page =>
            {
                await page.GotoPostPageAsync($"{this.TestSettings.TestForumUrl}PostMessage?t={this.TestSettings.TestTopicId}");

                var content = page.FrameLocator(".sceditor-container iframe").Locator("body");

                await content.ClickAsync();

                try
                {
                    // the users are loaded after 3 letters, the next letter shows them
                    await page.Keyboard.TypeAsync($"@{this.TestSettings.AdminUserName[..3]}", new KeyboardTypeOptions { Delay = 50 });
                    await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
                    await page.Keyboard.TypeAsync(this.TestSettings.AdminUserName[3..4]);

                    var users = page.FrameLocator(".sceditor-container iframe").Locator(".dropdown-mentions");

                    await Assertions.Expect(users.Locator("li").First).ToBeVisibleAsync();

                    var contentBox = await content.BoundingBoxAsync();
                    var usersBox = await users.BoundingBoxAsync();

                    Assert.That(
                        usersBox!.X + usersBox.Width,
                        Is.EqualTo(contentBox!.X + contentBox.Width - 20).Within(2),
                        "The list is not at the right edge");
                }
                finally
                {
                    // no draft for the next test
                    await content.PressAsync("Control+a");
                    await content.PressAsync("Delete");
                }
            });
    }

    /// <summary>
    /// Finds what is wrong with the direction and the width of the page.
    /// </summary>
    private static Task<string[]> FindProblemsAsync(IPage page)
    {
        return page.EvaluateAsync<string[]>(
            """
            () => {
                const problems = [];
                const root = document.documentElement;
                const width = root.clientWidth;

                if (root.dir !== 'rtl') {
                    problems.push('the page is not right to left');
                }

                // the flags have no left or right
                [...document.styleSheets].map(sheet => sheet.href)
                    .filter(href => href && href.startsWith(location.origin) && !href.includes('.rtl.') && !href.includes('flag-icons'))
                    .forEach(href => problems.push('not mirrored: ' + href));

                if (root.scrollWidth > width + 1) {
                    problems.push('can be scrolled sideways, ' + (root.scrollWidth - width) + ' px');
                }

                // content on the right side can't be reached by scrolling, the browser does not report it
                const isClipped = element => {
                    for (let parent = element.parentElement; parent && parent !== document.body; parent = parent.parentElement) {
                        if (getComputedStyle(parent).overflowX !== 'visible') {
                            return true;
                        }
                    }

                    return false;
                };

                [...document.body.querySelectorAll('*')]
                    .filter(element => {
                        const box = element.getBoundingClientRect();

                        return box.width > 1 && box.height > 1 && (box.left < -2 || box.right > width + 2)
                            && !element.closest('.visually-hidden, .visually-hidden-focusable')
                            && element.checkVisibility({ opacityProperty: true, visibilityProperty: true })
                            && !isClipped(element);
                    })
                    .slice(0, 3)
                    .forEach(element => problems.push('outside: ' + element.tagName + ' ' + element.className));

                return problems;
            }
            """);
    }

    /// <summary>
    /// Runs the test as admin with the forum in Hebrew, afterwards the admin has the old language again.
    /// </summary>
    private Task InHebrewAsync(Func<IPage, Task> test)
    {
        return this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                Assert.That(
                    await page.LoginUserAsync(this.TestSettings, this.TestSettings.AdminUserName, this.TestSettings.AdminPassword),
                    Is.True,
                    "Login failed");

                // the users can choose a language (like the language test of the profile, the setting stays on)
                await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/HostSettings/Permission");

                var allowLanguage = page.Locator("#Input_AllowUserLanguage");

                if (!await allowLanguage.IsCheckedAsync())
                {
                    await allowLanguage.CheckAsync();
                    await page.SubmitAndWaitAsync(page.Locator("button[formaction*='Save']:visible").First);
                }

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                var oldLanguage = await page.Locator("#Language").InputValueAsync();
                var oldSize = page.ViewportSize;

                try
                {
                    await this.SetLanguageAsync(page, "he-IL");

                    await test(page);
                }
                finally
                {
                    if (oldSize != null)
                    {
                        await page.SetViewportSizeAsync(oldSize.Width, oldSize.Height);
                    }

                    await this.SetLanguageAsync(page, oldLanguage);
                }
            });
    }

    /// <summary>
    /// Saves the language of the logged-in user.
    /// </summary>
    private async Task SetLanguageAsync(IPage page, string language)
    {
        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

        // a Choices.js select, only the selected option is in the form
        await page.Locator("#Language").EvaluateAsync(
            """
            (select, value) => {
                select.add(new Option(value, value, true, true));
                select.value = value;
            }
            """,
            language);

        await page.SubmitAndWaitAsync(page.Locator(".profile-edit-actions button[type='submit']"));
    }
}
