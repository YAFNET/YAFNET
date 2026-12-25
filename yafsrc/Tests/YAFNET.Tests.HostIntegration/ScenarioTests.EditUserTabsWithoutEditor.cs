/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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
    public async Task Edit_User_Tabs_Need_The_Opened_Editor()
    {
        var userId = await this.RegisterAsync("TabsWithoutEditor");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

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
                // (the lists of the attachments and of the roles are shown without the editor)
                page.StatusCode.Should().BeOneOf([HttpStatusCode.OK, HttpStatusCode.Redirect], tab);
                page.Headers.Location?.OriginalString.Should().BeEquivalentTo(editor, $"{tab} needs the editor");
            }

            foreach (var handler in handlers)
            {
                using var content = new FormUrlEncodedContent(form);
                using var response = await admin.PostAsync($"/Admin/EditUser/{tab}?handler={handler}&userId={userId}&id={userId}", content);

                // back to the editor (the preview of the signature with its tab) or to the list of the users
                var location = response.Headers.Location?.OriginalString.ToLowerInvariant() ?? string.Empty;

                (location == "/admin/users" || location.StartsWith(editor.ToLowerInvariant(), StringComparison.Ordinal))
                    .Should().BeTrue($"{tab} {handler} needs the editor ({location})");
            }
        }

        // nothing was changed
        this.Scalar($"select count(*) from yaf_User where UserID = {userId}").Should().Be(1, "the user was not deleted");
        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>("the user was not suspended");
        this.Scalar($"select Points from yaf_User where UserID = {userId}").Should().Be(1, "the points were not changed");
    }
}
