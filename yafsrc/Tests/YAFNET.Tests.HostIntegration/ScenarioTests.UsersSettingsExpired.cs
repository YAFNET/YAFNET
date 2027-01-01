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

using System.Net;


using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit User > Settings without the opened editor (the cached user expired) goes back to the editor, a user
/// that was deleted in the meantime is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_User_Settings_After_The_Editor_Expired()
    {
        HostDatabase.RequiresSqlite("the test changes the id of the user, the others have the foreign keys");

        var userId = await this.RegisterAsync("SettingsExpired");
        var page = $"/Admin/EditUser/UsersSettings?userId={userId}";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the tab without the editor
        using (var tab = await admin.GetAsync(page))
        {
            tab.StatusCode.Should().Be(HttpStatusCode.OK, "the tab checks the access itself");
        }

        // saved without the editor (the changes were lost when the cached user of the editor had expired)
        this.Scalar($"update yaf_User set Activity = 1 where UserID = {userId}; select 1");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            page,
            "Save",
            new Dictionary<string, string> { ["Input.Activity"] = "false" });

        OkPage(response, body);

        this.Scalar($"select Activity from yaf_User where UserID = {userId}").Should().Be(0, "the changes are saved");

        // deleted in the meantime
        var form = await AntiforgeryAsync(admin, page);

        form["Input.UserId"] = userId.ToString();

        this.Scalar($"update yaf_User set UserID = UserID + 100000 where UserID = {userId}; select 1");

        try
        {
            using var deleted = await admin.PostAsync($"{page}&handler=Save", new FormUrlEncodedContent(form));

            deleted.StatusCode.Should().Be(HttpStatusCode.Redirect);
            deleted.Headers.Location!.OriginalString.Should().BeEquivalentTo(
                $"/Admin/EditUser/{userId}",
                "the editor shows that the user does not exist");
        }
        finally
        {
            this.Scalar($"update yaf_User set UserID = UserID - 100000 where UserID = {userId + 100000}; select 1");
        }
    }
}
