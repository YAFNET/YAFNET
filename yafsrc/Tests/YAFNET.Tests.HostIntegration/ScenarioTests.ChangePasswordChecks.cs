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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Change password: a form without the new password, a confirmation that does not match and a wrong current password
/// change nothing.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Change_Password_Checks()
    {
        const string Page = "/Profile/ChangePassword";

        await this.RegisterAsync("PasswordChecks");

        using var member = await this.SignInAsync("PasswordChecks");

        var hash = this.Value("select PasswordHash from yaf_AspNetUsers where UserName = 'PasswordChecks'");

        async Task<string> ChangeAsync(string current, string password, string confirm)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                Page,
                values: new Dictionary<string, string>
                {
                    ["Input.Password"] = current,
                    ["Input.NewPassword"] = password,
                    ["Input.ConfirmNewPassword"] = confirm
                });

            OkPage(response, body);

            return body;
        }

        // without the new password
        await ChangeAsync(HostApplication.Password, string.Empty, string.Empty);

        (await ChangeAsync(HostApplication.Password, "NewPassword1!", "OtherPassword1!"))
            .Should().Contain("Password and Confirm Password do not match!");

        (await ChangeAsync("WrongPassword1!", "NewPassword1!", "NewPassword1!"))
            .Should().Contain("Incorrect password");

        this.Value("select PasswordHash from yaf_AspNetUsers where UserName = 'PasswordChecks'")
            .Should().Be(hash, "the password is not changed");
    }
}
