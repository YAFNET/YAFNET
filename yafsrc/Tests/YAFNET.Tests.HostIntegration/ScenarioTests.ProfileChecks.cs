/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The checks of the profile of a user in Admin > Edit user: an invalid home page or blog, a name that is not
/// allowed, too long fields and a custom number field without a number are refused; "Get location" on the profile
/// page of the member (the address of the browser) and of the admin (the last address of the user, not the one of the
/// admin) fills the country and the city that the IP locator finds into the form, without an address there is a message.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Profile_Of_A_User_Is_Checked()
    {
        var userId = await this.RegisterAsync("Checked");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.EnableDisplayName"] = "true", ["Input.AllowDisplayNameModification"] = "true"
            });

        // a custom number field (another test can have created it)
        this.Scalar(
            """
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            select 1, 'Shoe size', 'Number', '', 0, 5, 1, 0
            where not exists (select 1 from yaf_ProfileDefinition where Name = 'Shoe size')
            """);

        var shoeSize = this.Scalar("select ProfileDefinitionID from yaf_ProfileDefinition where Name = 'Shoe size'");

        var page = $"/Admin/EditUser/UsersProfile?userId={userId}";
        const string RealName = "select Profile_RealName from yaf_AspNetUsers where UserName = 'Checked'";

        // the index of the number field in the form
        await this.OpenEditUserAsync(userId, admin);

        var (response, body) = await HtmlForms.GetAsync(admin, page);

        OkPage(response, body);

        var index = System.Text.RegularExpressions.Regex.Match(
            body,
            $"name=\"Input\\.CustomProfile\\[(?<i>\\d+)\\]\\.ID\" value=\"{shoeSize}\"").Groups["i"].Value;

        index.Should().NotBeEmpty("the form has the number field");

        var refused = new Dictionary<string, Dictionary<string, string>>
        {
            ["home page"] = new() { ["Input.HomePage"] = "www.example.org/a page" },
            ["blog"] = new() { ["Input.Blog"] = "no blog" },
            ["name"] = new() { ["Input.DisplayName"] = "Guest" },
            ["interests"] = new() { ["Input.Interests"] = new string('i', 4001) },
            ["occupation"] = new() { ["Input.Occupation"] = new string('o', 401) },
            ["location"] = new() { ["Input.Location"] = new string('l', 256) },
            ["number"] = new() { [$"Input.CustomProfile[{index}].Value"] = "big" }
        };

        foreach (var (field, values) in refused)
        {
            values["Input.RealName"] = "Not saved";

            await this.OpenEditUserAsync(userId, admin);

            (response, body) = await HtmlForms.SubmitAsync(admin, page, "Save", values);

            OkPage(response, body);

            this.Value(RealName).Should().NotBe("Not saved", $"the {field} is refused: {Shorten(body)}");
        }

        // "Get location": without an address nothing is found, with it the IP locator of the host finds the country
        // and the city; the form keeps the other posted values
        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.EnableIPInfoService"] = "true", ["Input.IPLocatorUrlPath"] = "https://localhost/host/iplocator?ip={0}"
            });

        try
        {
            var address = System.Net.IPAddress.Parse("203.0.113.5");

            using var member = await this.SignInAsync("Checked");
            using var locatedMember = await this.SignInAsync("Checked", address);
            using var locatedAdmin = await this.SignInAsync(HostApplication.AdminName, address);

            // the admin page locates the user: the address of the admin is not used
            foreach (var (browser, form, userAddress, located) in new[]
                     {
                         (locatedAdmin, page, "null", false), (admin, page, "'203.0.113.7'", true),
                         (member, "/Profile/EditProfile", "null", false), (locatedMember, "/Profile/EditProfile", "null", true)
                     })
            {
                this.Scalar($"update yaf_User set IP = {userAddress} where UserID = {userId}");

                // the cache of Edit user is the one of the admin
                await this.OpenEditUserAsync(userId, form == page ? browser : admin);

                (response, body) = await HtmlForms.SubmitAsync(
                    browser,
                    form,
                    "GetLocation",
                    new Dictionary<string, string> { ["Input.Occupation"] = "Located", ["Input.City"] = "Typed" });

                OkPage(response, body);

                body.Should().Contain("value=\"Located\"", $"the posted values stay on {form}");

                if (!located)
                {
                    body.Should().Contain("No location was found for the IP address.", "there is no address");

                    continue;
                }

                body.Should().Contain($"value=\"{HostApplication.IpLocatorCity}\"", $"the city is found on {form}: {Shorten(body)}")
                    .And.NotContain("value=\"Typed\"");
                System.Text.RegularExpressions.Regex.IsMatch(
                        body,
                        $"<option(?=[^>]*value=\"{HostApplication.IpLocatorCountry}\")(?=[^>]*selected)")
                    .Should().BeTrue($"the country is found on {form}");
            }

            this.Value(RealName).Should().NotBe("Not saved", "the location is not saved");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableIPInfoService"] = "false" });
        }
    }
}
