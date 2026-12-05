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
/// The own profile (Edit Profile): an invalid blog, the name of the guest, too long fields and an empty required
/// custom field are refused; a home page with a spam word of a member with few posts is logged (and saved) or the
/// member is deleted, as the bot handling of the host settings says.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Profile_Is_Checked_And_Spam_Home_Pages_Are_Handled()
    {
        const string Page = "/Profile/EditProfile";
        const string Spam = "https://sportschoenenoutletonlinenl.example.com";
        const string Detected = "select count(*) from yaf_EventLog where Type = 2001 and Description like '%profile Homepage%'";

        await this.RegisterAsync("ProfileOwner");
        await this.RegisterAsync("ProfileBot");

        const string RealName = "select Profile_RealName from yaf_AspNetUsers where UserName = 'ProfileOwner'";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.EnableDisplayName"] = "true", ["Input.AllowDisplayNameModification"] = "true"
            });

        using var owner = await this.SignInAsync("ProfileOwner");

        async Task<string> SaveAsync(HttpClient browser, Dictionary<string, string> values)
        {
            var (response, body) = await HtmlForms.SubmitAsync(browser, Page, "UpdateProfile", values);

            OkPage(response, body);

            return body;
        }

        // refused
        var refused = new Dictionary<string, Dictionary<string, string>>
        {
            ["blog"] = new() { ["Input.Blog"] = "no blog" },
            ["name"] = new() { ["Input.DisplayName"] = "Guest" },
            ["interests"] = new() { ["Input.Interests"] = new string('i', 4001) },
            ["occupation"] = new() { ["Input.Occupation"] = new string('o', 401) },
            ["city"] = new() { ["Input.City"] = new string('c', 256) }
        };

        foreach (var (field, values) in refused)
        {
            values["Input.RealName"] = "Not saved";

            var body = await SaveAsync(owner, values);

            this.Value(RealName).Should().NotBe("Not saved", $"the {field} is refused: {Shorten(body)}");
        }

        // a required custom field
        this.Scalar(
            """
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            values (1, 'Favorite color', 'Text', '', 1, 20, 1, 0); select 1
            """);

        try
        {
            var body = await SaveAsync(owner, new Dictionary<string, string> { ["Input.RealName"] = "Not saved" });

            body.Should().Contain("Favorite color");
            this.Value(RealName).Should().NotBe("Not saved", "the required field is empty");
        }
        finally
        {
            this.Scalar("delete from yaf_ProfileDefinition where Name = 'Favorite color'; select 1");
        }

        // a home page with a spam word: logged and saved, the member is deleted
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "1" });

        try
        {
            var before = this.Scalar(Detected);

            await SaveAsync(owner, new Dictionary<string, string> { ["Input.HomePage"] = Spam, ["Input.RealName"] = "Spam saved" });

            this.Scalar(Detected).Should().Be(before + 1, "the spam bot is logged");
            this.Value(RealName).Should().Be("Spam saved", "the profile is saved");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "2" });

            using var bot = await this.SignInAsync("ProfileBot");

            await SaveAsync(bot, new Dictionary<string, string> { ["Input.HomePage"] = Spam });

            this.Scalar("select count(*) from yaf_User where Name = 'ProfileBot'").Should().Be(0, "the bot is deleted");
            this.Scalar($"{Detected} and Description like '%was deleted%'").Should().Be(1);
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "0" });
        }
    }
}
