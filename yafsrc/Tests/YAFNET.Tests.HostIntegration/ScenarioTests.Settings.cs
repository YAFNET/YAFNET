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

namespace YAF.Tests.HostIntegration;

using AngleSharp.Html.Parser;

using Google.Authenticator;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The settings of a member: e-mail address, theme and language, and the two-factor authentication.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Changes_The_Email_The_Theme_And_The_Language()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.AllowUserTheme"] = "true", ["Input.AllowUserLanguage"] = "true" });

        var userId = await this.RegisterAsync("Settler");

        using var member = await this.SignInAsync("Settler");

        const string Email = "select Email from yaf_AspNetUsers where UserName = 'Settler'";

        // refused: no address, the address of another user, a wrong password
        foreach (var (email, password) in new[]
                 {
                     ("not an address", HostApplication.Password), ("hostadmin@example.com", HostApplication.Password),
                     ("settler.new@example.com", "wrong password")
                 })
        {
            var (refused, refusedBody) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditSettings",
                values: new Dictionary<string, string> { ["Email"] = email, ["CurrentPassword"] = password });

            OkPage(refused, refusedBody);

            this.Value(Email).Should().Be("settler@example.com", $"{email} / {password} is refused: {Shorten(refusedBody)}");
        }

        // the new address is confirmed with a mail to it
        var (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            values: new Dictionary<string, string>
            {
                ["Email"] = "settler.new@example.com", ["CurrentPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        this.Mails.Sent.SelectMany(m => m.To.Mailboxes).Select(m => m.Address)
            .Should().Contain("settler.new@example.com", Shorten(body));

        // another theme and language
        var theme = await OtherOptionAsync(member, "/Profile/EditSettings", "Theme");
        var language = await OtherOptionAsync(member, "/Profile/EditSettings", "Language");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            values: new Dictionary<string, string> { ["Theme"] = theme, ["Language"] = language });

        OkPage(response, body);

        this.Value($"select ThemeFile from yaf_User where UserID = {userId}").Should().Be(theme, Shorten(body));
        this.Value($"select Culture from yaf_User where UserID = {userId}").Should().Be(language, Shorten(body));

        // a theme and a culture that are not in the lists (sent by the client): the defaults of the board
        (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            values: new Dictionary<string, string> { ["Theme"] = "../../evil", ["Language"] = "xx-XX" });

        OkPage(response, body);

        this.Value($"select ThemeFile from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>(Shorten(body));
        this.Value($"select Culture from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>(Shorten(body));
        this.Value($"select LanguageFile from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>(Shorten(body));
    }

    [Test]
    public async Task Member_Signs_In_With_Two_Factor_Authentication()
    {
        await this.RegisterAsync("Guarded");

        using var member = await this.SignInAsync("Guarded");

        const string Enabled = "select TwoFactorEnabled from yaf_AspNetUsers where UserName = 'Guarded'";

        // the key of the authenticator app is in the page
        var key = await HiddenValueAsync(member, "/Profile/EditSettings", "TwoFactorKey");

        var (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            "EnableTwoFa",
            new Dictionary<string, string> { ["CurrentPassword"] = HostApplication.Password, ["InputCode"] = "000000" });

        OkPage(response, body);

        this.Scalar(Enabled).Should().Be(0, $"a wrong code is refused: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            "EnableTwoFa",
            new Dictionary<string, string>
            {
                // the page makes a new key on every visit, the code is the one of this key
                ["CurrentPassword"] = HostApplication.Password, ["InputCode"] = Pin(key), ["TwoFactorKey"] = key
            });

        OkPage(response, body);

        this.Scalar(Enabled).Should().Be(1, $"the two-factor authentication is on: {Shorten(body)}");

        // the login asks for the code
        using var browser = this.Host.CreateBrowser();

        var (login, loginBody) = await HtmlForms.SubmitAsync(
            browser,
            "/Account/Login",
            values: new Dictionary<string, string> { ["Input.UserName"] = "Guarded", ["Input.Password"] = HostApplication.Password });

        OkPage(login, loginBody);

        (await this.WhoAmIAsync(browser)).Should().BeNull($"the code is missing: {login.RequestMessage!.RequestUri}");

        var authorize = login.RequestMessage!.RequestUri!.PathAndQuery;

        (response, body) = await HtmlForms.SubmitAsync(
            browser,
            authorize,
            values: new Dictionary<string, string> { ["ValidationCode"] = Pin(key) });

        OkPage(response, body);

        (await this.WhoAmIAsync(browser)).Should().Be("Guarded", $"the code signs in: {Shorten(body)}");

        // the code turns it off again
        // a wrong code doesn't turn it off
        (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            "DisableTwoFa",
            new Dictionary<string, string> { ["InputCode"] = Pin(key) == "000000" ? "111111" : "000000" });

        OkPage(response, body);

        this.Scalar(Enabled).Should().Be(1, $"a wrong code is refused: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            "DisableTwoFa",
            new Dictionary<string, string> { ["InputCode"] = Pin(key) });

        OkPage(response, body);

        this.Scalar(Enabled).Should().Be(0, $"the two-factor authentication is off: {Shorten(body)}");
    }

    /// <summary>
    /// The current code of an authenticator app.
    /// </summary>
    private static string Pin(string key)
    {
        return new TwoFactorAuthenticator().GetCurrentPIN(key);
    }

    /// <summary>
    /// The value of a hidden field of a page.
    /// </summary>
    private async static Task<string> HiddenValueAsync(HttpClient browser, string page, string name)
    {
        var (_, html) = await HtmlForms.GetAsync(browser, page);

        var document = await new HtmlParser().ParseDocumentAsync(html);

        var value = document.QuerySelector($"input[name='{name}']")?.GetAttribute("value");

        value.Should().NotBeNullOrEmpty($"{page} has the field {name}");

        return value;
    }

    /// <summary>
    /// An option of a select of the page that is not selected.
    /// </summary>
    private async static Task<string> OtherOptionAsync(HttpClient browser, string page, string name)
    {
        var (_, html) = await HtmlForms.GetAsync(browser, page);

        var document = await new HtmlParser().ParseDocumentAsync(html);

        var option = document.QuerySelectorAll($"select[name='{name}'] option")
            .FirstOrDefault(o => !o.HasAttribute("selected") && !string.IsNullOrEmpty(o.GetAttribute("value")));

        option.Should().NotBeNull($"{page} has another {name}");

        return option!.GetAttribute("value");
    }
}
