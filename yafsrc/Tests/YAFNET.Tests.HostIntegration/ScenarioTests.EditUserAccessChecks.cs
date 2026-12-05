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
/// Admin > Edit User: an unknown user is refused, the admin of a board can't edit the host admin (neither the editor
/// nor a tab of it).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Edit_User_Refuses_An_Unknown_User_And_The_Host_Admin_For_A_Board_Admin()
    {
        var boardAdminId = await this.RegisterAsync("EditorBoardAdmin");
        var hostAdminId = this.UserId(HostApplication.AdminName);

        // an admin with the access to the users
        this.Scalar(
            $"""
             insert into yaf_UserGroup (UserID, GroupID) values ({boardAdminId}, {this.AdministratorsGroupId()});
             insert into yaf_AdminPageUserAccess (UserID, PageName) values ({boardAdminId}, 'Admin_Users');
             insert into yaf_AdminPageUserAccess (UserID, PageName) values ({boardAdminId}, 'Admin_EditUser');
             select 1
             """);

        using (var admin = await this.SignInAsync(HostApplication.AdminName))
        {
            using var unknown = await admin.GetAsync("/Admin/EditUser/999999");

            unknown.StatusCode.Should().Be(HttpStatusCode.Redirect);
            unknown.Headers.Location!.OriginalString.Should().StartWith("/Info", "the user does not exist");
        }

        using var boardAdmin = await this.SignInAsync("EditorBoardAdmin");

        using (var editor = await boardAdmin.GetAsync($"/Admin/EditUser/{hostAdminId}"))
        {
            editor.StatusCode.Should().Be(HttpStatusCode.Redirect);
            editor.Headers.Location!.OriginalString.Should().Be("/Info/4", "the host admin is not edited by a board admin");
        }

        // another member can be edited
        using (var other = await boardAdmin.GetAsync($"/Admin/EditUser/{boardAdminId}"))
        {
            other.StatusCode.Should().Be(HttpStatusCode.OK, "the admin has the access to the users");
        }

        using (var tab = await boardAdmin.GetAsync($"/Admin/EditUser/UsersInfo?userId={hostAdminId}"))
        {
            tab.StatusCode.Should().Be(HttpStatusCode.Redirect);
            tab.Headers.Location!.OriginalString.Should().BeEquivalentTo(
                $"/Admin/EditUser/{hostAdminId}",
                "the tab needs the editor, which is denied");
        }
    }
}
