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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The profile and the settings of a user, changed by an admin in Admin > Edit user.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edits_The_Profile_And_The_Settings_Of_A_User()
    {
        var userId = await this.RegisterAsync("Edited");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.EnableDisplayName"] = "true",
                ["Input.AllowDisplayNameModification"] = "true",
                ["Input.AllowUserTheme"] = "true",
                ["Input.AllowUserLanguage"] = "true"
            });

        // a custom profile field (another test can have created it)
        this.Scalar(
            """
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            select 1, 'Hobby', 'Text', '', 0, 10, 1, 1
            where not exists (select 1 from yaf_ProfileDefinition where Name = 'Hobby')
            """);

        var hobby = this.Scalar("select ProfileDefinitionID from yaf_ProfileDefinition where Name = 'Hobby'");

        var profileTab = $"/Admin/EditUser/UsersProfile?userId={userId}";

        Dictionary<string, string> Profile(string displayName) =>
            new()
            {
                ["Input.DisplayName"] = displayName,
                ["Input.HomePage"] = "www.example.org",
                ["Input.Birthday"] = "1985-02-03",
                ["Input.Country"] = "AT",
                ["Input.City"] = "Wien",
                ["Input.CustomProfile[0].Value"] = "Chess and more"
            };

        // refused: too short, the display name of another user, too long
        foreach (var displayName in new[] { "E", HostApplication.AdminName, new string('E', 300) })
        {
            await this.OpenEditUserAsync(userId, admin);

            var (refused, refusedBody) = await HtmlForms.SubmitAsync(admin, profileTab, "Save", Profile(displayName));

            OkPage(refused, refusedBody);

            this.Value($"select DisplayName from yaf_User where UserID = {userId}")
                .Should().Be("Edited", $"{displayName[..Math.Min(20, displayName.Length)]} is refused: {Shorten(refusedBody)}");
        }

        // a value of the user stays when the admin saves the profile (every save deleted the custom values)
        this.Scalar($"insert into yaf_ProfileCustom (UserID, ProfileDefinitionID, Value) values ({userId}, {hobby}, 'Painting')");

        await this.OpenEditUserAsync(userId, admin);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            profileTab,
            "Save",
            new Dictionary<string, string> { ["Input.City"] = "Graz" });

        OkPage(response, body);

        this.Value($"select Value from yaf_ProfileCustom where UserID = {userId} and ProfileDefinitionID = {hobby}")
            .Should().Be("Painting", $"the value of the user stays: {Shorten(body)}");

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await HtmlForms.SubmitAsync(admin, profileTab, "Save", Profile("Edited by the admin"));

        OkPage(response, body);

        this.Value($"select DisplayName from yaf_User where UserID = {userId}").Should().Be("Edited by the admin", Shorten(body));
        this.Value($"select Value from yaf_ProfileCustom where UserID = {userId} and ProfileDefinitionID = {hobby}")
            .Should().Be("Chess and ", "a too long value is cut to the length of the field");
        this.Value("select Profile_Homepage from yaf_AspNetUsers where UserName = 'Edited'").Should().Be("https://www.example.org");

        // the settings tab: refused addresses, then a new address, theme and language
        var settingsTab = $"/Admin/EditUser/UsersSettings?userId={userId}";

        foreach (var email in new[] { "no address", "hostadmin@example.com" })
        {
            await this.OpenEditUserAsync(userId, admin);

            var (refused, refusedBody) = await HtmlForms.SubmitAsync(
                admin,
                settingsTab,
                "Save",
                new Dictionary<string, string> { ["Input.Email"] = email });

            OkPage(refused, refusedBody);

            this.Value("select Email from yaf_AspNetUsers where UserName = 'Edited'")
                .Should().Be("edited@example.com", $"{email} is refused: {Shorten(refusedBody)}");
        }

        await this.OpenEditUserAsync(userId, admin);

        var theme = await OtherOptionAsync(admin, settingsTab, "Input.Theme");
        var language = await OtherOptionAsync(admin, settingsTab, "Input.Language");

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            settingsTab,
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Email"] = "edited.new@example.com", ["Input.Theme"] = theme, ["Input.Language"] = language
            });

        OkPage(response, body);

        this.Value("select Email from yaf_AspNetUsers where UserName = 'Edited'").Should().Be("edited.new@example.com", Shorten(body));
        this.Value($"select ThemeFile from yaf_User where UserID = {userId}").Should().Be(theme);
        this.Value($"select Culture from yaf_User where UserID = {userId}").Should().Be(language);
    }
}
