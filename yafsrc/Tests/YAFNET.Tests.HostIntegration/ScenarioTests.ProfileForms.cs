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

using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The profile form (own and Admin > Edit User): after the country was changed it is shown again with all entered
/// values, and saving the profile as an admin keeps what the user changed in the meantime.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Profile_Form_Keeps_The_Entered_Values_When_The_Country_Is_Changed()
    {
        var userId = await this.RegisterAsync("CountryChanger");

        this.Scalar(
            """
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            values (1, 'Favorite tree', 'Text', '', 0, 50, 0, 0);
            select 1
            """);

        try
        {
            var field = this.Scalar("select ProfileDefinitionID from yaf_ProfileDefinition where Name = 'Favorite tree'");

            using var member = await this.SignInAsync("CountryChanger");
            using var admin = await this.SignInAsync(HostApplication.AdminName);

            await this.OpenEditUserAsync(userId, admin);

            foreach (var (browser, page) in new[]
                         {
                             (member, "/Profile/EditProfile"), (admin, $"/Admin/EditUser/UsersProfile?userId={userId}")
                         })
            {
                // the select sends the form without a button
                var form = await AntiforgeryAsync(browser, page);

                form["Input.UserId"] = userId.ToString();
                form["Input.Country"] = "US";
                form["Input.Gender"] = "Woman";
                form["Input.City"] = "Entered city";
                form["Input.CustomProfile[0].ID"] = field.ToString();
                form["Input.CustomProfile[0].DataType"] = "Text";
                form["Input.CustomProfile[0].Value"] = "Oak";

                using var content = new FormUrlEncodedContent(form);
                using var response = await browser.PostAsync(page, content);

                var body = await response.Content.ReadAsStringAsync();

                OkPage(response, body);

                string Options(string name) => Regex.Match(body, $"<select[^>]*name=\"{Regex.Escape(name)}\"[\\s\\S]*?</select>").Value;

                Options("Input.Region").Should().Contain("value=\"AK\"", $"{page} shows the regions of the country");
                Regex.IsMatch(Options("Input.Gender"), "<option(?=[^>]*value=\"Woman\")(?=[^>]*selected)").Should().BeTrue($"{page} keeps the gender");
                body.Should().Contain("Favorite tree", $"{page} shows the name of the custom field").And.Contain("value=\"Oak\"").And.Contain("value=\"Entered city\"");
            }
        }
        finally
        {
            this.Scalar("delete from yaf_ProfileDefinition where Name = 'Favorite tree'; select 1");
        }
    }

    [Test]
    public async Task Admin_Saves_A_Profile_And_Keeps_The_New_Password_Of_The_User()
    {
        var userId = await this.RegisterAsync("PasswordKeeper");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.OpenEditUserAsync(userId, admin);

        // the user changes the password while the editor is open
        this.Scalar("update yaf_AspNetUsers set PasswordHash = 'new hash' where UserName = 'PasswordKeeper'; select 1");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditUser/UsersProfile?userId={userId}",
            "Save",
            new Dictionary<string, string> { ["Input.City"] = "Vienna" });

        OkPage(response, body);

        this.Value("select Profile_City from yaf_AspNetUsers where UserName = 'PasswordKeeper'").Should().Be("Vienna");
        this.Value("select PasswordHash from yaf_AspNetUsers where UserName = 'PasswordKeeper'").Should().Be("new hash");
    }

    [Test]
    public async Task Admin_Avatar_Upload_Says_Why_A_File_Is_Refused()
    {
        var userId = await this.RegisterAsync("NoAvatarFile");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarUpload"] = "true" });
        await this.OpenEditUserAsync(userId, admin);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditUser/UsersAvatar?userId={userId}",
            "UploadUpdate",
            files: new Dictionary<string, HtmlForms.FormFile> { ["Upload"] = new("notes.txt", "text"u8.ToArray(), "text/plain") });

        OkPage(response, body);

        body.Should().Contain("The file uploaded is not a proper image file.");
    }
}
