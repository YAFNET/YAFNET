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
/// The register page checks the custom profile fields of the page: a required field and a number field.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Register_Checks_The_Custom_Profile_Fields()
    {
        // the fields of other tests are not shown on the register page meanwhile
        var others = this.Value(
            "select group_concat(ProfileDefinitionID) from yaf_ProfileDefinition where ShowOnRegisterPage = 1").ToString();

        this.Scalar(
            """
            update yaf_ProfileDefinition set ShowOnRegisterPage = 0;
            insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
            values (1, 'Shoe size', 'Number', '', 1, 3, 1, 1); select 1
            """);

        try
        {
            using var guest = this.Host.CreateBrowser();

            async Task<string> RegisterAsync(string shoeSize)
            {
                var (response, body) = await HtmlForms.SubmitAsync(
                    guest,
                    "/Account/Register",
                    values: new Dictionary<string, string>
                    {
                        ["Input.UserName"] = "CustomRegistrant",
                        ["Input.DisplayName"] = "CustomRegistrant",
                        ["Input.Email"] = "customregistrant@example.com",
                        ["Input.Password"] = HostApplication.Password,
                        ["Input.ConfirmPassword"] = HostApplication.Password,
                        ["Input.CustomProfile[0].Value"] = shoeSize
                    });

                OkPage(response, body);

                return body;
            }

            const string Registered = "select count(*) from yaf_AspNetUsers where UserName = 'CustomRegistrant'";

            (await RegisterAsync(string.Empty)).Should().Contain("Shoe size is required");
            this.Scalar(Registered).Should().Be(0);

            (await RegisterAsync("big")).Should().Contain("Shoe size must be a number");
            this.Scalar(Registered).Should().Be(0);

            await RegisterAsync("42");

            this.Scalar(Registered).Should().Be(1, "the valid field is accepted");
            this.Value("select c.Value from yaf_ProfileCustom c join yaf_User u on u.UserID = c.UserID where u.Name = 'CustomRegistrant'")
                .Should().Be("42", "the field is saved");
        }
        finally
        {
            this.Scalar("delete from yaf_ProfileCustom where ProfileDefinitionID in (select ProfileDefinitionID from yaf_ProfileDefinition where Name = 'Shoe size'); delete from yaf_ProfileDefinition where Name = 'Shoe size'; select 1");

            if (others.Length > 0)
            {
                this.Scalar($"update yaf_ProfileDefinition set ShowOnRegisterPage = 1 where ProfileDefinitionID in ({others}); select 1");
            }
        }
    }
}
