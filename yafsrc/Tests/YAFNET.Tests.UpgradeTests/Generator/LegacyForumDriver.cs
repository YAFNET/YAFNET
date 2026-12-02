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

namespace YAF.Tests.UpgradeTests.Generator;

using Microsoft.Playwright;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// Drives the pages of an old release (Web Forms) in a browser: the install wizard and the pages that create
/// the seed data. The pages differ between 2.x and 3.x (page names, controls), the control ids mostly not.
/// </summary>
public sealed class LegacyForumDriver(IPage page, LegacySite site, ForumRelease release)
{
    /// <summary>
    /// The buttons of the install wizard to the next step.
    /// </summary>
    private const string NavigationButtons =
        "[id$='FinishButton']:visible, [id$='StartNextButton']:visible, [id$='StepNextButton']:visible, "
        + "#next:enabled, #finish:enabled";

    // (1.x: ForumLogin)
    private const string LoginButtons = "[id$='LoginButton'], [id$='ForumLogin']";

    /// <summary>
    /// Runs the install wizard: fills the visible fields and clicks "Next" until the wizard is finished.
    /// </summary>
    public async Task InstallAsync()
    {
        await page.GotoAsync(site.BaseUrl + "install/default.aspx");

        for (var step = 0; step < 30; step++)
        {
            if (!page.Url.Contains("/install/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // 3.x: the wizard is a dialog, shown by a script after the page is loaded
            await page.Locator(NavigationButtons).First.WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 60_000 });

            await this.ThrowOnErrorAsync();

            var title = await this.TextAsync(".modal-body h4, .modal-body h3, h4, h3, h2");

            TestContext.Progress.WriteLine($"[wizard] {title}");

            await this.FillIfVisibleAsync("txtEnteredPassword", LegacySite.ConfigPassword);
            await this.FillIfVisibleAsync("txtCreatePassword1", LegacySite.ConfigPassword);
            await this.FillIfVisibleAsync("txtCreatePassword2", LegacySite.ConfigPassword);
            await this.FillIfVisibleAsync("TheForumName", SeedData.ForumName);
            await this.FillIfVisibleAsync("ForumEmailAddress", "forum@example.com");
            await this.FillIfVisibleAsync("SmptServerAddress", "localhost");
            await this.FillIfVisibleAsync("ForumBaseUrlMask", site.BaseUrl.TrimEnd('/'));
            await this.FillIfVisibleAsync("UserName", SeedData.AdminName);
            await this.FillIfVisibleAsync("AdminEmail", SeedData.AdminEmail);
            await this.FillIfVisibleAsync("Password1", SeedData.Password);
            await this.FillIfVisibleAsync("Password2", SeedData.Password);
            await this.FillIfVisibleAsync("SecurityQuestion", "Upgrade question");
            await this.FillIfVisibleAsync("SecurityAnswer", "Upgrade answer");

            // (1.x: the buttons of all steps are shown, the ones that can not be used are disabled)
            var next = await this.FirstVisibleAsync(
                "[id$='FinishButton']",
                "[id$='StartNextButton']",
                "[id$='StepNextButton']",
                "#finish:enabled",
                "#next:enabled");

            if (next == null)
            {
                throw new InvalidOperationException($"The install wizard has no button on the step '{title}'.");
            }

            // a post back of the page, the step that creates the database takes a while
            await this.RunAndWaitForPostBackAsync(() => next.ClickAsync(), 600_000);
        }

        throw new InvalidOperationException("The install wizard did not finish.");
    }

    /// <summary>
    /// Signs in with the login page of the old forum.
    /// </summary>
    public async Task SignInAsync(string name, string password)
    {
        if (!await this.TryOpenAsync(LoginButtons, "g=Account_Login", "g=login"))
        {
            // 2.3: the login form is a dialog of the board page, opened by the link in the menu
            await this.OpenAsync("a:text-is('Login')", "g=forum");
            await (await this.FirstVisibleAsync("a:text-is('Login')")).ClickAsync();
            await page.Locator("[id$='LoginButton']").First.WaitForAsync();
        }

        await (await this.FirstVisibleAsync("input[id$='UserName']")).FillAsync(name);
        await (await this.FirstVisibleAsync("input[id$='Password']")).FillAsync(password);

        await this.ClickAndWaitAsync(LoginButtons);

        try
        {
            // (2.3: the dialog posts back in the background, then the page is loaded again)
            await page.Locator("[id$='LoginButton']:visible, [id$='ForumLogin']:visible").WaitForAsync(
                new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = 30_000 });
        }
        catch (TimeoutException)
        {
            // the login failed, the form is still shown
        }

        await this.ThrowOnErrorAsync();

