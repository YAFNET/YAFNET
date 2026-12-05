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
/// The link of the mail to reset the password: without a code the page is refused, different passwords, an unknown
/// address and a wrong code are refused, the link of the mail sets the new password and signs the user in.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Resets_The_Password_With_The_Link_Of_The_Mail()
    {
        const string NewOne = "Reset-Password-9876";

        await this.RegisterAsync("Resetter");

        using var guest = this.Host.CreateBrowser();

        // without a code
        var (response, _) = await HtmlForms.GetAsync(guest, "/Account/ResetPassword");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the page needs a code");

        // the mail
        (response, var body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/ForgotPassword",
            values: new Dictionary<string, string> { ["Input.UserName"] = "Resetter" });

        OkPage(response, body);

        var mail = this.Mails.Sent.LastOrDefault(m => m.To.Mailboxes.Any(a => a.Address == "resetter@example.com"));

        mail.Should().NotBeNull("the mail is sent");

        var text = mail!.HtmlBody ?? mail.TextBody;
        var match = Regex.Match(text, """https?://[^\s"'<>]*/Account/ResetPassword\?code=[^\s"'<>]+""", RegexOptions.IgnoreCase);

        match.Success.Should().BeTrue($"the mail has the link: {text}");

        var link = new Uri(WebUtility.HtmlDecode(match.Value)).PathAndQuery;

        Task<(HttpResponseMessage Response, string Body)> ResetAsync(string url, string email, string password, string confirm) =>
            HtmlForms.SubmitAsync(
                guest,
                url,
                values: new Dictionary<string, string>
                {
                    ["Input.Email"] = email, ["Input.Password"] = password, ["Input.ConfirmPassword"] = confirm
                });

        // refused: different passwords, an unknown address, a wrong code
        (_, body) = await ResetAsync(link, "resetter@example.com", NewOne, "Something-Else-1");
        body.Should().Contain("Password and Confirm Password do not match!");

        (_, body) = await ResetAsync(link, "nobody@example.com", NewOne, NewOne);
        body.Should().Contain("Unable to locate the user name entered.");

        (_, body) = await ResetAsync("/Account/ResetPassword?code=wrong", "resetter@example.com", NewOne, NewOne);
        (await this.WhoAmIAsync(guest)).Should().BeNull($"a wrong code does not reset: {Shorten(body)}");

        // the link of the mail
        (response, body) = await ResetAsync(link, "resetter@example.com", NewOne, NewOne);

        OkPage(response, body);

        (await this.WhoAmIAsync(guest)).Should().Be("Resetter", $"the user is signed in after the reset: {Shorten(body)}");

        using var browser = this.Host.CreateBrowser();

        await this.LoginAsync(browser, "Resetter", NewOne);

        (await this.WhoAmIAsync(browser)).Should().Be("Resetter", "the new password signs in");
    }
}
