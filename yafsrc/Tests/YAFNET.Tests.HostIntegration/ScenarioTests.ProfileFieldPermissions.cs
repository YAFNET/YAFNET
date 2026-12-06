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
/// The view permission of a custom profile field (edit dialog of Admin > Profile Definitions): everyone, the
/// registered users or only the administrators see the value in the profile and in the user info of the posts; the
/// member always sees the own value.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Custom_Profile_Field_Is_Shown_By_Its_View_Permission()
    {
        const string Page = "/Admin/ProfileDefinitions";
        const string Value = "SecretHobbyValue";

        var ownerId = await this.RegisterAsync("FieldShower");
        await this.RegisterAsync("FieldViewer");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the dialog saves a new field (default: everyone), an unknown permission is everyone
        var (response, body) = await HtmlForms.SubmitDialogAsync(
            admin,
            $"{Page}/Add",
            new Dictionary<string, string> { ["Name"] = "PermittedHobby", ["Length"] = "30", ["ShowInUserInfo"] = "true" });

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        var id = this.Scalar("select ProfileDefinitionID from yaf_ProfileDefinition where Name = 'PermittedHobby'");

        id.Should().BeGreaterThan(0, body);

        try
        {
            this.Scalar($"select ViewPermission from yaf_ProfileDefinition where ProfileDefinitionID = {id}").Should().Be(2);

            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}/Edit?id={id}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            body.Should().Contain("Visible to").And.Contain("Administrators only").And.Contain("Registered Users");

            async Task SavePermissionAsync(string permission)
            {
                var (saved, savedBody) = await HtmlForms.SubmitDialogAsync(
                    admin,
                    $"{Page}/Edit?id={id}",
                    new Dictionary<string, string> { ["ViewPermission"] = permission });

                saved.StatusCode.Should().Be(HttpStatusCode.OK, savedBody);
            }

            await SavePermissionAsync("7");

            this.Scalar($"select ViewPermission from yaf_ProfileDefinition where ProfileDefinitionID = {id}").Should().Be(2, "an unknown value is everyone");

            this.Scalar($"insert into yaf_ProfileCustom (UserID, ProfileDefinitionID, Value) values ({ownerId}, {id}, '{Value}'); select 1");

            var topicId = this.Scalar(
                $"select TopicID from yaf_Message where MessageID = {await this.PostTopicAsync("FieldShower", "Field permission topic", "A post with the user info")}");

            // the guests see the profiles of the members
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ProfileViewPermissions"] = "2" });

            using var guest = this.Host.CreateBrowser();
            using var viewer = await this.SignInAsync("FieldViewer");
            using var owner = await this.SignInAsync("FieldShower");

            var viewers = new[] { ("guest", guest), ("member", viewer), ("owner", owner), ("admin", admin) };

            async Task ExpectAsync(string permission, params string[] seenBy)
            {
                foreach (var (name, browser) in viewers)
                {
                    var (profile, profileBody) = await HtmlForms.GetAsync(browser, $"/UserProfile/{ownerId}/fieldshower");

                    OkPage(profile, profileBody);

                    var (posts, postsBody) = await HtmlForms.GetAsync(browser, $"/Posts/{topicId}/topic");

                    OkPage(posts, postsBody);
                    postsBody.Should().Contain("A post with the user info");

                    var seen = seenBy.Contains(name);

                    profileBody.Contains(Value).Should().Be(seen, $"the {name} {(seen ? "sees" : "does not see")} the value in the profile ({permission})");
                    postsBody.Contains(Value).Should().Be(seen, $"the {name} {(seen ? "sees" : "does not see")} the value in the post ({permission})");
                }
            }

            await ExpectAsync("everyone", "guest", "member", "owner", "admin");

            await SavePermissionAsync("1");
            await ExpectAsync("registered users", "member", "owner", "admin");

            await SavePermissionAsync("0");
            await ExpectAsync("administrators only", "owner", "admin");

            // the list shows the permission
            (response, body) = await HtmlForms.GetAsync(admin, Page);

            OkPage(response, body);
            body.Should().Contain("Administrators only");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ProfileViewPermissions"] = "1" });

            this.Scalar(
                $"delete from yaf_ProfileCustom where ProfileDefinitionID = {id}; delete from yaf_ProfileDefinition where ProfileDefinitionID = {id}; select 1");
        }
    }
}
