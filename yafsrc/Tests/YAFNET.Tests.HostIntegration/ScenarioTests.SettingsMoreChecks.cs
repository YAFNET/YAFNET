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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The settings of a member: no language selected (the forum language), the two-factor authentication that is enabled
/// already, and an account without a password (an external login) that needs no current password.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Settings_Language_Two_Factor_And_Account_Without_Password()
    {
        const string Page = "/Profile/EditSettings";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowUserLanguage"] = "true" });

        var userId = await this.RegisterAsync("SettingsMore");

        this.Scalar($"update yaf_User set LanguageFile = 'german.json', Culture = 'de-DE' where UserID = {userId}; select 1");

        using var member = await this.SignInAsync("SettingsMore");

        // no language: the language of the forum
        var (response, body) = await HtmlForms.SubmitAsync(member, Page, values: new Dictionary<string, string> { ["Language"] = string.Empty });

        OkPage(response, body);
        this.Value($"select coalesce(Culture, 'none') from yaf_User where UserID = {userId}").Should().Be("none", Shorten(body));

        // the two-factor authentication is enabled already: no new key
        this.Scalar("update yaf_AspNetUsers set TwoFactorEnabled = 1 where UserName = 'SettingsMore'; select 1");

        var form = await AntiforgeryAsync(member, Page);

        using (var content = new FormUrlEncodedContent(form))
        {
            using var enable = await member.PostAsync($"{Page}/EnableTwoFa", content);

            enable.StatusCode.Should().Be(HttpStatusCode.Redirect);
            enable.Headers.Location!.OriginalString.Should().EndWith(Page);
        }

        this.Scalar("update yaf_AspNetUsers set TwoFactorEnabled = 0, PasswordHash = null where UserName = 'SettingsMore'; select 1");

        // an account without a password changes the e-mail address without the current password
        (response, body) = await HtmlForms.SubmitAsync(
            member,
            Page,
            values: new Dictionary<string, string> { ["Email"] = "settings.more.new@example.com", ["CurrentPassword"] = string.Empty });

        OkPage(response, body);

        this.Mails.Sent.SelectMany(m => m.To.Mailboxes).Select(m => m.Address)
            .Should().Contain("settings.more.new@example.com", Shorten(body));
    }
}
