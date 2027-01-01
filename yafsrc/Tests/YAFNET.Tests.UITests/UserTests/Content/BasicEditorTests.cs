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

using System.Text.RegularExpressions;

using YAF.Tests.UITests.Infrastructure;

namespace YAF.Tests.UITests.UserTests.Content;

/// <summary>
/// The BB code editor of the post pages, it is used when the WYSIWYG editor is turned off in the host settings
/// (the quick reply always uses it).
/// </summary>
public class BasicEditorTests(ComposeScenario scenario) : DatabaseTestBase(scenario)
{
    /// <summary>
    /// The toolbar buttons and menus and the keys format the selected text, Ctrl+Enter posts the topic and the
    /// post shows the formatted text.
    /// </summary>
    [Test]
    [Description("The toolbar and the keys format the text, Ctrl+Enter posts the topic")]
    public Task ToolbarFormatsAndCtrlEnterPostsTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                (string Command, string Expected)[] buttons =
                [
                    ("bold", "[b]text[/b]"),
                    ("italic", "[i]text[/i]"),
                    ("underline", "[u]text[/u]"),
                    ("strikethrough", "[s]text[/s]"),
                    ("highlight", "[h]text[/h]"),
                    ("quote", "[quote]text[/quote]"),
                    ("justifycenter", "[center]text[/center]"),
                    ("indent", "[indent]text[/indent]")
                ];

                foreach (var (command, expected) in buttons)
                {
                    await editor.FillAsync("text");
                    await SelectAsync(editor, 0, 4);

                    await ToolbarButton(page, command).ClickAsync();

                    Assert.That(await editor.InputValueAsync(), Is.EqualTo(expected), command);
                }

                // the formatted text is selected: outdent and remove format
                await editor.FillAsync("[indent][b]text[/b][/indent]");
                await SelectAsync(editor, 0, 28);

                await ToolbarButton(page, "outdent").ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[b]text[/b]"), "outdent");

