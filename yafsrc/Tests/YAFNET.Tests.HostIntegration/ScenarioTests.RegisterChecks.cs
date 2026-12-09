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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
namespace YAF.Tests.HostIntegration;

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The register page: disabled registrations, the checks of the passwords, the user name and the display name, an
/// address of the banned e-mail addresses with each bot handling, the notification of the admins and a verification
/// mail that can not be sent.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Register_Checks_The_Values_And_Handles_Bots()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<string> RegisterAsync(string name, string email = null, Dictionary<string, string> values = null)
        {
            using var guest = this.Host.CreateBrowser();

            var form = new Dictionary<string, string>
            {
                ["Input.UserName"] = name,
                ["Input.Email"] = email ?? $"{Guid.NewGuid():N}@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.ConfirmPassword"] = HostApplication.Password
            };

            foreach (var (key, value) in values ?? [])
            {
                form[key] = value;
            }

            var (response, body) = await HtmlForms.SubmitAsync(guest, "/Account/Register", values: form);

            OkPage(response, body);

            return body;
        }

        long Users(string name) => this.Scalar($"select count(*) from yaf_User where Name = '{name}'");

        // disabled registrations
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.DisableRegistrations"] = "true" });

        try
        {
            using var guest = this.Host.CreateBrowser();

            var (response, _) = await HtmlForms.GetAsync(guest, "/Account/Register");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the registrations are disabled");

            // a direct post with the anti forgery token of another page creates no account either
            using var index = await guest.GetAsync("/");

            var token = Regex.Match(
                await index.Content.ReadAsStringAsync(),
                "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"");

            token.Success.Should().BeTrue("the index has a form with an anti forgery token");

            using var post = await guest.PostAsync(
                "/Account/Register",
                new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["Input.UserName"] = "ClosedRegistration",
                        ["Input.Email"] = "closed-registration@example.com",
                        ["Input.Password"] = HostApplication.Password,
                        ["Input.ConfirmPassword"] = HostApplication.Password,
                        ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups["token"].Value)
                    }));

            Users("ClosedRegistration").Should().Be(0, "the registrations are disabled");

            post.StatusCode.Should().Be(HttpStatusCode.Redirect, "the post is denied like the page");
            post.Headers.Location?.OriginalString.Should().Contain("/Info", "the post is denied like the page");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.DisableRegistrations"] = "false" });
        }

        // the passwords, the user name
        (await RegisterAsync("Mismatch", values: new Dictionary<string, string> { ["Input.ConfirmPassword"] = "Another-Password-1" }))
            .Should().Contain("Password and Confirm Password do not match!");
        (await RegisterAsync("Semi;colon")).Should().Contain("Username cannot contain semi-colons");
        (await RegisterAsync("Ab")).Should().Contain("must be more than 3 characters.");

        Users("Mismatch").Should().Be(0);
        Users("Semi;colon").Should().Be(0);
        Users("Ab").Should().Be(0);

        // the display name
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableDisplayName"] = "true", ["Input.UserNameMaxLength"] = "20" });

        try
        {
            (await RegisterAsync("ShortDisplay", values: new Dictionary<string, string> { ["Input.DisplayName"] = "Ab" }))
                .Should().Contain("must be more than 3 characters.");
            (await RegisterAsync("LongDisplay", values: new Dictionary<string, string> { ["Input.DisplayName"] = new string('d', 25) }))
                .Should().Contain("cannot be more than 20 characters.");
            (await RegisterAsync("BadDisplay", values: new Dictionary<string, string> { ["Input.DisplayName"] = "Bad;name" }))
                .Should().Contain("Username cannot contain semi-colons");
            (await RegisterAsync("TakenDisplay", values: new Dictionary<string, string> { ["Input.DisplayName"] = HostApplication.AdminName }))
                .Should().Contain("Your display name is already registered.");
            (await RegisterAsync(new string('u', 25))).Should().Contain("cannot be more than 20 characters.");

            Users("ShortDisplay").Should().Be(0);
            Users("LongDisplay").Should().Be(0);
            Users("BadDisplay").Should().Be(0);
            Users("TakenDisplay").Should().Be(0);
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableDisplayName"] = "false", ["Input.UserNameMaxLength"] = "50" });
        }

        // a banned address: registered (do nothing), waits for the approval, refused
        this.Scalar("insert into yaf_BannedEmail (BoardID, Mask, Since, Reason) values (1, '.*@bots\\.example', '2026-12-01 10:00:00', 'Bots'); select 1");

        try
        {
            foreach (var (handling, name) in new[] { ("0", "BotNothing"), ("1", "BotApproval"), ("2", "BotRefused") })
            {
                await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = handling });

                var body = await RegisterAsync(name, $"{name.ToLowerInvariant()}@bots.example");

                this.Scalar($"select count(*) from yaf_EventLog where Description like '%possible SPAM BOT: (user name : ''{name}''%'")
                    .Should().Be(1, $"the bot is logged: {Shorten(body)}");

                switch (handling)
                {
                    case "0":
                        Users(name).Should().Be(1, "the bot is registered like everyone");
                        body.Should().Contain("you still need to confirm your email");
                        break;
                    case "1":
                        Users(name).Should().Be(1);
                        body.Should().Contain("It has to be approved by an administrator");
                        break;
                    default:
                        Users(name).Should().Be(0, "the bot is refused");
                        body.Should().Contain("Spammers are not allowed");
                        break;
                }
            }
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "0" });

            this.Scalar("delete from yaf_BannedEmail where Reason = 'Bots'; select 1");
        }

        // the admins are notified, the verification mail fails
        var (settings, settingsBody) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Settings",
            "Save",
            new Dictionary<string, string> { ["Input.NotificationOnUserRegisterEmailList"] = "registrations@example.com" });

        OkPage(settings, settingsBody);

        this.Mails.FailingAddress = "unreachable@example.com";

        try
        {
            var body = await RegisterAsync("Unreachable", "unreachable@example.com");

            Users("Unreachable").Should().Be(1, "the account is created");
            body.Should().Contain("the verification email could not be sent");

            this.Mails.Sent.SelectMany(m => m.To.Mailboxes).Select(m => m.Address)
                .Should().Contain("registrations@example.com", "the admins are notified");
        }
        finally
        {
            this.Mails.FailingAddress = null;

            await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.NotificationOnUserRegisterEmailList"] = string.Empty });

            // the error of the mail is logged (the TearDown expects no error)
            this.Scalar("delete from yaf_EventLog where Description like '%Verification mail to unreachable@example.com failed%'; select 1");
        }
    }
}
