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
/// Display names and custom profile fields on the register page and in the own profile.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Display_Names_And_Custom_Profile_Fields()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.EnableDisplayName"] = "true", ["Input.AllowDisplayNameModification"] = "true"
            });

        // a custom text field of at most 10 characters, also on the register page
        this.Scalar(
            """
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            values (1, 'Hobby', 'Text', '', 0, 10, 1, 1)
            """);

        var hobby = this.Scalar("select ProfileDefinitionID from yaf_ProfileDefinition where Name = 'Hobby'");

        using var guest = this.Host.CreateBrowser();

        Dictionary<string, string> Registration(string displayName, string hobbyValue) =>
            new()
            {
                ["Input.UserName"] = "Profiled",
                ["Input.DisplayName"] = displayName,
                ["Input.Email"] = "profiled@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.ConfirmPassword"] = HostApplication.Password,
                ["Input.CustomProfile[0].Value"] = hobbyValue
            };

        // refused: a too short display name, the display name of another user
        foreach (var (displayName, hobbyValue) in new[] { ("P", "Chess"), (HostApplication.AdminName, "Chess") })
        {
            var (refused, refusedBody) = await HtmlForms.SubmitAsync(
                guest,
                "/Account/Register",
                values: Registration(displayName, hobbyValue));

            OkPage(refused, refusedBody);

            this.UserId("Profiled").Should().Be(0, $"{displayName} / {hobbyValue} is refused: {Shorten(refusedBody)}");
        }

        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/Register",
            values: Registration("Profiled Person", "Chess and much more"));

        OkPage(response, body);

        var userId = this.UserId("Profiled");

        userId.Should().BeGreaterThan(0, Shorten(body));
        this.Value($"select DisplayName from yaf_User where UserID = {userId}").Should().Be("Profiled Person");
        this.Value($"select Value from yaf_ProfileCustom where UserID = {userId} and ProfileDefinitionID = {hobby}")
            .Should().Be("Chess and ", "a too long value is cut to the length of the field");

        // the own profile of a member
        var memberId = await this.RegisterAsync("Describer");

        using var member = await this.SignInAsync("Describer");

        Dictionary<string, string> Profile(string displayName) =>
            new()
            {
                ["Input.DisplayName"] = displayName,
                ["Input.HomePage"] = "www.example.com",
                ["Input.Birthday"] = "1990-05-17",
                ["Input.Country"] = "DE",
                ["Input.City"] = "Berlin",
                ["Input.Interests"] = "Forums",
                ["Input.CustomProfile[0].Value"] = "Hiking"
            };

        foreach (var displayName in new[] { "D", "Profiled Person", new string('D', 300) })
        {
            (response, body) = await HtmlForms.SubmitAsync(member, "/Profile/EditProfile", "UpdateProfile", Profile(displayName));

            OkPage(response, body);

            this.Value($"select DisplayName from yaf_User where UserID = {memberId}")
                .Should().Be("Describer", $"the display name {displayName[..Math.Min(20, displayName.Length)]} is refused: {Shorten(body)}");
        }

        (response, body) = await HtmlForms.SubmitAsync(member, "/Profile/EditProfile", "UpdateProfile", Profile("The Describer"));

        OkPage(response, body);

        this.Value($"select DisplayName from yaf_User where UserID = {memberId}").Should().Be("The Describer", Shorten(body));
        this.Value($"select Value from yaf_ProfileCustom where UserID = {memberId} and ProfileDefinitionID = {hobby}")
            .Should().Be("Hiking");
        this.Value($"select Profile_Homepage from yaf_AspNetUsers where UserName = 'Describer'")
            .Should().Be("https://www.example.com", "the address gets a protocol");

        // an invalid blog address is refused
        var invalid = Profile("The Describer");

        invalid["Input.Blog"] = "not an address";

        (response, body) = await HtmlForms.SubmitAsync(member, "/Profile/EditProfile", "UpdateProfile", invalid);

        OkPage(response, body);

        this.Value($"select Profile_Blog from yaf_AspNetUsers where UserName = 'Describer'").Should().NotBe("not an address");

        // the profile shows the custom field
        var (profile, profileBody) = await HtmlForms.GetAsync(member, $"/UserProfile/{memberId}/describer");

        OkPage(profile, profileBody);

        profileBody.Should().Contain("Hiking");
    }
}
