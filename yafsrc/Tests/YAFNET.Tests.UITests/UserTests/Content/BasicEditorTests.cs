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

using YAF.Tests.UITests.Infrastructure;

namespace YAF.Tests.UITests.UserTests.Content;

/// <summary>
/// The BB code editor of the post pages, it is used when the WYSIWYG editor is turned off in the host settings
/// (the quick reply always uses it).
/// </summary>
public class BasicEditorTests(ComposeScenario scenario) : DatabaseTestBase(scenario)
{
    /// <summary>
    /// The toolbar changes are in the undo history of the browser: Undo, Redo and Ctrl+Z restore the text
    /// (a new value of the text field mixed up the text), the counter shows the characters left after a dialog.
    /// </summary>
    [Test]
    [Description("Undo, Redo and Ctrl+Z after a toolbar button, the counter after a dialog")]
    public Task UndoAndCounterTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                await editor.PressSequentiallyAsync("undo test");
                await SelectAsync(editor, 0, 4);

                await ToolbarButton(page, "bold").ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[b]undo[/b] test"), "Not bold");

                await ToolbarButton(page, "undo").ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("undo test"), "Undo did not restore the text");

                await ToolbarButton(page, "redo").ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[b]undo[/b] test"), "Redo did not restore the bold text");

                await editor.PressAsync("Control+z");

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("undo test"), "Ctrl+Z did not restore the text");

                // a typed tag is closed, Ctrl+Z removes the typed text and keeps the tags
                await editor.FillAsync(string.Empty);
                await editor.PressSequentiallyAsync("[b]x");

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[b]x[/b]"), "The tag was not closed");

                await editor.PressAsync("Control+z");

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[b][/b]"), "Ctrl+Z after the closed tag");

                // the counter after a link of the dialog
                await editor.FillAsync("abc");
                await SelectAsync(editor, 3, 3);

                await ToolbarButton(page, "createlink").ClickAsync();
                var dialog = await OpenedDialogAsync(page);

                await dialog.Locator("input").First.FillAsync("https://example.com");
                await dialog.Locator(".bootbox-accept").ClickAsync();

                var text = "abc[url]https://example.com[/url]";

                await Assertions.Expect(editor).ToHaveValueAsync(text);

                var maxLength = int.Parse(await editor.GetAttributeAsync("maxlength") ?? "0");

                Assert.That(
                    await page.Locator("#editor-Counter").TextContentAsync(),
                    Is.EqualTo((maxLength - text.Length).ToString()),
                    "The counter was not updated");
            });
    }

    /// <summary>
    /// Runs the test as the admin with the WYSIWYG editor turned off, turns it on again after the test.
    /// </summary>
    private Task WithBasicEditorAsync(Func<IPage, Task> test)
    {
        return this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                await this.SetWysiwygEditorAsync(page, false);

                try
                {
                    await test(page);
                }
                finally
                {
                    // the test can have logged in another user
                    await this.LoginAdminAsync(page);

                    await this.SetWysiwygEditorAsync(page, true);
                }
            });
    }

    /// <summary>
    /// Logs in the admin (logs out the user who is logged in first).
    /// </summary>
    private async Task LoginAdminAsync(IPage page)
    {
        await page.GotoAsync(this.TestSettings.TestForumUrl);

        // the dialog of the user who is logged in would cover the logout
        await page.DismissAchievementsAsync(this.TestSettings);

        if (await page.Locator("li.dropdown-notify").IsVisibleAsync())
        {
            await page.LogOutUserAsync();
        }

        Assert.That(
            await page.LoginUserAsync(this.TestSettings, this.TestSettings.AdminUserName, this.TestSettings.AdminPassword),
            Is.True,
            "Login failed");
    }

    /// <summary>
    /// Turns the WYSIWYG editor on or off in the host settings.
    /// </summary>
    private async Task SetWysiwygEditorAsync(IPage page, bool enabled)
    {
        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/HostSettings");

        // the check box and the save button are on a hidden tab
        await page.RunAndWaitForNextPageAsync(
            () => page.EvaluateAsync(
                """
                enabled => {
                    document.querySelector('#Input_EnableWysiwygEditor').checked = enabled;
                    document.querySelector("button[formaction*='Save']").click();
                }
                """,
                enabled));
    }

    /// <summary>
    /// Opens the page of a new topic in the test forum and returns the editor.
    /// </summary>
    private async Task<ILocator> OpenPostTopicAsync(IPage page)
    {
        await page.GotoAsync($"{this.TestSettings.TestForumUrl}PostTopic/{this.TestSettings.TestForumId}");

        var editor = page.Locator("textarea.BBCodeEditor");

        await Assertions.Expect(editor).ToBeVisibleAsync();

        return editor;
    }

    /// <summary>
    /// The toolbar button of the command.
    /// </summary>
    private static ILocator ToolbarButton(IPage page, string command)
    {
        return page.Locator($".card-header button[onclick=\"setStyle('{command}','')\"]").First;
    }

    /// <summary>
    /// Selects a part of the text.
    /// </summary>
    private static Task SelectAsync(ILocator editor, int start, int end)
    {
        return editor.EvaluateAsync("(t, [s, e]) => t.setSelectionRange(s, e)", new[] { start, end });
    }

    /// <summary>
    /// The dialog of a toolbar button, after it is shown (a dialog that is still opening ignores the buttons).
    /// </summary>
    private static async Task<ILocator> OpenedDialogAsync(IPage page)
    {
        var dialog = page.Locator(".bootbox.show");

        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await page.WaitForFunctionAsync(
            "() => { const d = document.querySelector('.bootbox.show'); return d && !bootstrap.Modal.getInstance(d)?._isTransitioning; }");

        return dialog;
    }
}
