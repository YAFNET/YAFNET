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

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Profile Definitions lists the custom profile fields (the icon of the type, how many users have a value,
/// the question of the delete says if values are deleted), the edit dialog shows a field, a field is deleted with the
/// values of the users.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Lists_Edits_And_Deletes_Profile_Definitions()
    {
        const string Page = "/Admin/ProfileDefinitions";

        var userId = await this.RegisterAsync("FieldOwner");

        long Definition(string name, string type)
        {
            this.Scalar(
                $"""
                 insert into yaf_ProfileDefinition (BoardID, Name, DataType, DefaultValue, Required, Length, ShowInUserInfo, ShowOnRegisterPage)
                 values (1, '{name}', '{type}', '', 0, 12, 0, 0);
                 select 1
                 """);

            return this.Scalar($"select ProfileDefinitionID from yaf_ProfileDefinition where Name = '{name}'");
        }

        var shoeSize = Definition("ShoeSize", "Number");
        var newsletter = Definition("Newsletter", "Check");
        var nickname = Definition("Nickname", "Text");

        this.Scalar($"insert into yaf_ProfileCustom (UserID, ProfileDefinitionID, Value) values ({userId}, {shoeSize}, '44'); select 1");

        try
        {
            using var admin = await this.SignInAsync(HostApplication.AdminName);

            var (response, body) = await HtmlForms.GetAsync(admin, Page);

            OkPage(response, body);
            body.Should().Contain("fa-hashtag").And.Contain("fa-square-check").And.Contain("fa-font")
                .And.Contain("Delete the field ShoeSize? 1 users have a value for it, their values are deleted too.")
                .And.Contain("Delete the field Nickname? No user has a value for it.");

            // the edit dialog, the add dialog
            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}/Edit?id={nickname}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            body.Should().Contain("value=\"Nickname\"");

            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}/Edit?id=99999");

            response.StatusCode.Should().Be(HttpStatusCode.OK, "an unknown field is a new one");
            body.Should().NotContain("value=\"Nickname\"");

            // deleted with the values, an unknown one
            var form = await AntiforgeryAsync(admin, Page);

            foreach (var id in new[] { shoeSize, 99999 })
            {
                using var deleted = await admin.PostAsync($"{Page}/Delete?id={id}", new FormUrlEncodedContent(form));

                deleted.StatusCode.Should().Be(HttpStatusCode.OK, $"{id}");
            }

            this.Scalar($"select count(*) from yaf_ProfileDefinition where ProfileDefinitionID = {shoeSize}").Should().Be(0, "the field is deleted");
            this.Scalar($"select count(*) from yaf_ProfileCustom where ProfileDefinitionID = {shoeSize}").Should().Be(0, "the values are deleted");
            this.Scalar($"select count(*) from yaf_ProfileDefinition where ProfileDefinitionID = {newsletter}").Should().Be(1);
        }
        finally
        {
            this.Scalar(
                $"delete from yaf_ProfileCustom where ProfileDefinitionID in ({shoeSize}, {newsletter}, {nickname}); delete from yaf_ProfileDefinition where ProfileDefinitionID in ({shoeSize}, {newsletter}, {nickname}); select 1");
        }
    }
}
