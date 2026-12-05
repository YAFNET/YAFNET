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
/// Admin > Edit User > Profile shows the saved country and region of the user, a gender that is not in the list as the
/// first one, and the default value of a custom field the user has no value for.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Profile_Of_A_User_Shows_Region_Gender_And_Defaults()
    {
        var userId = await this.RegisterAsync("RegionDweller");

        this.Scalar(
            """
            update yaf_AspNetUsers set Profile_Country = 'US', Profile_Region = 'AK', Profile_Gender = 99 where UserName = 'RegionDweller';
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            values (1, 'Motto', 'Text', 'Carpe diem', 0, 20, 0, 0);
            select 1
            """);

        try
        {
            using var admin = await this.SignInAsync(HostApplication.AdminName);

            await this.OpenEditUserAsync(userId, admin);

            var (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditUser/UsersProfile?userId={userId}");

            OkPage(response, body);

            static bool Selected(string html, string select, string value) =>
                Regex.IsMatch(
                    Regex.Match(html, $"<select[^>]*name=\"{Regex.Escape(select)}\"[\\s\\S]*?</select>").Value,
                    $"<option(?=[^>]*value=\"{value}\")(?=[^>]*selected)");

            Selected(body, "Input.Country", "US").Should().BeTrue("the country is selected");
            Selected(body, "Input.Region", "AK").Should().BeTrue("the region is selected");
            Selected(body, "Input.Gender", "Other").Should().BeTrue("a gender that is not in the list is the first one");
            body.Should().Contain("value=\"Carpe diem\"", "the default value of the field is shown");
        }
        finally
        {
            this.Scalar("delete from yaf_ProfileDefinition where Name = 'Motto'; select 1");
        }
    }
}
