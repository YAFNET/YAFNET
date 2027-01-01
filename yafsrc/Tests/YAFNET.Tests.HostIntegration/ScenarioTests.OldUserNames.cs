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
/// Accounts with a name the forum does not allow anymore (e.g. of an upgraded forum, or after the setting was changed).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Account_With_An_Old_Name_Can_Be_Changed()
    {
        var userId = await this.RegisterAsync("OldUserName");

        this.Scalar("update yaf_AspNetUsers set UserName = 'Müller & Söhne', LoweredUserName = 'müller & söhne' where UserName = 'OldUserName'; select 1");
        this.Scalar($"update yaf_User set Name = 'Müller & Söhne', DisplayName = 'Müller & Söhne' where UserID = {userId}; select 1");

        object Account(string column) => this.Value($"select a.{column} from yaf_AspNetUsers a join yaf_User u on u.ProviderUserKey = a.Id where u.UserID = {userId}");

        using (var admin = await this.OpenEditUserAsync(userId))
        {
            // the profile was not saved, with the notification that it was
            await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersProfile?userId={userId}",
                "Save",
                new Dictionary<string, string> { ["Input.City"] = "Passau" });

            Account("Profile_City").Should().Be("Passau");

            await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersChangePass?userId={userId}",
                "ChangePassword",
                new Dictionary<string, string> { ["Input.NewPassword"] = "Old-Name-1234", ["Input.NewPasswordConfirm"] = "Old-Name-1234" });
        }

        // the wrong passwords are counted
        using var browser = this.Host.CreateBrowser();

        Dictionary<string, string> Login(string password) => new() { ["Input.UserName"] = "Müller & Söhne", ["Input.Password"] = password };

        await HtmlForms.SubmitAsync(browser, "/Account/Login", values: Login("wrong"));
        Account("AccessFailedCount").ToString().Should().Be("1");

        // the new password
        await HtmlForms.SubmitAsync(browser, "/Account/Login", values: Login("Old-Name-1234"));
        Account("AccessFailedCount").ToString().Should().Be("0");
        (await browser.GetStringAsync("/")).Should().Contain("userDropdown");
    }
}
