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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The own profile: the region of the country is selected, an empty custom field shows its default value, an
/// invalid home page is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Own_Profile_Shows_The_Region_And_Refuses_A_Bad_Home_Page()
    {
        var userId = await this.RegisterAsync("OwnRegionDweller");

        this.Scalar(
            """
            update yaf_AspNetUsers set Profile_Country = 'US', Profile_Region = 'AK' where UserName = 'OwnRegionDweller';
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            values (1, 'Own motto', 'Text', 'Seize the day', 0, 50, 1, 0);
            select 1
            """);

        try
        {
            using var member = await this.SignInAsync("OwnRegionDweller");

            var (response, body) = await HtmlForms.GetAsync(member, "/Profile/EditProfile");

            OkPage(response, body);

            static bool Selected(string html, string select, string value) =>
                Regex.IsMatch(
                    Regex.Match(html, $"<select[^>]*name=\"{Regex.Escape(select)}\"[\\s\\S]*?</select>").Value,
                    $"<option(?=[^>]*value=\"{value}\")(?=[^>]*selected)");

            Selected(body, "Input.Region", "AK").Should().BeTrue("the region is selected");
            body.Should().Contain("value=\"Seize the day\"", "the default value of the field is shown");

            (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditProfile",
                "UpdateProfile",
                new Dictionary<string, string> { ["Input.HomePage"] = "not a home page", ["Input.RealName"] = "Not saved" });

            OkPage(response, body);

            body.Should().Contain("You have entered an invalid address for your home page.");
            this.Value("select Profile_RealName from yaf_AspNetUsers where UserName = 'OwnRegionDweller'").Should().NotBe("Not saved");
        }
        finally
        {
            this.Scalar("delete from yaf_ProfileCustom where ProfileDefinitionID in (select ProfileDefinitionID from yaf_ProfileDefinition where Name = 'Own motto'); delete from yaf_ProfileDefinition where Name = 'Own motto'; select 1");
        }
    }
}
