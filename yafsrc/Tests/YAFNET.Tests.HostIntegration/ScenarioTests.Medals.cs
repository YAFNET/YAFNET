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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A medal created in the admin, awarded to a user and a role with the dialogs and taken back.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Awards_A_Medal_To_A_User_And_A_Role()
    {
        var userId = await this.RegisterAsync("Decorated");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // an image of the list (the first option is the placeholder, its value is its text)
        var (_, editPage) = await HtmlForms.GetAsync(admin, "/Admin/EditMedal");

        var image = (await new HtmlParser().ParseDocumentAsync(editPage))
            .QuerySelectorAll("select[name='Input.MedalImage'] option")
            .First(o => !string.IsNullOrEmpty(o.GetAttribute("data-image")))
            .GetAttribute("value");

        // a name and an image are needed
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditMedal",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = " ", ["Input.MedalImage"] = image });

        OkPage(response, body);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditMedal",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "No image", ["Input.MedalImage"] = string.Empty });

        OkPage(response, body);

        this.Scalar("select count(*) from yaf_Medal where Name in (' ', '', 'No image')").Should().Be(0, "no medal is saved");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditMedal",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Helpful",
                ["Input.Description"] = "For helpful answers",
                ["Input.Category"] = "Community",
                ["Input.MedalImage"] = image
            });

        OkPage(response, body);

        var medalId = this.Scalar("select MedalID from yaf_Medal where Name = 'Helpful'");

        medalId.Should().BeGreaterThan(0, Shorten(body));

        // the dialogs send JSON
        (response, body) = await HtmlForms.SubmitDialogAsync(
            admin,
            $"/Admin/EditMedal/AddUser?medalId={medalId}",
            new Dictionary<string, string>
            {
                ["UserID"] = userId.ToString(), ["UserMessage"] = "Thank you", ["UserSortOrder"] = "1"
            });

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        this.Scalar($"select count(*) from yaf_UserMedal where MedalID = {medalId} and UserID = {userId}")
            .Should().Be(1, $"the user has the medal: {body}");

        var groupId = this.Scalar("select GroupID from yaf_Group where Name = 'Registered Users' and BoardID = 1");

        (response, body) = await HtmlForms.SubmitDialogAsync(
            admin,
            $"/Admin/EditMedal/AddGroup?medalId={medalId}",
            new Dictionary<string, string>
            {
                ["GroupId"] = groupId.ToString(), ["GroupMessage"] = "For all members", ["GroupSortOrder"] = "1"
            });

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        this.Scalar($"select count(*) from yaf_GroupMedal where MedalID = {medalId} and GroupID = {groupId}")
            .Should().Be(1, $"the role has the medal: {body}");

        // the profile shows the medal
        var (profile, profileBody) = await HtmlForms.GetAsync(admin, $"/UserProfile/{userId}/decorated");

        OkPage(profile, profileBody);

        profileBody.Should().Contain("Helpful");

        // the edit dialogs show the award, an unknown award or medal is not found
        foreach (var (url, text) in new[]
                 {
                     ($"/Admin/EditMedal/EditUser?userId={userId}&medalId={medalId}", "Thank you"),
                     ($"/Admin/EditMedal/EditGroup?groupId={groupId}&medalId={medalId}", "For all members")
                 })
        {
            using var dialog = await admin.GetAsync(url);

            dialog.StatusCode.Should().Be(HttpStatusCode.OK, url);
            (await dialog.Content.ReadAsStringAsync()).Should().Contain(text, url);
        }

        foreach (var url in new[]
                 {
                     $"/Admin/EditMedal/EditUser?userId={userId}&medalId=99999",
                     $"/Admin/EditMedal/EditGroup?groupId={groupId}&medalId=99999",
                     "/Admin/EditMedal/AddUser?medalId=99999"
                 })
        {
            using var dialog = await admin.GetAsync(url);

            // a medal that is not of this board is denied
            dialog.StatusCode.Should().Be(HttpStatusCode.Found, url);
            dialog.Headers.Location!.OriginalString.Should().StartWith("/Info", url);
        }

        var adminId = this.UserId(HostApplication.AdminName);
        var otherGroup = this.Scalar($"select min(GroupID) from yaf_Group where BoardID = 1 and GroupID <> {groupId}");

        foreach (var url in new[]
                 {
                     $"/Admin/EditMedal/EditUser?userId={adminId}&medalId={medalId}",
                     $"/Admin/EditMedal/EditGroup?groupId={otherGroup}&medalId={medalId}"
                 })
        {
            using var dialog = await admin.GetAsync(url);

            // an award that does not exist is not found (the error page of the forum answers)
            dialog.StatusCode.Should().Be(HttpStatusCode.NotFound, url);
        }

        // taken back
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditMedal?medalId={medalId}",
            "RemoveUser",
            button: b => b.GetAttribute("formaction")?.Contains($"id={userId}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_UserMedal where MedalID = {medalId}").Should().Be(0, Shorten(body));

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditMedal?medalId={medalId}",
            "RemoveGroup",
            button: b => b.GetAttribute("formaction")?.Contains($"id={groupId}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_GroupMedal where MedalID = {medalId}").Should().Be(0, Shorten(body));

        // deleted with its awards
        this.Scalar($"insert into yaf_UserMedal (MedalID, UserID, Hide, SortOrder, DateAwarded) values ({medalId}, {userId}, 0, 1, CURRENT_TIMESTAMP); select 1");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Medals",
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"medalId={medalId}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Medal where MedalID = {medalId}").Should().Be(0, Shorten(body));
        this.Scalar($"select count(*) from yaf_UserMedal where MedalID = {medalId}").Should().Be(0, "the awards are deleted");
    }
}
