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
/// Moderate > Forums: the access of a user to the forum is added (a dialog without a user is refused), edited and
/// removed; a move without a forum or with a pointer without days is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Gives_A_User_Access_To_A_Forum()
    {
        var userId = await this.RegisterAsync("ForumGuest");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var maskId = this.Scalar("select min(AccessMaskID) from yaf_AccessMask where BoardID = 1");
        var page = $"/Moderate/Forums/{forumId}";
        var access = $"select count(*) from yaf_UserForum where UserID = {userId} and ForumID = {forumId}";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // without a user, with a user
        var (response, body) = await HtmlForms.SubmitDialogAsync(
            admin,
            $"{page}/AddUser",
            new Dictionary<string, string> { ["UserID"] = "0", ["AccessMaskID"] = maskId.ToString() });

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain("Please specify a valid user!");

        (response, body) = await HtmlForms.SubmitDialogAsync(
            admin,
            $"{page}/AddUser",
            new Dictionary<string, string> { ["UserID"] = userId.ToString(), ["AccessMaskID"] = maskId.ToString() });

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        this.Scalar(access).Should().Be(1, $"the user has access: {body}");

        // the dialog of the user, of an unknown user
        using (var dialog = await admin.GetAsync($"{page}/EditUser?userId={userId}"))
        {
            dialog.StatusCode.Should().Be(HttpStatusCode.OK);
            (await dialog.Content.ReadAsStringAsync()).Should().Contain("ForumGuest");
        }

        using (var unknown = await admin.GetAsync($"{page}/EditUser?userId=99999"))
        {
            unknown.StatusCode.Should().NotBe(HttpStatusCode.OK, "the user has no access to the forum");
        }

        // removed
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            page,
            "RemoveUser",
            button: b => b.GetAttribute("formaction")?.Contains($"id={userId}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar(access).Should().Be(0, "the access is removed");

        // a move without a forum, a pointer without days
        var form = await AntiforgeryAsync(admin, page);

        async Task<string> MoveAsync(Dictionary<string, string> values)
        {
            var move = new Dictionary<string, string>(form);

            foreach (var (key, value) in values)
            {
                move[key] = value;
            }

            using var moved = await admin.PostAsync($"{page}/Move", new FormUrlEncodedContent(move));

            moved.StatusCode.Should().Be(HttpStatusCode.OK);

            return await moved.Content.ReadAsStringAsync();
        }

        (await MoveAsync(new Dictionary<string, string> { ["Input.ForumListSelected"] = "0" }))
            .Should().Contain("Topics can only be moved to a Forum");
        (await MoveAsync(new Dictionary<string, string> { ["Input.ForumListSelected"] = forumId.ToString(), ["Input.LeavePointer"] = "true", ["Input.LinkDays"] = "0" }))
            .Should().Contain("You should enter a positive integer value for the link");
    }
}
