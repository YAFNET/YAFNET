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

using System.Net;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The login page: the verification mail of an account that is not approved is sent again (only after the login with
/// the right password), an empty name is refused, the register button leads to the registration, a passkey sign-in
/// without or with an invalid credential fails (and is logged).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Login_Resends_The_Verification_And_Refuses_Failed_Passkeys()
    {
        const string Page = "/Account/Login";

        static string Token(string html) =>
            Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        // an account that waits for the verification of the address
        using (var browser = this.Host.CreateBrowser())
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                browser,
                "/Account/Register",
                values: new Dictionary<string, string>
                {
                    ["Input.UserName"] = "Resender",
                    ["Input.DisplayName"] = "Resender",
                    ["Input.Email"] = "resender@example.com",
                    ["Input.Password"] = HostApplication.Password,
                    ["Input.ConfirmPassword"] = HostApplication.Password
                });

            OkPage(response, body);

            // without the login the address is not known
            (_, body) = await HtmlForms.GetAsync(browser, Page);

            using (var unknown = await browser.PostAsync(
                       $"{Page}?handler=ResendConfirm",
                       new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = Token(body) })))
            {
                unknown.StatusCode.Should().Be(HttpStatusCode.OK);
                (await unknown.Content.ReadAsStringAsync()).Should().NotContain("Verification Mail was sent again");
            }

            body = await this.LoginBodyAsync(browser, "Resender", HostApplication.Password);

            body.Should().Contain("id=\"NotApproved\"");

            var sent = this.Mails.Sent.Count;

            using var resend = await browser.PostAsync(
                $"{Page}?handler=ResendConfirm",
                new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = Token(body) }));

            (await resend.Content.ReadAsStringAsync()).Should().Contain("Verification Mail was sent again to you.");

            this.Mails.Sent.Skip(sent).Should().Contain(m => m.To.Mailboxes.Any(a => a.Address == "resender@example.com"), "the mail is sent again");

            // the verification is gone (e.g. the admin approved the account meanwhile): nothing is sent
            body = await this.LoginBodyAsync(browser, "Resender", HostApplication.Password);

            this.Scalar("delete from yaf_CheckEmail where Email = 'resender@example.com'; select 1");

            sent = this.Mails.Sent.Count;

            using var gone = await browser.PostAsync(
                $"{Page}?handler=ResendConfirm",
                new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = Token(body) }));

            gone.StatusCode.Should().Be(HttpStatusCode.OK);
            (await gone.Content.ReadAsStringAsync()).Should().NotContain("Verification Mail was sent again");
            this.Mails.Sent.Count.Should().Be(sent);
        }

        using var guest = this.Host.CreateBrowser();

        // an empty name
        (await this.LoginBodyAsync(guest, string.Empty, HostApplication.Password)).Should().NotContain("id=\"NotApproved\"");
        (await this.WhoAmIAsync(guest)).Should().BeNull();

        // the register button
        var (registered, _) = await HtmlForms.SubmitAsync(guest, Page, "Register");

        registered.RequestMessage!.RequestUri!.AbsolutePath.Should().BeOneOf("/Account/Register", "/Privacy");

        // passkeys: no credential, a credential without a started sign-in (e.g. the options expired, it failed with
        // an error), an invalid credential of a started sign-in
        var (_, loginPage) = await HtmlForms.GetAsync(guest, Page);

        const string Failures = "select count(*) from yaf_EventLog where Description like '%Login Failure with a passkey%'";

        var before = this.Scalar(Failures);

        const string Invalid = "{\"id\":\"bm90LWEta2V5\",\"type\":\"public-key\"}";

        foreach (var (credential, started) in new[] { (string.Empty, false), (Invalid, false), (Invalid, true) })
        {
            if (started)
            {
                await PostOptionsAsync(guest, Page, $"{Page}?handler=PasskeyOptions");
            }

            using var passkey = await guest.PostAsync(
                $"{Page}?handler=Passkey",
                new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["__RequestVerificationToken"] = Token(loginPage), ["passkeyCredential"] = credential, ["passkeyRememberMe"] = "false"
                    }));

            passkey.StatusCode.Should().Be(HttpStatusCode.OK, credential);
            (await passkey.Content.ReadAsStringAsync()).Should().Contain("The sign-in with the passkey failed.", credential);
        }

        this.Scalar(Failures).Should().Be(before + 2, "the invalid credentials are logged");
        (await this.WhoAmIAsync(guest)).Should().BeNull();
    }
}
