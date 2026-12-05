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

namespace YAF.Tests.UITests.AdminTests;

/// <summary>
/// Host > Mail Queue: every mail of the forum is saved in the queue first and sent in the background.
/// </summary>
public class MailQueueTests(ComposeScenario scenario) : DatabaseTestBase(scenario)
{
    /// <summary>
    /// A sent mail is listed as sent, without "Send now", and the host menu links the page.
    /// </summary>
    [Test]
    public async Task SentMailIsListedTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                var email = await this.RegisterUserAsync(page, "test.com");

                Assert.That(await this.Fixture.SmtpServer.WaitForEmailAsync(email), Is.Not.Null, "The mail was not sent");

                Assert.That(
                    await page.WaitForMailQueueStatusAsync(this.TestSettings, email, MailQueueExtensions.Sent),
                    Is.True,
                    "The sent mail is not listed");

                var row = page.MailQueueRow(email);

                Assert.That(
                    await row.Locator(".mail-actions button[formaction*='Retry']").CountAsync(),
                    Is.Zero,
                    "A sent mail can be sent again");

                Assert.That(
                    await page.Locator("a[href*='Admin/MailQueue']").CountAsync(),
                    Is.GreaterThan(0),
                    "The host menu has no link to the mail queue");
            });
    }

    /// <summary>
    /// A mail that waits because the mail server is not reachable is sent with "Send now" when the mail server is back.
    /// </summary>
    [Test]
    public async Task WaitingMailIsSentWithSendNowTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                string email;

                this.Fixture.SmtpServer.Stop();

                try
                {
                    email = await this.RegisterUserAsync(page, "test.com");

                    Assert.That(
                        await page.WaitForMailQueueStatusAsync(this.TestSettings, email, MailQueueExtensions.Pending),
                        Is.True,
                        "The mail is not waiting");
                }
                finally
                {
                    this.Fixture.SmtpServer = TestSmtpServer.Start(this.TestSettings.TestMailPort);
                }

                await page.SubmitAndWaitAsync(
                    page.MailQueueRow(email).Locator(".mail-actions button[formaction*='Retry']"));

                Assert.That(await this.Fixture.SmtpServer.WaitForEmailAsync(email), Is.Not.Null, "The mail was not sent");

                Assert.That(
                    await page.WaitForMailQueueStatusAsync(this.TestSettings, email, MailQueueExtensions.Sent),
                    Is.True,
                    "The mail is not listed as sent");
            });
    }

    /// <summary>
    /// A deleted waiting mail is not sent when the mail server is back.
    /// </summary>
    [Test]
    public async Task DeletedMailIsNotSentTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                string email;

                this.Fixture.SmtpServer.Stop();

                try
                {
                    email = await this.RegisterUserAsync(page, "test.com");

                    Assert.That(
                        await page.WaitForMailQueueStatusAsync(this.TestSettings, email, MailQueueExtensions.Pending),
                        Is.True,
                        "The mail is not waiting");

                    // the delete is confirmed in a dialog
                    await page.MailQueueRow(email).Locator(".mail-actions button[formaction*='Delete']").ClickAsync();
                    await page.SubmitAndWaitAsync(page.Locator(".bootbox .btn-success"));

                    await page.GotoMailQueueAsync(this.TestSettings);

                    Assert.That(await page.MailQueueRow(email).CountAsync(), Is.Zero, "The mail was not deleted");
                }
                finally
                {
                    this.Fixture.SmtpServer = TestSmtpServer.Start(this.TestSettings.TestMailPort);
                }

                await page.SendAllQueuedMailsAsync(this.TestSettings);

                Assert.That(
                    await this.Fixture.SmtpServer.WaitForEmailAsync(email, TimeSpan.FromSeconds(5)),
                    Is.Null,
                    "The deleted mail was sent");
            });
    }

    /// <summary>
    /// A mail the mail server refuses for good (an unknown address) fails at once with the error of the mail server,
    /// the dashboard warns the host admin, "Delete failed mails" deletes it.
    /// </summary>
    [Test]
    public async Task RefusedMailFailsTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
            {
                await this.LoginAdminAsync(page);

                var email = await this.RegisterUserAsync(page, TestSmtpServer.RefusedDomain);

                Assert.That(
                    await page.WaitForMailQueueStatusAsync(this.TestSettings, email, MailQueueExtensions.Failed),
                    Is.True,
                    "The refused mail did not fail");

                Assert.That(
                    await page.MailQueueRow(email).Locator(".mail-error").InnerTextAsync(),
                    Does.Contain("Mailbox unknown"),
                    "The error of the mail server is missing");

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/Admin");

                Assert.That(
                    await page.Locator("#DashboardMailQueue").IsVisibleAsync(),
                    Is.True,
                    "The dashboard does not warn about the failed mail");

                // the delete is confirmed in a dialog
                await page.GotoMailQueueAsync(this.TestSettings, MailQueueExtensions.Failed);
                await page.Locator("button[data-delete-failed]").ClickAsync();
                await page.SubmitAndWaitAsync(page.Locator(".bootbox .btn-success"));

                await page.GotoMailQueueAsync(this.TestSettings, MailQueueExtensions.Failed);

                Assert.That(await page.Locator(".mail-row").CountAsync(), Is.Zero, "The failed mails were not deleted");

                await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/Admin");

                Assert.That(
                    await page.Locator("#DashboardMailQueue").CountAsync(),
                    Is.Zero,
                    "The dashboard still warns about failed mails");
            });
    }

    /// <summary>
    /// Registers a user in Admin > Register User, the forum sends the verification mail.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="domain">The mail domain of the user.</param>
    /// <returns>The mail address of the user.</returns>
    private async Task<string> RegisterUserAsync(IPage page, string domain)
    {
        var userName = $"TempUser{Random.Shared.Next()}";
        var email = $"{userName.ToLower()}@{domain}";

        await page.GotoAsync($"{this.TestSettings.TestForumUrl}Admin/RegisterUser");

        await page.Locator("#Input_UserName").FillAsync(userName);
        await page.Locator("#Input_Email").FillAsync(email);
        await page.Locator("#Input_Password").FillAsync(this.TestSettings.TestUserPassword);
        await page.Locator("#Input_Password2").FillAsync(this.TestSettings.TestUserPassword);

        await page.SubmitAndWaitAsync(page.Locator("button[formaction*='ForumRegister']"));

        await page.GetByText($"User {userName} Created Successfully.").WaitForAsync();

        return email;
    }

    private async Task LoginAdminAsync(IPage page)
    {
        Assert.That(
            await page.LoginUserAsync(this.TestSettings, this.TestSettings.AdminUserName, this.TestSettings.AdminPassword),
            Is.True,
            "Login failed");
    }
}
