/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
namespace YAF.Tests.HostIntegration;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The tabs of Admin > Edit user need the opened editor (it checks the user and keeps it for the admin): every tab
/// and every button of a tab sent without it goes to the editor (or the users) and changes nothing.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Edit_User_Tabs_Refuse_A_Host_Admin_For_A_Board_Admin()
    {
        var userId = await this.RegisterAsync("TabsWithoutEditor");

        var boardAdminId = await this.RegisterAsync("TabsBoardAdmin");

        // an admin with the access to the users, and a host admin
        this.Scalar(
            $"""
             insert into yaf_UserGroup (UserID, GroupID) values ({boardAdminId}, {this.AdministratorsGroupId()});
             insert into yaf_AdminPageUserAccess (UserID, PageName) values ({boardAdminId}, 'Admin_EditUser');
             update yaf_User set Flags = Flags + 1 where UserID = {userId};
             select 1
             """);

        using var admin = await this.SignInAsync("TabsBoardAdmin");

        var editor = $"/Admin/EditUser/{userId}";

        var tabs = new Dictionary<string, string[]>
                   {
                       ["UsersAttachments"] = ["DeleteSelected"],
                       ["UsersAvatar"] = ["DeleteAvatar", "Gallery", "UploadUpdate"],
                       ["UsersChangePass"] = ["ChangePassword"],
                       ["UsersGroups"] = ["Save"],
                       ["UsersInfo"] = ["Save", "ApproveUser", "UnlockUser"],
                       ["UsersKill"] = ["Kill"],
                       ["UsersPoints"] = ["AddPoints", "RemovePoints", "SetUserPoints"],
                       ["UsersProfile"] = ["Save", "GetLocation"],
                       ["UsersSettings"] = ["Save"],
                       ["UsersSignature"] = ["Preview", "Save"],
                       ["UsersSuspend"] = ["RemoveSuspension", "Suspend"]
                   };

        var form = await AntiforgeryAsync(admin, "/Admin/Admin");

        form["Input.UserId"] = userId.ToString();

        foreach (var (tab, handlers) in tabs)
        {
            using (var page = await admin.GetAsync($"/Admin/EditUser/{tab}?userId={userId}"))
            {
                // (the list of the roles is empty)
                page.StatusCode.Should().BeOneOf([HttpStatusCode.OK, HttpStatusCode.Redirect], tab);
                page.Headers.Location?.OriginalString.Should().BeEquivalentTo(editor, $"{tab} can't be used");
            }

            foreach (var handler in handlers)
            {
                using var content = new FormUrlEncodedContent(form);
                using var response = await admin.PostAsync($"/Admin/EditUser/{tab}?handler={handler}&userId={userId}&id={userId}", content);

                // back to the editor, which refuses the user, or to the list of the users
                var location = response.Headers.Location?.OriginalString.ToLowerInvariant() ?? string.Empty;

                (location == "/admin/users" || location == editor.ToLowerInvariant())
                    .Should().BeTrue($"{tab} {handler} is refused ({location})");
            }
        }

        // nothing was changed
        this.Scalar($"select count(*) from yaf_User where UserID = {userId}").Should().Be(1, "the user was not deleted");
        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>("the user was not suspended");
        this.Scalar($"select Points from yaf_User where UserID = {userId}").Should().Be(1, "the points were not changed");
    }
}
