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
/// Admin > Edit User > Info: a locked out user is unlocked, a user that is not approved is approved (only the user
/// that is edited), a rank of another board is not saved.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Unlocks_And_Approves_A_User()
    {
        var userId = await this.RegisterAsync("LockedOut");
        var otherId = await this.RegisterAsync("NotEdited");

        this.Scalar(
            $"""
             update yaf_AspNetUsers set AccessFailedCount = 5, LockoutEndDateUtc = '2099-01-01 00:00:00', IsApproved = 0 where UserName in ('LockedOut', 'NotEdited');
             update yaf_User set Flags = Flags & ~2 where UserID in ({userId}, {otherId});
             select 1
             """);

        const string Approved = "select Flags & 2 from yaf_User where UserID = ";
        var rank = this.Scalar($"select RankID from yaf_User where UserID = {userId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var tab = $"/Admin/EditUser/UsersInfo?userId={userId}";

        await this.OpenEditUserAsync(userId, admin);

        var (response, body) = await HtmlForms.GetAsync(admin, tab);

        OkPage(response, body);
        body.Should().Contain("fa-lock").And.Contain("handler=ApproveUser");

        // unlocked, approved
        (response, body) = await HtmlForms.SubmitAsync(admin, tab, "UnlockUser");

        OkPage(response, body);
        this.Scalar("select AccessFailedCount from yaf_AspNetUsers where UserName = 'LockedOut' and LockoutEndDateUtc is null")
            .Should().Be(0, "the user is unlocked");

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await HtmlForms.SubmitAsync(admin, tab, "ApproveUser");

        OkPage(response, body);
        this.Scalar($"{Approved}{userId}").Should().Be(2, "the user is approved");

        // only the user that is edited
        var form = await AntiforgeryAsync(admin, tab);

        foreach (var handler in new[] { "ApproveUser", "UnlockUser" })
        {
            using var post = await admin.PostAsync($"/Admin/EditUser/UsersInfo?handler={handler}&id={otherId}", new FormUrlEncodedContent(form));

            post.StatusCode.Should().Be(HttpStatusCode.Redirect, handler);
            post.Headers.Location!.ToString().Should().Contain("Admin/Users", handler);
        }

        this.Scalar($"{Approved}{otherId}").Should().Be(0, "the other user is not approved");
        this.Scalar("select AccessFailedCount from yaf_AspNetUsers where UserName = 'NotEdited'").Should().Be(5, "the other user is not unlocked");

        // a rank that is not one of the board
        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await HtmlForms.SubmitAsync(admin, tab, "Save", new Dictionary<string, string> { ["Input.RankID"] = "99999" });

        OkPage(response, body);
        this.Scalar($"select RankID from yaf_User where UserID = {userId}").Should().Be(rank, "the unknown rank is not saved");
    }
}
