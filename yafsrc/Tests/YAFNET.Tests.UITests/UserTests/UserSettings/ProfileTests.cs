/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using YAF.Tests.UITests.Infrastructure;

namespace YAF.Tests.UITests.UserTests.UserSettings;

/// <summary>
/// The User Profile tests.
/// </summary>
public class ProfileTests(ComposeScenario scenario) : DatabaseTestBase(scenario)
{
    /// <summary>
    /// Changes the forum language test.
    /// </summary>
    [Test]
    public async Task ChangeForumLanguageTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    // Enable Allow User Change Language
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.AdminUserName,
                            this.TestSettings.AdminPassword), Is.True,
                        "Login failed");

                    // Enable avatar uploads in the Host Settings first.
                    await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Host" }).ClickAsync();
                    await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Host Settings" }).ClickAsync();
                    await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Permission" }).ClickAsync();

                    if (!await page.GetByRole(AriaRole.Checkbox,
                            new PageGetByRoleOptions { Name = "Allow User Change Language:" }).IsCheckedAsync())
                    {
                        await page.GetByRole(AriaRole.Checkbox, new PageGetByRoleOptions { Name = "Allow User Change Language:" }).CheckAsync();
                        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save Settings" }).ClickAsync();
                    }

                    // Log user in first!
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName,
                            this.TestSettings.TestUserPassword), Is.True,
                        "Login failed");

                    // Do actual test
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    var pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("Edit Settings"), "Edit Settings is not available for that User");

                    Assert.That(
                        pageSource, Does.Contain("What language do you want to use"),
                        "Changing the Language is disabled for Users");

                    // Switch Language to German
                    await page.Locator("//select[@id='Language']/following::div[1]").ClickAsync();
                    await page.Locator("//div[contains(@data-value,'de-DE')]").ClickAsync();

                    // Save the Changes
                    await page.Locator(".profile-edit-actions button[type='submit']").ClickAsync();

                    await page.ReloadAsync();

                    pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("Dein Konto"), "Changing Language failed");

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    // Switch Language Back to English
                    await page.Locator("//select[@id='Language']/following::div[1]").ClickAsync();
                    await page.Locator("//div[contains(@data-value,'en-US')]").First.ClickAsync();

                    // Save the Changes
                    await page.Locator(".profile-edit-actions button[type='submit']").ClickAsync();

                    await page.ReloadAsync();

                    pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("Your Account"), "Changing Language failed");
                });
    }

    /// <summary>
    /// Changes the forum theme test.
    /// </summary>
    [Test]
    public async Task ChangeForumThemeTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    // Enable Allow User Change Language
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.AdminUserName,
                            this.TestSettings.AdminPassword), Is.True,
                        "Login failed");

                    // Enable avatar uploads in the Host Settings first.
                    await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Host" }).ClickAsync();
                    await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Host Settings" }).ClickAsync();
                    await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Permission" }).ClickAsync();

                    if (!await page.GetByRole(AriaRole.Checkbox,
                            new PageGetByRoleOptions { Name = "Allow User Change Theme:" }).IsCheckedAsync())
                    {
                        await page.GetByRole(AriaRole.Checkbox,
                            new PageGetByRoleOptions { Name = "Allow User Change Theme:" }).CheckAsync();
                        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save Settings" })
                            .ClickAsync();
                    }

                    // Log user in first!
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName,
                            this.TestSettings.TestUserPassword), Is.True,
                        "Login failed");

                    // Do actual test
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    var pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("Edit Settings"), "Edit Settings is not available for that User");

                    Assert.That(
                        pageSource, Does.Contain("Select your preferred theme"),
                        "Changing the Theme is disabled for Users");

                    // Switch Theme to "flatly"
                    await page.Locator("//select[@id='Theme']/following::div[1]").ClickAsync();
                    await page.Locator("//div[contains(@data-value,'flatly')]").ClickAsync();

                    // Save the Changes
                    await page.Locator(".profile-edit-actions button[type='submit']").ClickAsync();

                    pageSource = await page.ContentAsync();

                    Assert.That(
                        pageSource.Contains("themes/flatly/bootstrap-forum"), Is.True,
                        "Changing Forum Theme failed");

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    // Switch Theme back to the yaf theme
                    await page.Locator("//select[@id='Theme']/following::div[1]").ClickAsync();
                    await page.Locator("//div[contains(@data-value,'yaf')]").ClickAsync();

                    // Save the Changes
                    await page.Locator(".profile-edit-actions button[type='submit']").ClickAsync();

                    pageSource = await page.ContentAsync();

                    Assert.That(
                        pageSource.Contains("themes/yaf/bootstrap-forum"), Is.True,
                        "Changing Forum Theme failed");
                });
    }

    /// <summary>
    /// Change the user email address test. The new address needs the current password,
    /// and is only used after the confirmation link sent to it was opened.
    /// </summary>
    [Test]
    public async Task ChangeUserEmailAddressTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    // Log user in first!
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName,
                            this.TestSettings.TestUserPassword), Is.True,
                        "Login failed");

                    // Do actual test
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    var pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("Edit Settings"), "Edit Settings is not available for that User");

                    Assert.That(
                        pageSource, Does.Contain("Change Email Address"),
                        "Changing the Email Address is disabled for Users");

                    var oldEmailAddress = await page.Locator("#Email").GetAttributeAsync("value");
                    const string newEmailAddress = "testmail123@localhost.com";

                    Assert.That(oldEmailAddress, Is.Not.Null);

                    // A wrong password changes nothing
                    pageSource = await this.SubmitEmailChangeAsync(page, newEmailAddress, "WrongPassword123!");

                    Assert.That(
                        pageSource, Does.Contain("The password you entered is not correct."),
                        "Wrong password was not refused");

                    Assert.That(
                        await this.GetCurrentEmailAsync(page), Is.EqualTo(oldEmailAddress),
                        "Email Address changed with a wrong password");

                    // Change the address, and confirm it
                    await this.ChangeAndConfirmEmailAsync(page, oldEmailAddress, newEmailAddress);

                    // Switch Email Address back
                    await this.ChangeAndConfirmEmailAsync(page, newEmailAddress, oldEmailAddress);
                });
    }

    /// <summary>
    /// Requests the email change with the right password, checks that the address only
    /// changes after the confirmation link is opened.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="currentEmail">The current email address.</param>
    /// <param name="newEmail">The new email address.</param>
    private async Task ChangeAndConfirmEmailAsync(IPage page, string currentEmail, string newEmail)
    {
        this.Fixture.SmtpServer.ClearReceivedEmail();

        var pageSource = await this.SubmitEmailChangeAsync(page, newEmail, this.TestSettings.TestUserPassword);

        Assert.That(
            pageSource, Does.Contain($"A confirmation link was sent to {newEmail}"),
            "Confirmation link was not sent");

        Assert.That(
            await this.GetCurrentEmailAsync(page), Is.EqualTo(currentEmail),
            "Email Address changed before it was confirmed");

        var confirmLink = await this.Fixture.SmtpServer.WaitForEmailLinkAsync(newEmail);

        Assert.That(confirmLink, Is.Not.Null, $"No confirmation mail was sent to {newEmail}");

        await page.GotoAsync(confirmLink);

        pageSource = await page.ContentAsync();

        Assert.That(
            pageSource, Does.Contain("Your new email address has been confirmed."),
            "Confirming the new Email Address failed");

        Assert.That(
            await this.GetCurrentEmailAsync(page), Is.EqualTo(newEmail),
            $"Email Address should match {newEmail}");
    }

    /// <summary>
    /// Enters the new email address and the password on the settings page and saves.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="newEmail">The new email address.</param>
    /// <param name="password">The current password.</param>
    /// <returns>The page source after saving.</returns>
    private async Task<string> SubmitEmailChangeAsync(IPage page, string newEmail, string password)
    {
        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

        await page.Locator("#Email").FillAsync(newEmail);
        await page.Locator("#CurrentPassword").FillAsync(password);

        // Save the Settings
        await page.SubmitAndWaitAsync(page.Locator("form:has(#Email) button[type=submit]"));

        return await page.ContentAsync();
    }

    /// <summary>
    /// Gets the email address shown on the settings page.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <returns>The email address.</returns>
    private async Task<string> GetCurrentEmailAsync(IPage page)
    {
        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

        return await page.Locator("#Email").GetAttributeAsync("value");
    }

    /// <summary>
    /// Set the user country and region test.
    /// </summary>
    [Test]
    public async Task SetUserCountryAndRegionTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    // Log user in first!
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName,
                            this.TestSettings.TestUserPassword), Is.True,
                        "Login failed");

                    // Do actual test
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                    var pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("Edit Profile"), "Edit Profile is not available for that User");

                    Assert.That(pageSource, Does.Contain("Country"), "Changing the Country is disabled for Users");

                    // Switch Country to "Germany"
                    await page.Locator("//select[@id='Input_Country']/following::div[1]").ClickAsync();
                    await page.Locator("//div[contains(@data-value,'DE')]").Last.ClickAsync();

                    // Switch Region to "Berlin"
                    await page.Locator("//select[@id='Input_Region']/following::div[1]").ClickAsync();
                    await page.Locator("//div[contains(@data-value,'BER')]").Last.ClickAsync();

                    // Save the Profile Changes
                    await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                    // the button of the page, the closed user menu has a link with the same text
                    await page.SubmitAndWaitAsync(page.Locator(".profile-page").GetByText("View Profile"));

                    pageSource = await page.ContentAsync();

                    Assert.That(pageSource.Contains("Germany") && pageSource.Contains("Berlin"), Is.True);
                });
    }

    /// <summary>
    /// Profile texts with quotes are shown as entered (not html encoded twice, "O&#39;Brien").
    /// </summary>
    [Test]
    public async Task ProfileTextWithQuotesTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName,
                            this.TestSettings.TestUserPassword), Is.True,
                        "Login failed");

                    const string city = "Martha's Vineyard";
                    const string interests = "Rock 'n' Roll & \"Jazz\"";

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                    await page.Locator("#Input_City").FillAsync(city);
                    await page.Locator("#Input_Interests").FillAsync(interests);

                    await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                    Assert.That(await page.Locator("#Input_City").InputValueAsync(), Is.EqualTo(city), "The edit form shows the city encoded");

                    await page.SubmitAndWaitAsync(page.Locator(".profile-page").GetByText("View Profile"));

                    var shown = await page.Locator("body").InnerTextAsync();

                    Assert.That(shown, Does.Contain(city), "The profile shows the city encoded");
                    Assert.That(shown, Does.Contain(interests), "The profile shows the interests encoded");
                });
    }

    /// <summary>
    /// A display name has the same rules as at the registration (not the guest name),
    /// an empty display name is too short (and no error page).
    /// </summary>
    [Test]
    public async Task DisplayNameRulesTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    var userName = await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");

                    await page.SetDisplayNamesAsync(this.TestSettings, true);

                    try
                    {
                        Assert.That(
                            await page.LoginUserAsync(this.TestSettings, userName, this.TestSettings.TestUserPassword),
                            Is.True,
                            "Login failed");

                        // the guest name is not allowed
                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");
                        await page.Locator("#Input_DisplayName").FillAsync("Guest");
                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        Assert.That(
                            await page.ContentAsync(),
                            Does.Contain("Username cannot contain semi-colons"),
                            "The guest name was accepted");

                        // an empty name is too short
                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");
                        await page.Locator("#Input_DisplayName").FillAsync(string.Empty);
                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        Assert.That(
                            await page.ContentAsync(),
                            Does.Contain("must be more than"),
                            "The empty display name is not rejected as too short");

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        Assert.That(
                            await page.Locator("#Input_DisplayName").InputValueAsync(),
                            Is.EqualTo(userName),
                            "The display name was changed");

                        // a normal name is saved
                        var displayName = $"Temp Display {userName[8..]}";

                        await page.Locator("#Input_DisplayName").FillAsync(displayName);
                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        Assert.That(
                            await page.Locator("#Input_DisplayName").InputValueAsync(),
                            Is.EqualTo(displayName),
                            "The display name was not saved");

                        Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");
                    }
                    finally
                    {
                        // the other tests run without display names
                        await page.SetDisplayNamesAsync(this.TestSettings, false);
                    }
                });
    }

    /// <summary>
    /// The value of a custom number field must be a number (also when the form is manipulated),
    /// a field without a length limit can be filled.
    /// </summary>
    [Test]
    public async Task CustomNumberFieldTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    var fieldName = $"Shoe Size {Random.Shared.Next(1000, 9999)}";

                    await this.LoginAdminAsync(page);

                    // a number field without a length limit
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/ProfileDefinitions");

                    await page.Locator("#NewProfileDefinition").ClickAsync();

                    var dialog = page.Locator(".modal.show");

                    await dialog.Locator("#Name").FillAsync(fieldName);
                    await dialog.Locator("#DataType").SelectOptionAsync("Number");
                    await dialog.Locator("#Length").FillAsync("0");

                    Assert.That(
                        (await dialog.Locator("button[data-bs-save='editModal']").InnerTextAsync()).Trim(),
                        Is.EqualTo("Add New Definition"),
                        "The add button has the wrong text");

                    var response = await page.RunAndWaitForResponseAsync(
                                       () => dialog.Locator("button[data-bs-save='editModal']").ClickAsync(),
                                       r => r.Url.Contains("ProfileDefinition/Edit"));

                    Assert.That(response.Status, Is.EqualTo(200), "The definition was not saved");

                    await page.Locator(".profile-definition-name", new PageLocatorOptions { HasText = fieldName }).WaitForAsync();

                    try
                    {
                        Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");

                        Assert.That(
                            await page.LoginUserAsync(
                                this.TestSettings,
                                this.TestSettings.TestUserName,
                                this.TestSettings.TestUserPassword),
                            Is.True,
                            "Login failed");

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        var field = page.GetByLabel(fieldName);

                        Assert.That(await field.GetAttributeAsync("maxlength"), Is.Null, "The field has a length limit");

                        // the browser only allows numbers, a manipulated form sends text
                        await field.EvaluateAsync("input => input.type = 'text'");
                        await field.FillAsync("big");

                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        Assert.That(
                            await page.ContentAsync(),
                            Does.Contain($"{fieldName} must be a number"),
                            "The text was accepted as a number");

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        await page.GetByLabel(fieldName).FillAsync("42");

                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        Assert.That(
                            await page.GetByLabel(fieldName).InputValueAsync(),
                            Is.EqualTo("42"),
                            "The number was not saved");

                        Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");
                    }
                    finally
                    {
                        await page.GotoAsync(this.TestSettings.TestForumUrl);

                        if (await page.Locator("//li[contains(@class,'dropdown-notify')]").IsVisibleAsync())
                        {
                            await page.LogOutUserAsync();
                        }

                        await this.LoginAdminAsync(page);

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/ProfileDefinitions");

                        await page.Locator(".profile-definition-row", new PageLocatorOptions { HasText = fieldName })
                            .Locator(".profile-definition-actions button[formaction*='Delete']").ClickAsync();

                        await page.SubmitAndWaitAsync(page.Locator(".bootbox .btn-success"));

                        await page.LogOutUserAsync();
                    }
                });
    }

    /// <summary>
    /// The own attachments can be paged and the selected attachment of page 2 is deleted (the pager was outside of
    /// the form and did nothing, the ids and the selection of the page before were shown).
    /// </summary>
    [Test]
    public async Task DeleteAttachmentOfSecondPageTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await this.LoginAdminAsync(page);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Attachments");

                    // more attachments than one page of 5 (the default page size)
                    var image = Convert.ToBase64String(
                        await System.IO.File.ReadAllBytesAsync(System.IO.Path.GetFullPath(@"..\..\..\..\testfiles\avatar.png")));
                    var prefix = $"paging{Random.Shared.Next()}";

                    var statuses = await page.EvaluateAsync<int[]>(
                        """
                        async ([baseUrl, image, prefix]) => {
                            const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
                            const bytes = Uint8Array.from(atob(image), c => c.charCodeAt(0));
                            const statuses = [];
                            for (let i = 0; i < 7; i++) {
                                const data = new FormData();
                                data.append('file', new File([bytes], prefix + '-' + i + '.png', { type: 'image/png' }));
                                const response = await fetch(baseUrl + 'api/FileUpload/Upload', {
                                    method: 'POST', headers: { 'RequestVerificationToken': token }, body: data });
                                statuses.push(response.status);
                            }
                            return statuses;
                        }
                        """,
                        new object[] { this.TestSettings.TestForumUrl, image, prefix });

                    Assert.That(statuses, Is.All.EqualTo(200), "The attachments were not uploaded");

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Attachments");

                    var items = page.Locator("li.list-group-item:has(input[type='checkbox'])");
                    var firstOfPage1 = (await items.First.InnerTextAsync()).Trim();

                    await items.First.Locator("input[type='checkbox']").CheckAsync();

                    await page.SubmitAndWaitAsync(
                        page.Locator(".pagination .page-link", new PageLocatorOptions { HasTextRegex = new System.Text.RegularExpressions.Regex(@"^\s*2\s*$") }).First);

                    var firstOfPage2 = (await items.First.InnerTextAsync()).Trim();

                    Assert.That(firstOfPage2, Is.Not.EqualTo(firstOfPage1), "Page 2 is not shown");
                    Assert.That(await items.First.Locator("input[type='checkbox']").IsCheckedAsync(), Is.False, "The selection of page 1 is shown on page 2");

                    await items.First.Locator("input[type='checkbox']").CheckAsync();

                    // confirmed in a dialog
                    await page.Locator("button[formaction*='DeleteSelected']").ClickAsync();
                    await page.SubmitAndWaitAsync(page.Locator(".bootbox .btn-success"));

                    // all attachments on one page
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Attachments");
                    await page.EvaluateAsync("() => window.yafTestOldPage = true");
                    await page.Locator("select#Size").SelectOptionAsync(["50"]);
                    await page.WaitForFunctionAsync("() => !window.yafTestOldPage && document.readyState === 'complete'");

                    var pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Not.Contain(firstOfPage2.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)[0]), "The selected attachment of page 2 was not deleted");
                    Assert.That(pageSource, Does.Contain(firstOfPage1.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)[0]), "The attachment of page 1 was deleted");
                });
    }

    /// <summary>
    /// The selected topic subscription of page 2 is removed, not the one at the same place of page 1
    /// (the ids and the selection of the page before were shown).
    /// </summary>
    [Test]
    public async Task UnsubscribeTopicOfSecondPageTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await this.LoginAdminAsync(page);

                    // more watched topics than one page of 5
                    for (var i = 0; i < 6; i++)
                    {
                        await page.GotoPostPageAsync($"{this.TestSettings.TestForumUrl}PostTopic/{this.TestSettings.TestForumId}");
                        await page.Locator("//input[contains(@id,'_TopicSubject')]").FillAsync($"Watched paging {Random.Shared.Next()}");
                        await page.FrameLocator(".sceditor-container >> iframe").Locator("body").FillAsync("A watched topic");
                        await page.Locator("#Input_TopicWatch").CheckAsync();
                        await page.SubmitAndWaitAsync(page.Locator("//*[contains(@formaction,'PostReply')]"));
                    }

                    // the subscriptions are only listed with notifications
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Subscriptions");

                    var notification = await page.Locator("select#Input_NotificationType").InputValueAsync();

                    // the select sends the form, the setting is saved by the button
                    await page.EvaluateAsync("() => window.yafTestOldPage = true");
                    await page.Locator("select#Input_NotificationType").SelectOptionAsync(["0"]);
                    await page.WaitForFunctionAsync("() => !window.yafTestOldPage && document.readyState === 'complete'");
                    await page.SubmitAndWaitAsync(page.Locator("button[formaction*='Save']"));

                    try
                    {
                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Subscriptions");

                        await page.EvaluateAsync("() => window.yafTestOldPage = true");
                        await page.Locator("select#SizeTopics").SelectOptionAsync(["5"]);
                        await page.WaitForFunctionAsync("() => !window.yafTestOldPage && document.readyState === 'complete'");

                        var topics = page.Locator("li.list-group-item:has(input[id^='Input_Topics_'][type='checkbox'])");

                        Assert.That(await topics.CountAsync(), Is.EqualTo(5), "The page size was not changed");

                        var firstOfPage1 = (await topics.First.Locator("a").InnerTextAsync()).Trim();

                        await topics.First.Locator("input[type='checkbox']").CheckAsync();

                        // the pager of the topics is the last one (the forums have their own)
                        await page.SubmitAndWaitAsync(
                            page.Locator(".pagination").Last.Locator(".page-link", new LocatorLocatorOptions { HasTextRegex = new System.Text.RegularExpressions.Regex(@"^\s*2\s*$") }));

                        Assert.That(await topics.First.Locator("input[type='checkbox']").IsCheckedAsync(), Is.False, "The selection of page 1 is shown on page 2");

                        var firstOfPage2 = (await topics.First.Locator("a").InnerTextAsync()).Trim();

                        Assert.That(firstOfPage2, Is.Not.EqualTo(firstOfPage1), "Page 2 is not shown");

                        await topics.First.Locator("input[type='checkbox']").CheckAsync();
                        await page.SubmitAndWaitAsync(page.Locator("button[formaction*='UnsubscribeTopics']"));

                        // all subscriptions on one page
                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Subscriptions");
                        await page.EvaluateAsync("() => window.yafTestOldPage = true");
                        await page.Locator("select#SizeTopics").SelectOptionAsync(["50"]);
                        await page.WaitForFunctionAsync("() => !window.yafTestOldPage && document.readyState === 'complete'");

                        var names = await topics.Locator("a").AllInnerTextsAsync();

                        Assert.That(System.Linq.Enumerable.Select(names, n => n.Trim()), Does.Not.Contain(firstOfPage2), "The selected subscription of page 2 was not removed");
                        Assert.That(System.Linq.Enumerable.Select(names, n => n.Trim()), Does.Contain(firstOfPage1), "The subscription of page 1 was removed");
                    }
                    finally
                    {
                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Subscriptions");
                        await page.EvaluateAsync("() => window.yafTestOldPage = true");
                        await page.Locator("select#Input_NotificationType").SelectOptionAsync([notification]);
                        await page.WaitForFunctionAsync("() => !window.yafTestOldPage && document.readyState === 'complete'");
                        await page.SubmitAndWaitAsync(page.Locator("button[formaction*='Save']"));
                    }
                });
    }

    /// <summary>
    /// The name of a custom field (set by the admin of the board) is a text: the message of an invalid value
    /// showed it as html (the notification and the hint of required fields are html).
    /// </summary>
    [Test]
    public async Task CustomFieldNameIsTextTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    var label = $"Size {Random.Shared.Next(1000, 9999)}";
                    var fieldName = $"{label} <img src=x onerror=window.__xss=1>";

                    await this.LoginAdminAsync(page);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/ProfileDefinitions");

                    await page.Locator("#NewProfileDefinition").ClickAsync();

                    var dialog = page.Locator(".modal.show");

                    await dialog.Locator("#Name").FillAsync(fieldName);
                    await dialog.Locator("#DataType").SelectOptionAsync("Number");
                    await dialog.Locator("#Length").FillAsync("0");

                    await page.RunAndWaitForResponseAsync(
                        () => dialog.Locator("button[data-bs-save='editModal']").ClickAsync(),
                        r => r.Url.Contains("ProfileDefinition/Edit"));

                    await page.Locator(".profile-definition-name", new PageLocatorOptions { HasText = label }).WaitForAsync();

                    try
                    {
                        Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");

                        Assert.That(
                            await page.LoginUserAsync(
                                this.TestSettings,
                                this.TestSettings.TestUserName,
                                this.TestSettings.TestUserPassword),
                            Is.True,
                            "Login failed");

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        var field = page.GetByLabel(label);

                        // the browser only allows numbers, a manipulated form sends text
                        await field.EvaluateAsync("input => input.type = 'text'");
                        await field.FillAsync("big");

                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        await page.Locator(".toast").First.WaitForAsync();
                        await page.WaitForTimeoutAsync(500);

                        Assert.That(await page.EvaluateAsync<bool>("() => window.__xss === 1"), Is.False, "The name of the field runs as script");
                        Assert.That(await page.Locator(".toast").First.InnerTextAsync(), Does.Contain(fieldName), "The name is not shown as text");

                        Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");
                    }
                    finally
                    {
                        await page.GotoAsync(this.TestSettings.TestForumUrl);

                        if (await page.Locator("//li[contains(@class,'dropdown-notify')]").IsVisibleAsync())
                        {
                            await page.LogOutUserAsync();
                        }

                        await this.LoginAdminAsync(page);

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/ProfileDefinitions");

                        await page.Locator(".profile-definition-row", new PageLocatorOptions { HasText = label })
                            .Locator(".profile-definition-actions button[formaction*='Delete']").ClickAsync();

                        await page.SubmitAndWaitAsync(page.Locator(".bootbox .btn-success"));

                        await page.LogOutUserAsync();
                    }
                });
    }

    /// <summary>
    /// The name and the default value of a custom field are limited to their columns
    /// (MySQL creates them with 255 characters, a longer value was not saved).
    /// </summary>
    [Test]
    public async Task LongCustomFieldNameIsLimitedTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    var fieldName = $"Long field {Random.Shared.Next(1000, 9999)} ".PadRight(300, 'x');

                    await this.LoginAdminAsync(page);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/ProfileDefinitions");

                    await page.Locator("#NewProfileDefinition").ClickAsync();

                    var dialog = page.Locator(".modal.show");

                    await dialog.Locator("#Name").FillAsync(fieldName);
                    await dialog.Locator("#Length").FillAsync("0");
                    await dialog.Locator("#DefaultValue").FillAsync(new string('d', 300));

                    var response = await page.RunAndWaitForResponseAsync(
                                       () => dialog.Locator("button[data-bs-save='editModal']").ClickAsync(),
                                       r => r.Url.Contains("ProfileDefinition/Edit"));

                    Assert.That(response.Status, Is.EqualTo(200), "The definition was not saved");

                    var item = page.Locator(".profile-definition-row", new PageLocatorOptions { HasText = fieldName[..255] });

                    await item.Locator(".profile-definition-name").WaitForAsync();

                    await item.Locator(".profile-definition-actions button[formaction*='Delete']").ClickAsync();

                    await page.SubmitAndWaitAsync(page.Locator(".bootbox .btn-success"));

                    await page.LogOutUserAsync();
                });
    }

    /// <summary>
    /// The settings only keep a language of the list and a page size of 1 - 100 (a manipulated form
    /// could break all pages of the user).
    /// </summary>
    [Test]
    public async Task SettingsWithInvalidValuesTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    await page.EvaluateAsync(
                        """
                        () => {
                            const form = document.querySelector("select[name='Size']").form;
                            const set = (name, value) => {
                                let field = form.querySelector(`[name='${name}']`);
                                if (field && field.tagName === 'SELECT') {
                                    field.add(new Option(value, value, true, true));
                                    field.value = value;
                                } else {
                                    field = document.createElement('input');
                                    field.type = 'hidden';
                                    field.name = name;
                                    field.value = value;
                                    form.appendChild(field);
                                }
                            };
                            set('Language', 'x');
                            set('Size', '1000000');
                        }
                        """);

                    await page.SubmitAndWaitAsync(page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save" }).Last);

                    var response = await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    Assert.That(response?.Status, Is.EqualTo(200), "The pages of the user fail");

                    Assert.That(await page.Locator("select[name='Size']").InputValueAsync(), Is.EqualTo("5"), "The page size was saved");

                    response = await page.GotoAsync(this.TestSettings.TestForumUrl);

                    Assert.That(response?.Status, Is.EqualTo(200), "The pages of the user fail");

                    Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");
                });
    }

    /// <summary>
    /// The settings only keep a theme and a time zone of the lists: a manipulated theme longer than
    /// the column failed the save with an error (not on Sqlite, which ignores the column length).
    /// </summary>
    [Test]
    public async Task SettingsWithUnknownThemeAndTimeZoneTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    await page.EvaluateAsync(
                        """
                        () => {
                            const form = document.querySelector("select[name='Size']").form;
                            const set = (name, value) => {
                                let field = form.querySelector(`[name='${name}']`);
                                if (field && field.tagName === 'SELECT') {
                                    field.add(new Option(value, value, true, true));
                                    field.value = value;
                                } else {
                                    field = document.createElement('input');
                                    field.type = 'hidden';
                                    field.name = name;
                                    field.value = value;
                                    form.appendChild(field);
                                }
                            };
                            set('Theme', 'x'.repeat(60));
                            set('TimeZone', 'Unknown/Zone');
                        }
                        """);

                    var response = await page.RunAndWaitForResponseAsync(
                                       () => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save" }).Last.ClickAsync(),
                                       r => r.Request.Method == "POST" && r.Url.Contains("EditSettings"));

                    Assert.That(response.Status, Is.LessThan(500), "Saving the settings failed");

                    var reload = await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    Assert.That(reload?.Status, Is.EqualTo(200), "The pages of the user fail");

                    Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");
                });
    }

    /// <summary>
    /// A user can't hide from the active users list with a manipulated settings form when
    /// "allow users to hide themselves" is disabled (the default).
    /// </summary>
    [Test]
    public async Task HideMeNeedsPermissionTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    Assert.That(
                        await page.Locator("input[name='HideMe'][type='checkbox']").CountAsync(),
                        Is.Zero,
                        "The hide me option is shown (the test needs it disabled)");

                    await page.EvaluateAsync(
                        """
                        () => {
                            const form = document.querySelector("select[name='Size']").form;
                            const field = document.createElement('input');
                            field.type = 'hidden';
                            field.name = 'HideMe';
                            field.value = 'true';
                            form.appendChild(field);
                        }
                        """);

                    await page.SubmitAndWaitAsync(page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save" }).Last);

                    // the own row of the active users list shows if the user is hidden
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}active-users/0");

                    Assert.That(
                        await page.Locator(".active-user-row .fa-user-secret").CountAsync(),
                        Is.Zero,
                        "The user is hidden from the active users list");

                    Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");
                });
    }

    private async Task LoginAdminAsync(IPage page)
    {
        Assert.That(
            await page.LoginUserAsync(this.TestSettings, this.TestSettings.AdminUserName, this.TestSettings.AdminPassword),
            Is.True,
            "Login failed");
    }

    /// <summary>
    /// The birthday is the same day for every viewer (it was converted like a point in time: users west of the
    /// time zone of the user saw the day before).
    /// </summary>
    [Test]
    public async Task BirthdayIsShownAsDateTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    // a time zone east of the viewer (Tokyo, UTC+9)
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    var timeZone = await page.Locator("select[name='TimeZone']").EvaluateAsync<string>(
                                       "select => { const o = [...select.options].find(o => o.text.includes('Tokyo')); select.value = o.value; return o.value; }");

                    Assert.That(timeZone, Is.Not.Empty, "The time zone was not found");

                    await page.SubmitAndWaitAsync(page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save" }).Last);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                    await page.Locator("#Input_Birthday").EvaluateAsync("input => input.value = '1990-05-10'");

                    await page.SubmitAndWaitAsync(page.Locator("button[formaction*='UpdateProfile']:not([aria-hidden])"));

                    var profileLink = await page.Locator("a", new PageLocatorOptions { HasText = "View Profile" }).First.GetAttributeAsync("href");

                    Assert.That(profileLink, Is.Not.Null, "The profile link is missing");

                    Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");

                    // a viewer in another time zone
                    Assert.That(
                        await page.LoginUserAsync(this.TestSettings, this.TestSettings.TestUserName, this.TestSettings.TestUserPassword),
                        Is.True,
                        "Login failed");

                    await page.GotoAsync(new Uri(new Uri(this.TestSettings.TestForumUrl), profileLink).ToString());

                    var birthday = page.Locator(".profile-pill", new PageLocatorOptions { Has = page.Locator(".fa-cake-candles") });

                    var text = await birthday.InnerTextAsync();

                    Assert.That(text, Does.Contain("10").And.Contain("1990"), $"The birthday is not the 10th ({text})");
                });
    }

    /// <summary>
    /// The block options are saved after an ignored user was removed from the list: the page stayed at the
    /// address of the "show posts" handler and the save button posted to it again (the options were not saved).
    /// </summary>
    [Test]
    public async Task SaveBlockOptionsAfterRemovingIgnoredUserTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    // a topic of a user that will be ignored
                    var ignoredUser = await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    var topicId = await page.CreateTopicAsync(
                                      this.TestSettings,
                                      this.TestSettings.TestForumId,
                                      $"Block options test {Random.Shared.Next()}",
                                      "A topic for the block options test");

                    Assert.That(topicId, Is.Not.Null, "The topic was not created");
                    Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");

                    await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}topic/{topicId}/topic");

                    await page.RunAndWaitForNextPageAsync(
                        () => page.Locator("[formaction*='AddIgnoredUser']").First.EvaluateAsync("button => button.click()"));

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/BlockOptions");

                    Assert.That(await page.ContentAsync(), Does.Contain(ignoredUser), "The ignored user is not listed");

                    // show the posts of the user again
                    await page.SubmitAndWaitAsync(page.Locator("button[formaction*='Delete']").First);

                    var option = page.Locator("form input.form-check-input[type=checkbox]").First;

                    Assert.That(await option.IsCheckedAsync(), Is.False, "The option is already set");

                    await option.CheckAsync();

                    await page.SubmitAndWaitAsync(
                        page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save", Exact = true }));

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/BlockOptions");

                    Assert.That(
                        await page.Locator("form input.form-check-input[type=checkbox]").First.IsCheckedAsync(),
                        Is.True,
                        "The block option was not saved");
                });
    }

    /// <summary>
    /// Too long values of the profile fields (real name, location, city, homepage and blog have 255 characters in
    /// the database) are refused with a warning: they failed the save with an error on SQL Server, MySQL and
    /// PostgreSQL. The homepage gets "https://" in front, also that has to fit.
    /// </summary>
    [Test]
    public async Task LongProfileFieldsAreRefusedTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    var fields = new System.Collections.Generic.Dictionary<string, string>
                                     {
                                         ["#Input_RealName"] = new('r', 300),
                                         ["#Input_Location"] = new('l', 300),
                                         ["#Input_City"] = new('c', 300),
                                         ["#Input_HomePage"] = $"{new string('h', 245)}.example",
                                         ["#Input_Blog"] = $"https://blog.example/{new string('b', 290)}"
                                     };

                    foreach (var (field, value) in fields)
                    {
                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        // the server has to check the length (the checks of the browser can be removed)
                        await page.Locator(field).EvaluateAsync("input => { input.removeAttribute('maxlength'); input.type = 'text'; input.form.noValidate = true; }");
                        await page.Locator(field).FillAsync(value);

                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        Assert.That(page.Url, Does.Contain("Profile/EditProfile"), $"{field}: the too long value was not refused ({page.Url})");
                        Assert.That(
                            await page.Locator("body").InnerTextAsync(),
                            Does.Contain("length cannot be more than 255 characters"),
                            $"{field}: the warning is missing");
                    }

                    // a value of 255 characters can be saved
                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");
                    await page.Locator("#Input_RealName").FillAsync(new string('r', 255));
                    await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                    Assert.That(await page.ContentAsync(), Does.Contain("Your profile was saved."), "The profile was not saved");
                });
    }

    /// <summary>
    /// A field that is not accepted (here a display name that is not allowed) shows the form again with the changes:
    /// the page was loaded again and all changes were lost.
    /// </summary>
    [Test]
    public async Task InvalidProfileKeepsTheChangesTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    var userName = await page.RegisterNewTestUserAsync(this.TestSettings, this.Fixture.SmtpServer);

                    Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");

                    await page.SetDisplayNamesAsync(this.TestSettings, true);

                    try
                    {
                        Assert.That(
                            await page.LoginUserAsync(this.TestSettings, userName, this.TestSettings.TestUserPassword),
                            Is.True,
                            "Login failed");

                        var interests = $"Interests {Random.Shared.Next()}";

                        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditProfile");

                        await page.Locator("#Input_Interests").FillAsync(interests);
                        await page.Locator("#Input_DisplayName").FillAsync("Guest");

                        await page.SubmitAndWaitAsync(page.Locator("//button[contains(@formaction,'UpdateProfile') and not(@aria-hidden)]"));

                        await Assert.MultipleAsync(
                            async () =>
                                {
                                    Assert.That(
                                        await page.ContentAsync(),
                                        Does.Contain("Username cannot contain semi-colons"),
                                        "No message about the display name");
                                    Assert.That(
                                        await page.Locator("#Input_Interests").InputValueAsync(),
                                        Is.EqualTo(interests),
                                        "The changes are lost");
                                });

                        Assert.That(await page.LogOutUserAsync(), Is.True, "Logout failed");
                    }
                    finally
                    {
                        // the other tests run without display names
                        await page.SetDisplayNamesAsync(this.TestSettings, false);
                    }
                });
    }

    /// <summary>
    /// The size of an attachment is shown in KB (the page showed the bytes and "/1024kb").
    /// </summary>
    [Test]
    public async Task AttachmentSizeIsShownInKbTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await this.LoginAdminAsync(page);

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Attachments");

                    var image = Convert.ToBase64String(
                        await System.IO.File.ReadAllBytesAsync(System.IO.Path.GetFullPath(@"..\..\..\..\testfiles\avatar.png")));
                    var name = $"size{Random.Shared.Next()}.png";

                    var status = await page.EvaluateAsync<int>(
                        """
                        async ([baseUrl, image, name]) => {
                            const token = document.querySelector('input[name="__RequestVerificationToken"]').value;
                            const bytes = Uint8Array.from(atob(image), c => c.charCodeAt(0));
                            const data = new FormData();
                            data.append('file', new File([bytes], name, { type: 'image/png' }));
                            const response = await fetch(baseUrl + 'api/FileUpload/Upload', {
                                method: 'POST', headers: { 'RequestVerificationToken': token }, body: data });
                            return response.status;
                        }
                        """,
                        new object[] { this.TestSettings.TestForumUrl, image, name });

                    Assert.That(status, Is.EqualTo(200), "The attachment was not uploaded");

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/Attachments");

                    // the test image has 5480 bytes
                    var item = page.Locator("li.list-group-item", new PageLocatorOptions { HasText = name });

                    Assert.That(await item.First.InnerTextAsync(), Does.Contain("5 KB").And.Not.Contain("/1024"), "The size is not shown in KB");
                });
    }

    /// <summary>
    /// The settings stay open after saving and say that they were saved (the page went to the account without a message).
    /// </summary>
    [Test]
    public async Task SettingsSavedMessageTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName,
                            this.TestSettings.TestUserPassword), Is.True,
                        "Login failed");

                    await page.GotoAsync($"{this.TestSettings.TestForumUrl}Profile/EditSettings");

                    await page.SubmitAndWaitAsync(page.Locator(".profile-edit-actions button[type='submit']"));

                    await Assert.MultipleAsync(
                        async () =>
                            {
                                Assert.That(page.Url, Does.Contain("EditSettings"), "The settings page is not shown again");
                                Assert.That(await page.ContentAsync(), Does.Contain("Your settings were saved."), "No message");
                            });
                });
    }
}