        // the login page is shown again when the login failed
        (await this.FirstVisibleAsync(LoginButtons))
            .Should().BeNull($"{name} signs in to the old forum: {await page.InnerTextAsync("body")}");
    }

    /// <summary>
    /// The admin registers a user (Admin > Register user: an approved user without the e-mail verification).
    /// </summary>
    public async Task RegisterUserAsync(string name, string email, string password)
    {
        await this.OpenAsync("[id$='ForumRegister']", "g=Admin_RegisterUser", "g=admin_reguser");

        await page.Locator("input[id$='UserName']").First.FillAsync(name);
        await page.Locator("input[id$='Email']").First.FillAsync(email);
        await page.Locator("input[id$='Password']").First.FillAsync(password);
        await page.Locator("input[id$='Password2']").First.FillAsync(password);
        await this.FillIfVisibleAsync("Question", "Upgrade question");
        await this.FillIfVisibleAsync("Answer", "Upgrade answer");

        await this.ClickAndWaitAsync("[id$='ForumRegister']");

        await this.ThrowOnErrorAsync();
    }

    /// <summary>
    /// Posts a new topic into a forum.
    /// </summary>
    public async Task PostTopicAsync(int forumId, string subject, string message)
    {
        await this.OpenAsync("[id$='PostReply']", $"g=PostTopic&f={forumId}", $"g=postmessage&f={forumId}");

        // (1.x: Subject)
        await page.Locator("input[id$='TopicSubjectTextBox'], input[id$='Subject']").First.FillAsync(subject);
        await this.SetEditorAsync(message);

        await this.ClickAndWaitAsync("[id$='PostReply']");

        await this.ThrowOnErrorAsync();
    }

    /// <summary>
    /// Posts a reply into a topic.
    /// </summary>
    public async Task PostReplyAsync(int forumId, int topicId, string message)
    {
        await this.OpenAsync(
            "[id$='PostReply']",
            $"g=PostMessage&t={topicId}&f={forumId}",
            $"g=postmessage&t={topicId}&f={forumId}");

        await this.SetEditorAsync(message);

        await this.ClickAndWaitAsync("[id$='PostReply']");

        await this.ThrowOnErrorAsync();
    }

    /// <summary>
    /// Opens the first page (the page names differ between the versions) that has the element.
    /// </summary>
    private async Task OpenAsync(string selector, params string[] queries)
    {
        if (!await this.TryOpenAsync(selector, queries))
        {
            throw new InvalidOperationException(
                $"No page of {string.Join(", ", queries)} has {selector} (release {release.Version}): {await page.InnerTextAsync("body")}");
        }
    }

    /// <summary>
    /// Opens the first page that has the element, false if no page has it.
    /// </summary>
    private async Task<bool> TryOpenAsync(string selector, params string[] queries)
    {
        foreach (var query in queries)
        {
            await page.GotoAsync($"{site.BaseUrl}default.aspx?{query}");

            // the cookie banner at the bottom of the page would cover the buttons
            await page.EvaluateAsync(
                """
                () => [...document.querySelectorAll('body *')]
                    .filter(e => getComputedStyle(e).position === 'fixed' && /cookies/i.test(e.innerText))
                    .forEach(e => e.remove())
                """);

            // (2.3 has the login form on every page, in a dialog)
            if (await this.FirstVisibleAsync(selector) != null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Writes the message into the editor (the text area, and the editor script if there is one).
    /// </summary>
    private async Task SetEditorAsync(string message)
    {
        var editors = await page.EvaluateAsync<int>(
            """
            text => {
                const areas = [...document.querySelectorAll('textarea')]
                    .filter(a => !/Reason|Description|captcha/i.test(a.id + a.name));
                areas.forEach(a => {
                    a.value = text;
                    if (window.sceditor && window.sceditor.instance(a)) {
                        window.sceditor.instance(a).val(text);
                    }
                });
                if (window.CKEDITOR) {
                    Object.values(window.CKEDITOR.instances).forEach(i => i.setData(text));
                }
                return areas.length;
            }
            """,
            message);

        editors.Should().BeGreaterThan(0, "the page has an editor");
    }

    private async Task ClickAndWaitAsync(string selector)
    {
        var button = await this.FirstVisibleAsync(selector);

        // a post back of the page (2.3: the login dialog posts back in the background first)
        await this.RunAndWaitForPostBackAsync(() => button.ClickAsync(), 30_000);
    }

    /// <summary>
    /// Runs the action and waits until the main frame has navigated to the next document (a post back keeps
    /// the URL, so WaitForURLAsync can not be used) and that document is loaded.
    /// </summary>
    private async Task RunAndWaitForPostBackAsync(Func<Task> action, float timeout)
    {
        var navigated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnFrameNavigated(object sender, IFrame frame)
        {
            if (frame == page.MainFrame)
            {
                navigated.TrySetResult();
            }
        }

        page.FrameNavigated += OnFrameNavigated;

        try
        {
            await action();
            await navigated.Task.WaitAsync(TimeSpan.FromMilliseconds(timeout));
        }
        finally
        {
            page.FrameNavigated -= OnFrameNavigated;
        }

        await page.WaitForLoadStateAsync(LoadState.Load, new PageWaitForLoadStateOptions { Timeout = timeout });
    }

    private async Task ThrowOnErrorAsync()
    {
        foreach (var selector in new[] { "[id$='ErrorMessageContent']", "[id$='errorMessageContent']", ".alert-danger" })
        {
            var error = page.Locator(selector).First;

            if (await error.CountAsync() > 0 && await error.IsVisibleAsync())
            {
                var text = (await error.InnerTextAsync()).Trim();

                if (text.Length > 0)
                {
                    throw new InvalidOperationException($"The old forum shows an error: {text}");
                }
            }
        }
    }

    private async Task FillIfVisibleAsync(string id, string value)
    {
        var input = page.Locator($"input[id$='{id}']").First;

        if (await input.CountAsync() > 0 && await input.IsVisibleAsync() && await input.IsEditableAsync())
        {
            await input.FillAsync(value);
        }
    }

    private async Task<ILocator> FirstVisibleAsync(params string[] selectors)
    {
        foreach (var selector in selectors)
        {
            var all = page.Locator(selector);

            for (var i = 0; i < await all.CountAsync(); i++)
            {
                if (await all.Nth(i).IsVisibleAsync())
                {
                    return all.Nth(i);
                }
            }
        }

        return null;
    }

    private async Task<string> TextAsync(string selector)
    {
        var element = page.Locator(selector).First;

        return await element.CountAsync() > 0 ? (await element.InnerTextAsync()).Trim() : string.Empty;
    }
}
