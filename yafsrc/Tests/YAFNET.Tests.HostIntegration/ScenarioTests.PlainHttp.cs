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
/// A forum that is opened with http (without a certificate, e.g. in a local network): a browser refuses a secure
/// cookie there, without the session cookie the messages after a redirect were lost.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("http", false)]
    [TestCase("https", true)]
    public async Task The_Session_Works_With_And_Without_Https(string scheme, bool secure)
    {
        var name = $"PlainMember{scheme}";
        var userId = await this.RegisterAsync(name);

        using var admin = this.Host.CreateBrowser();

        admin.BaseAddress = new Uri($"{scheme}://localhost/");

        var (visit, visitBody) = await HtmlForms.GetAsync(admin, "/");

        OkPage(visit, visitBody);

        var cookie = visit.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(".YAFNET.Session="));

        using (var login = await admin.PostAsync($"/host/login?name={HostApplication.AdminName}", null))
        {
            login.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // the tabs edit the user that the editor loaded
        using (await admin.GetAsync($"/Admin/EditUser/{userId}"))
        {
        }

        async Task<string> ChangeAsync(string password, string confirm)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersChangePass?userId={userId}",
                "ChangePassword",
                new Dictionary<string, string>
                {
                    ["Input.NewPassword"] = password, ["Input.NewPasswordConfirm"] = confirm, ["Input.EmailNotify"] = "false"
                });

            OkPage(response, body);

            return body;
        }

        var refused = await ChangeAsync("New-Password-1", "Other-Password-1");
        var changed = await ChangeAsync("New-Password-1", "New-Password-1");

        using var member = this.Host.CreateBrowser();

        await this.LoginBodyAsync(member, name, "New-Password-1");

        (await this.WhoAmIAsync(member)).Should().Be(name, "the user signs in with the new password");

        // the messages are shown on the page after the redirect
        refused.Should().Contain("Confirmation password does not match");
        changed.Should().Contain("User Password Changed");

        cookie.Contains("; secure", StringComparison.OrdinalIgnoreCase).Should().Be(secure, "only a page with https can set a secure cookie");
    }
}
