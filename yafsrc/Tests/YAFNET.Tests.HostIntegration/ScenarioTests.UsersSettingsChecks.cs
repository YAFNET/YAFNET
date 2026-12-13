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
/// Admin > Edit User > Settings: the saved theme and language of the user are shown, an empty theme and language
/// are the ones of the board, a culture that is not in the list is not saved; the time zone of the guest is the time
/// zone of the board.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Settings_Of_A_User_Use_The_Board_Defaults()
    {
        var userId = await this.RegisterAsync("SettingsDefaults");
        var guestId = (int)this.Scalar("select min(UserID) from yaf_User where BoardID = 1 and (Flags & 4) = 4");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.AllowUserTheme"] = "true", ["Input.AllowUserLanguage"] = "true" });

        async Task<string> SaveAsync(int id, Dictionary<string, string> values)
        {
            await this.OpenEditUserAsync(id, admin);

            var (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditUser/UsersSettings?userId={id}", "Save", values);

            OkPage(response, body);

            return body;
        }

        // the saved theme and language are shown
        await this.OpenEditUserAsync(userId, admin);

        var theme = await OtherOptionAsync(admin, $"/Admin/EditUser/UsersSettings?userId={userId}", "Input.Theme");
        var language = await OtherOptionAsync(admin, $"/Admin/EditUser/UsersSettings?userId={userId}", "Input.Language");

        await SaveAsync(userId, new Dictionary<string, string> { ["Input.Theme"] = theme, ["Input.Language"] = language });

        await this.OpenEditUserAsync(userId, admin);

        var (_, page) = await HtmlForms.GetAsync(admin, $"/Admin/EditUser/UsersSettings?userId={userId}");

        System.Text.RegularExpressions.Regex.IsMatch(page, $"<option(?=[^>]*value=\"{theme}\")(?=[^>]*selected)").Should().BeTrue("the theme is selected");
        System.Text.RegularExpressions.Regex.IsMatch(page, $"<option(?=[^>]*value=\"{language}\")(?=[^>]*selected)").Should().BeTrue("the language is selected");

        // empty: the board's, an unknown culture
        await SaveAsync(userId, new Dictionary<string, string> { ["Input.Theme"] = string.Empty, ["Input.Language"] = string.Empty });

        this.Value($"select ThemeFile from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>();
        this.Value($"select Culture from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>();

        await SaveAsync(userId, new Dictionary<string, string> { ["Input.Language"] = "xx-XX" });

        this.Value($"select Culture from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>("the culture is not in the list");

        // the time zone of the guest
        const string BoardTimeZone = "select Value from yaf_Registry where Name = 'timezone' and BoardID = 1";

        var before = this.Value(BoardTimeZone);

        await this.OpenEditUserAsync(guestId, admin);

        var timeZone = await OtherOptionAsync(admin, $"/Admin/EditUser/UsersSettings?userId={guestId}", "Input.TimeZone");

        try
        {
            await SaveAsync(guestId, new Dictionary<string, string> { ["Input.TimeZone"] = timeZone });

            this.Value(BoardTimeZone).Should().Be(timeZone, "the time zone of the guest is the one of the board");
        }
        finally
        {
            this.Scalar(
                before is null or DBNull
                    ? "delete from yaf_Registry where Name = 'timezone' and BoardID = 1; select 1"
                    : $"update yaf_Registry set Value = '{before}' where Name = 'timezone' and BoardID = 1; select 1");
        }
    }

    [Test]
    [Description("Without the choice of the theme and the language the admin can not change them either")]
    public async Task Admin_Settings_Of_A_User_Keep_Theme_And_Language_When_Users_Can_Not_Choose()
    {
        var userId = await this.RegisterAsync("SettingsFixed");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Setting = "select Value from yaf_Registry where BoardID is null and lower(Name) = '{0}'";

        var themeBefore = this.Value(string.Format(Setting, "allowusertheme"))?.ToString();
        var languageBefore = this.Value(string.Format(Setting, "allowuserlanguage"))?.ToString();

        this.Scalar($"update yaf_User set ThemeFile = 'own-theme', LanguageFile = 'own.json', Culture = 'de-DE' where UserID = {userId}; select 1");

        try
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.AllowUserTheme"] = "false", ["Input.AllowUserLanguage"] = "false" });

            await this.OpenEditUserAsync(userId, admin);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersSettings?userId={userId}",
                "Save",
                new Dictionary<string, string> { ["Input.Theme"] = "other", ["Input.Language"] = "en-US" });

            OkPage(response, body);

            this.Value($"select ThemeFile from yaf_User where UserID = {userId}").Should().Be("own-theme");
            this.Value($"select LanguageFile from yaf_User where UserID = {userId}").Should().Be("own.json");
            this.Value($"select Culture from yaf_User where UserID = {userId}").Should().Be("de-DE");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.AllowUserTheme"] = string.Equals(themeBefore, "true", StringComparison.OrdinalIgnoreCase) ? "true" : "false",
                    ["Input.AllowUserLanguage"] = string.Equals(languageBefore, "true", StringComparison.OrdinalIgnoreCase) ? "true" : "false"
                });
        }
    }
}
