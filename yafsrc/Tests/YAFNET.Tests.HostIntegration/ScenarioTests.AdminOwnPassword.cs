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

using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;

/// <summary>
/// Admin > Edit User > Change password: the admin who changes the own password stays signed in (with the new
/// password), a post after the data of the editor expired goes back to the editor of the user.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Changes_The_Own_Password_And_Expired_Editor()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");
        var page = $"/Admin/EditUser/UsersChangePass?userId={adminId}";
        const string NewPassword = "Other-Passw0rd!";

        async Task ChangeAsync(string password)
        {
            // the tabs edit the user that the editor loaded
            using (await admin.GetAsync($"/Admin/EditUser/{adminId}"))
            {
            }

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                page,
                "ChangePassword",
                new Dictionary<string, string>
                {
                    ["Input.NewPassword"] = password, ["Input.NewPasswordConfirm"] = password, ["Input.EmailNotify"] = "false"
                });

            OkPage(response, body);
        }

        try
        {
            await ChangeAsync(NewPassword);

            (await this.WhoAmIAsync(admin)).Should().Be(HostApplication.AdminName, "the admin stays signed in");
        }
        finally
        {
            await ChangeAsync(HostApplication.Password);
        }

        (await this.WhoAmIAsync(admin)).Should().Be(HostApplication.AdminName);

        // the data of the editor expired
        using (await admin.GetAsync($"/Admin/EditUser/{adminId}"))
        {
        }

        var form = await AntiforgeryAsync(admin, page);

        form["Input.UserId"] = adminId.ToString();
        form["Input.NewPassword"] = NewPassword;
        form["Input.NewPasswordConfirm"] = NewPassword;

        this.Host.App.Services.GetRequiredService<IDataCache>()
            .Remove(string.Format(Constants.Cache.EditUser, $"{adminId}-{adminId}"));

        using var content = new FormUrlEncodedContent(form);
        using var expired = await admin.PostAsync($"{page}&handler=ChangePassword", content);

        expired.StatusCode.Should().Be(HttpStatusCode.Redirect);
        expired.Headers.Location!.OriginalString.Should().BeEquivalentTo($"/Admin/EditUser/{adminId}", "back to the editor (a save opens the tab)");

        using var check = this.Host.CreateBrowser();

        await this.LoginBodyAsync(check, HostApplication.AdminName, HostApplication.Password);

        (await this.WhoAmIAsync(check)).Should().Be(HostApplication.AdminName, "the password is unchanged");
    }
}