                await ToolbarButton(page, "removeFormat").ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("text"), "removeFormat");

                // the menus
                (string Menu, string Item, string Expected)[] menus =
                [
                    ("Font Color", "Dark Blue", "[color=darkblue]text[/color]"),
                    ("Font Size", "7", "[size=7]text[/size]"),
                    ("Code", "C#", "[code=csharp]text[/code]")
                ];

                foreach (var (menu, item, expected) in menus)
                {
                    await editor.FillAsync("text");
                    await SelectAsync(editor, 0, 4);

                    await page.Locator($".card-header button[title='{menu}']").ClickAsync();
                    await page.Locator(".dropdown-menu.show a", new PageLocatorOptions { HasTextRegex = new Regex($"^{Regex.Escape(item)}$") }).ClickAsync();

                    Assert.That(await editor.InputValueAsync(), Is.EqualTo(expected), menu);
                }

                // the keys
                (string Key, string Expected)[] keys =
                [
                    ("Control+b", "[b]text[/b]"),
                    ("Control+i", "[i]text[/i]"),
                    ("Control+u", "[u]text[/u]"),
                    ("Control+q", "[quote]text[/quote]")
                ];

                foreach (var (key, expected) in keys)
                {
                    await editor.FillAsync("text");
                    await SelectAsync(editor, 0, 4);

                    await editor.PressAsync(key);

                    Assert.That(await editor.InputValueAsync(), Is.EqualTo(expected), key);
                }

                // Ctrl+Enter posts the topic
                var subject = $"Basic editor {Guid.NewGuid():N}"[..24];

                await page.Locator("input[id$='TopicSubject']").FillAsync(subject);

                await editor.FillAsync("posted with the ");
                await editor.PressAsync("End");
                await editor.PressAsync("Control+b");
                await editor.PressSequentiallyAsync("basic editor");

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("posted with the [b]basic editor[/b]"), "Not bold");

                await page.RunAndWaitForNextPageAsync(() => editor.PressAsync("Control+Enter"));

                await Assertions.Expect(page.Locator("strong", new PageLocatorOptions { HasTextString = "basic editor" }).First).ToBeVisibleAsync();
            });
    }

    /// <summary>
    /// Ctrl+Enter in the editor of the own signature saves it.
    /// </summary>
    [Test]
    [Description("Ctrl+Enter saves the own signature")]
    public Task CtrlEnterSavesTheSignatureTest()
    {
        return this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                var url = $"{this.TestSettings.TestForumUrl}Profile/EditSignature";

                await page.GotoAsync(url);

                var editor = page.Locator("textarea.BBCodeEditor");
                var oldSignature = await editor.InputValueAsync();
                var signature = $"Signature {Random.Shared.Next()}";

                try
                {
                    await editor.FillAsync(signature);

                    await page.RunAndWaitForNextPageAsync(() => editor.PressAsync("Control+Enter"));

                    await page.GotoAsync(url);

                    Assert.That(await page.Locator("textarea.BBCodeEditor").InputValueAsync(), Is.EqualTo(signature), "Not saved");
                }
                finally
                {
                    await page.GotoAsync(url);
                    await page.Locator("textarea.BBCodeEditor").FillAsync(oldSignature);
                    await page.RunAndWaitForNextPageAsync(() => page.Locator("button[formaction$='Save']:not(.visually-hidden)").ClickAsync());
                }
            });
    }

    /// <summary>
    /// The signature tab of the admin user editor: the toolbar formats the text (it showed an error, the editor
    /// script of the tab waited for the page load that was over), Ctrl+Enter saves the signature.
    /// </summary>
    [Test]
    [Description("The toolbar of the admin signature tab works, Ctrl+Enter saves")]
    public Task AdminSignatureTabTest()
    {
        return this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                var userName = await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                await this.LoginAdminAsync(page);

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/Users");
                await page.OpenUserFilterAsync();

                var searchNameInput = page.Locator("//input[contains(@id,'_Name')]");
                await searchNameInput.FillAsync(userName);
                await page.RunAndWaitForNextPageAsync(() => searchNameInput.PressAsync("Enter"));

                var editLink = await page.Locator("//a[contains(@href,'EditUser')]", new PageLocatorOptions { HasText = userName }).First
                                   .GetAttributeAsync("href");
                var userId = editLink![(editLink.LastIndexOf('/') + 1)..];

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/EditUser/{userId}");

                await page.Locator("[data-bs-target='#View5'], [href='#View5']").First.ClickAsync();

                var editor = page.Locator("#View5 textarea.BBCodeEditor");

                await Assertions.Expect(editor).ToBeVisibleAsync();

                var errors = new System.Collections.Generic.List<string>();
                page.PageError += (_, error) => errors.Add(error);

                await editor.FillAsync("text");
                await SelectAsync(editor, 0, 4);

                await page.Locator("#View5 .card-header button[aria-label='Bold'], #View5 .card-header button[title='Bold']").First.ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[b]text[/b]"), $"The toolbar does not work: {string.Join(", ", errors)}");

                var signature = $"Signature {Random.Shared.Next()}";

                await editor.FillAsync(signature);

                await page.RunAndWaitForNextPageAsync(() => editor.PressAsync("Control+Enter"));

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/EditUser/UsersSignature?userId={userId}");

                Assert.That(await page.Locator("#Signature").InputValueAsync(), Is.EqualTo(signature), "Not saved");
            });
    }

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
    /// A user of the mention list replaces the typed @name with the user link: the @ was kept before the link,
    /// the post showed it twice (the link shows the @ too).
    /// </summary>
    [Test]
    [Description("A mention replaces the typed @name, the preview shows the @ once")]
    public Task MentionReplacesTheTypedNameTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                var userName = this.TestSettings.AdminUserName;

                // the users are loaded after 3 letters
                await editor.PressSequentiallyAsync($"hi @{userName[..3]}", new LocatorPressSequentiallyOptions { Delay = 50 });

                await Assertions.Expect(page.Locator(".dropdown-mentions li").First).ToBeVisibleAsync();

                await editor.PressAsync("Enter");

                Assert.That(
                    await editor.InputValueAsync(),
                    Is.EqualTo($"hi [userlink]{userName}[/userlink]"),
                    "The typed name was not replaced by the user link");

                await page.Locator("input[id$='TopicSubject']").FillAsync("Mention test");

                await page.RunAndWaitForNextPageAsync(() => page.Locator("button[formaction$='Preview']").ClickAsync());

                var preview = page.Locator(".card:has(.fa-eye) .card-body");

                await Assertions.Expect(preview).ToContainTextAsync($"@{userName}");

                Assert.That(await preview.InnerTextAsync(), Does.Not.Contain("@@").And.Not.Contain("@ @"), "The @ is shown twice");
            });
    }

    /// <summary>
    /// The link, image and note dialogs: the selected text is the description of the link and the text of the note
    /// (it was replaced and lost), nothing is inserted without an address or a text (it inserted empty tags),
    /// Enter in a field inserts.
    /// </summary>
    [Test]
    [Description("The dialogs keep the selected text and insert nothing when empty")]
    public Task DialogsTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                // empty: nothing is inserted
                foreach (var command in new[] { "createlink", "img", "createNote" })
                {
                    await editor.FillAsync("x");
                    await SelectAsync(editor, 1, 1);

                    await ToolbarButton(page, command).ClickAsync();
                    var emptyDialog = await OpenedDialogAsync(page);
                    await emptyDialog.Locator(".bootbox-accept").ClickAsync();
                    await Assertions.Expect(emptyDialog).ToBeHiddenAsync();

                    Assert.That(await editor.InputValueAsync(), Is.EqualTo("x"), $"{command} inserted empty tags");
                }

                // the selected text is the description, Enter inserts
                await editor.FillAsync("see here please");
                await SelectAsync(editor, 4, 8);

                await ToolbarButton(page, "createlink").ClickAsync();
                var dialog = await OpenedDialogAsync(page);

                Assert.That(await dialog.Locator("#editorDescription").InputValueAsync(), Is.EqualTo("here"), "The selected text is not the description");

                await dialog.Locator("#editorUrl").FillAsync("https://example.com");
                await dialog.Locator("#editorUrl").PressAsync("Enter");

                await Assertions.Expect(editor).ToHaveValueAsync("see [url=https://example.com]here[/url] please");

                // a selected address is the address of the link
                await editor.FillAsync("go https://example.com now");
                await SelectAsync(editor, 3, 22);

                await ToolbarButton(page, "createlink").ClickAsync();
                dialog = await OpenedDialogAsync(page);

                Assert.That(await dialog.Locator("#editorUrl").InputValueAsync(), Is.EqualTo("https://example.com"), "The selected address is not the address");

                await dialog.Locator(".bootbox-accept").ClickAsync();

                await Assertions.Expect(editor).ToHaveValueAsync("go [url]https://example.com[/url] now");

                // the selected text is the text of the note
                await editor.FillAsync("important text");
                await SelectAsync(editor, 0, 9);

                await ToolbarButton(page, "createNote").ClickAsync();
                dialog = await OpenedDialogAsync(page);

                await dialog.Locator("#editorNoteType").SelectOptionAsync("info");
                await dialog.Locator(".bootbox-accept").ClickAsync();

                await Assertions.Expect(editor).ToHaveValueAsync("[note=info]important[/note] text");

                // an image with a description
                await editor.FillAsync(string.Empty);

                await ToolbarButton(page, "img").ClickAsync();
                dialog = await OpenedDialogAsync(page);

                await dialog.Locator("#editorUrl").FillAsync("https://example.com/a.png");
                await dialog.Locator("#editorDescription").FillAsync("picture");
                await dialog.Locator("#editorDescription").PressAsync("Enter");

                await Assertions.Expect(editor).ToHaveValueAsync("[img=https://example.com/a.png]picture[/img]");
            });
    }

    /// <summary>
    /// The list buttons make an item of each selected line and the post shows the list: the last item was shown
    /// as text ("[*]one") and the other lines were not in the list.
    /// </summary>
    [Test]
    [Description("The list buttons make an item of each selected line")]
    public Task ListButtonsTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                await editor.FillAsync("one\ntwo\nthree");
                await SelectAsync(editor, 0, 13);

                await ToolbarButton(page, "unorderedlist").ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[list]\n[*]one\n[*]two\n[*]three\n[/list]"), "Not one item for each line");

                // without a selection the cursor is in the empty item
                await editor.FillAsync(string.Empty);

                await ToolbarButton(page, "orderedlist").ClickAsync();
                await editor.PressSequentiallyAsync("typed");

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[list=1]\n[*]typed\n[/list]"), "The typed text is not in the item");

                await editor.FillAsync("[list]\n[*]one\n[*]two\n[/list]");

                await page.Locator("input[id$='TopicSubject']").FillAsync("List test");

                await page.RunAndWaitForNextPageAsync(() => page.Locator("button[formaction$='Preview']").ClickAsync());

                var items = page.Locator(".card:has(.fa-eye) .card-body li");

                await Assertions.Expect(items).ToHaveTextAsync(["one", "two"]);
            });
    }

    /// <summary>
    /// The preview of a new topic saves the draft, also right after the last change (it was not saved then, the text was lost
    /// when the page was closed).
    /// </summary>
    [Test]
    [Description("The preview of a new topic saves the draft")]
    public Task PreviewSavesDraftTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);
                var text = $"Draft {Random.Shared.Next()}";

                // in one step: the draft is saved a moment after the last change
                await editor.EvaluateAsync(
                    "(t, text) => { t.value = text; document.querySelector('button[formaction*=\"Preview\"]').click(); }",
                    text);

                await Assertions.Expect(page.Locator(".post-editor-preview")).ToContainTextAsync(text);

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}PostTopic/{this.TestSettings.TestForumId}");

                await Assertions.Expect(editor).ToHaveValueAsync(text);

                await page.Locator("[data-draft-discard]").ClickAsync();
                await Assertions.Expect(editor).ToHaveValueAsync(string.Empty);
            });
    }

    /// <summary>
    /// The font menu has one item for each font (two items were "Georgia,Impact" and
    /// "Times New Roman,Trebuchet MS").
    /// </summary>
    [Test]
    [Description("One item for each font in the font menu")]
    public Task FontMenuTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                var fonts = await page.Locator(".card-header .dropdown-menu a[onclick^=\"setStyle('font'\"]").AllTextContentsAsync();

                Assert.That(fonts, Does.Contain("Georgia").And.Contain("Impact").And.Contain("Trebuchet MS"), "A font is missing");
                Assert.That(fonts, Has.None.Contains(","), "Two fonts in one item");

                await editor.FillAsync("abc");
                await SelectAsync(editor, 0, 3);

                await page.Locator(".card-header button[title='Font Name']").ClickAsync();
                await page.Locator(".dropdown-menu.show a", new PageLocatorOptions { HasTextString = "Impact" }).ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[font=Impact]abc[/font]"), "Not the font of the item");

                // the items are links to "#", the address got the "#"
                Assert.That(page.Url, Does.Not.EndWith("#"), "The menu item changed the address");
            });
    }

    /// <summary>
    /// Files dropped into the editor are uploaded and inserted as attachments (the upload got no file and showed
    /// "No File"), a dragged text can be dropped into the editor and the other fields of the page (it was blocked).
    /// </summary>
    [Test]
    [Description("Dropped files are inserted as attachments, a dropped text is not blocked")]
    public Task DropFilesAndTextTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                await editor.FillAsync("start ");
                await SelectAsync(editor, 6, 6);

                // two images of 1x1 pixel
                await editor.EvaluateAsync(
                    """
                    t => {
                        const png = atob('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==');
                        const bytes = Uint8Array.from(png, c => c.charCodeAt(0));
                        const data = new DataTransfer();
                        data.items.add(new File([bytes], 'drop1.png', { type: 'image/png' }));
                        data.items.add(new File([bytes], 'drop2.png', { type: 'image/png' }));
                        t.dispatchEvent(new DragEvent('drop', { dataTransfer: data, bubbles: true, cancelable: true }));
                    }
                    """);

                await Assertions.Expect(editor).ToHaveValueAsync(
                    new Regex(@"^start \[attach\]\d+\[/attach\]\[attach\]\d+\[/attach\]$"));

                // a dropped text is not blocked (the browser inserts it)
                const string dropText =
                    """
                    e => {
                        const data = new DataTransfer();
                        data.setData('text/plain', 'dropped');
                        const drop = new DragEvent('drop', { dataTransfer: data, bubbles: true, cancelable: true });
                        e.dispatchEvent(drop);
                        return drop.defaultPrevented;
                    }
                    """;

                Assert.That(await editor.EvaluateAsync<bool>(dropText), Is.False, "The text drop into the editor was blocked");
                Assert.That(
                    await page.Locator("input[id$='TopicSubject']").EvaluateAsync<bool>(dropText),
                    Is.False,
                    "The text drop into the subject was blocked");
            });
    }

    /// <summary>
    /// A typed tag is closed, also [s], [url], [note], [font] and a tag in capitals (they were not closed),
    /// list items and closing tags get no closing tag.
    /// </summary>
    [Test]
    [Description("Typed tags are closed")]
    public Task TypedTagsAreClosedTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                (string Typed, string Expected)[] cases =
                [
                    ("[s]x", "[s]x[/s]"),
                    ("[url=https://example.com]x", "[url=https://example.com]x[/url]"),
                    ("[note=info]x", "[note=info]x[/note]"),
                    ("[font=Times New Roman]x", "[font=Times New Roman]x[/font]"),
                    ("[B]x", "[B]x[/B]"),
                    ("[*]x", "[*]x"),
                    ("[/b]x", "[/b]x")
                ];

                foreach (var (typed, expected) in cases)
                {
                    await editor.FillAsync(string.Empty);
                    await editor.PressSequentiallyAsync(typed);

                    Assert.That(await editor.InputValueAsync(), Is.EqualTo(expected), typed);
                }
            });
    }

    /// <summary>
    /// A mention right after a tag shows the users (the tag was taken as part of the name, e.g. in bold text).
    /// </summary>
    [Test]
    [Description("A mention right after a tag shows the users")]
    public Task MentionAfterTagTest()
    {
        return this.WithBasicEditorAsync(
            async page =>
            {
                var editor = await this.OpenPostTopicAsync(page);

                var userName = this.TestSettings.AdminUserName;

                // the closing tag is added after the cursor
                await editor.PressSequentiallyAsync($"[b]@{userName[..3]}", new LocatorPressSequentiallyOptions { Delay = 50 });

                await Assertions.Expect(page.Locator(".dropdown-mentions li").First).ToBeVisibleAsync();

                await editor.PressAsync("Enter");

                Assert.That(
                    await editor.InputValueAsync(),
                    Is.EqualTo($"[b][userlink]{userName}[/userlink][/b]"),
                    "The user link is not in the bold text");
            });
    }

    /// <summary>
    /// The editor of the quick reply dialog closes typed tags and shows the mention list (only the editors of the
    /// page had them, the dialog is loaded later).
    /// </summary>
    [Test]
    [Description("Closed tags and mentions in the quick reply dialog")]
    public Task QuickReplyDialogClosesTagsAndMentionsTest()
    {
        return this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}topic/{this.TestSettings.TestTopicId}/topic");

                await page.Locator("a[data-bs-toggle='ajax-modal'][data-url*='QuickReply']:visible").First.ClickAsync();

                var dialog = page.Locator("#QuickReplyDialog");

                await Assertions.Expect(dialog).ToBeVisibleAsync();

                var editor = dialog.Locator("textarea[name='QuickReplyEditor']");

                await editor.FillAsync(string.Empty);
                await editor.PressSequentiallyAsync("[i]x");

                Assert.That(await editor.InputValueAsync(), Is.EqualTo("[i]x[/i]"), "The tag was not closed");

                await editor.FillAsync(string.Empty);

                var userName = this.TestSettings.AdminUserName;

                await editor.PressSequentiallyAsync($"hi @{userName[..3]}", new LocatorPressSequentiallyOptions { Delay = 50 });

                var user = dialog.Locator(".dropdown-mentions li").First;

                await Assertions.Expect(user).ToBeVisibleAsync();

                await user.ClickAsync();

                Assert.That(await editor.InputValueAsync(), Is.EqualTo($"hi [userlink]{userName}[/userlink]"), "No user link");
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
        // discards the draft a test before left
        await page.GotoPostPageAsync($"{this.TestSettings.TestForumUrl}PostTopic/{this.TestSettings.TestForumId}");

        var editor = page.Locator("textarea.BBCodeEditor");

        await Assertions.Expect(editor).ToBeVisibleAsync();
        await Assertions.Expect(editor).ToHaveValueAsync(string.Empty);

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
