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
namespace YAF.Tests.HostIntegration;

using System.Net;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The verification link of the mails (Account > Approve): it approves a new account or confirms a new e-mail
/// address, a wrong key is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Guest_Verifies_The_Account_With_The_Link_Of_The_Mail()
    {
        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/Register",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = "Verifier",
                ["Input.DisplayName"] = "Verifier",
                ["Input.Email"] = "verifier@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.ConfirmPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        const string Approved = "select Flags & 2 from yaf_User where Name = 'Verifier'";

        this.Scalar(Approved).Should().Be(0, "the account waits for the verification");

        var link = this.VerificationLink("verifier@example.com");

        (response, body) = await HtmlForms.GetAsync(guest, link);

        OkPage(response, body);

        this.Scalar(Approved).Should().Be(2, $"the link approves the account: {Shorten(body)}");
        this.Scalar("select count(*) from yaf_CheckEmail where Email = 'verifier@example.com'").Should().Be(0, "the key is used");

        (await this.WhoAmIAsync(guest)).Should().Be("Verifier", "the user is signed in");

        // the used link is refused
        (response, body) = await HtmlForms.GetAsync(this.Host.CreateBrowser(), link);

        OkPage(response, body);

        body.Should().Contain("alert-danger", "the used key is refused");
    }

    [Test]
    public async Task Approve_Page_Refuses_A_Wrong_Key()
    {
        using var guest = this.Host.CreateBrowser();

        // without a key the form is shown, without an error
        var (response, body) = await HtmlForms.GetAsync(guest, "/Account/Approve");

        OkPage(response, body);

        body.Should().NotContain("alert-danger");

        (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/Approve",
            values: new Dictionary<string, string> { ["Input.Key"] = "not-a-key" });

        OkPage(response, body);

        body.Should().Contain("alert-danger", "the wrong key is refused");
    }

    [Test]
    public async Task Member_Confirms_The_New_Email_With_The_Link_Of_The_Mail()
    {
        await this.RegisterAsync("Mover");

        using var member = await this.SignInAsync("Mover");

        var (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            values: new Dictionary<string, string>
            {
                ["Email"] = "mover.new@example.com", ["CurrentPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        const string Email = "select Email from yaf_AspNetUsers where UserName = 'Mover'";

        this.Value(Email).Should().Be("mover@example.com", "the address changes with the link");

        (response, body) = await HtmlForms.GetAsync(member, this.VerificationLink("mover.new@example.com"));

        OkPage(response, body);

        this.Value(Email).Should().Be("mover.new@example.com", $"the link confirms the new address: {Shorten(body)}");
    }

    [Test]
    public async Task Addresses_With_Capital_Letters_Are_Verified_And_Changed()
    {
        using var guest = this.Host.CreateBrowser();

        // the mail is sent again on the login page
        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/Register",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = "Capital",
                ["Input.DisplayName"] = "Capital",
                ["Input.Email"] = "Capital.User@Example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.ConfirmPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        body = await this.LoginBodyAsync(guest, "Capital", HostApplication.Password);

        body.Should().Contain("id=\"NotApproved\"");

        int Sent() => this.Mails.Sent.Count(m => m.To.Mailboxes.Any(a => a.Address.Equals("capital.user@example.com", StringComparison.OrdinalIgnoreCase)));

        var before = Sent();

        using var resend = await guest.PostAsync("/Account/Login?handler=ResendConfirm", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Regex.Match(body, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value
            }));

        Sent().Should().Be(before + 1, "the verification mail is sent again");

        // a new address of a member
        await this.RegisterAsync("CapitalMover");

        using var member = await this.SignInAsync("CapitalMover");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            values: new Dictionary<string, string>
            {
                ["Email"] = "Capital.Mover@Example.com", ["CurrentPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        (response, body) = await HtmlForms.GetAsync(member, this.VerificationLink("Capital.Mover@Example.com"));

        OkPage(response, body);

        this.Value("select lower(Email) from yaf_AspNetUsers where UserName = 'CapitalMover'").Should().Be(
            "capital.mover@example.com",
            $"the link confirms the new address: {Shorten(body)}");
    }

    /// <summary>
    /// The verification link (Account/Approve) of the last mail to an address, relative to the forum.
    /// </summary>
    private string VerificationLink(string address)
    {
        var mail = this.Mails.Sent.LastOrDefault(m => m.To.Mailboxes.Any(a => a.Address == address));

        mail.Should().NotBeNull($"a mail was sent to {address}");

        var text = mail!.HtmlBody ?? mail.TextBody;

        var match = Regex.Match(text, """https?://[^\s"'<>]*/Account/Approve\?code=[^\s"'<>]+""", RegexOptions.IgnoreCase);

        match.Success.Should().BeTrue($"the mail has the verification link: {text}");

        var uri = new Uri(WebUtility.HtmlDecode(match.Value));

        return uri.PathAndQuery;
    }
}
