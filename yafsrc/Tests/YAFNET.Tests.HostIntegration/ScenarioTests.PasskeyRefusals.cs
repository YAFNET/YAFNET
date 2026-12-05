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
/// The sign-in with the passkey of a member that is not approved, locked out or deleted is refused like the sign-in
/// with the password.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Passkey_Sign_In_Of_A_Member_That_Can_Not_Sign_In_Is_Refused()
    {
        var userId = await this.RegisterAsync("PasskeyRefused");

        var authenticator = new SoftwareAuthenticator();

        using (var member = await this.SignInAsync("PasskeyRefused"))
        {
            var options = await PostOptionsAsync(member, "/Profile/EditSettings", "/Profile/EditSettings/PasskeyOptions");
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditSettings",
                form: "#PasskeyAddForm",
                values: new Dictionary<string, string>
                {
                    ["PasskeyCredential"] = authenticator.Create(options),
                    ["PasskeyName"] = "Phone",
                    ["CurrentPassword"] = HostApplication.Password
                });

            OkPage(response, body);
            body.Should().Contain("The passkey was added.", HtmlForms.PageMessages(body));
        }

        async Task<string> PasskeySignInAsync()
        {
            using var visitor = this.Host.CreateBrowser();

            var options = await PostOptionsAsync(visitor, "/Account/Login", "/Account/Login?handler=PasskeyOptions");
            var (response, body) = await HtmlForms.SubmitAsync(
                visitor,
                "/Account/Login",
                form: "#PasskeyForm",
                values: new Dictionary<string, string> { ["passkeyCredential"] = authenticator.Get(options) });

            OkPage(response, body);

            (await this.WhoAmIAsync(visitor)).Should().BeNull("the member is not signed in");

            return body;
        }

        try
        {
            this.Scalar("update yaf_AspNetUsers set IsApproved = 0 where UserName = 'PasskeyRefused'; select 1");

            (await PasskeySignInAsync()).Should().Contain("Your account is not approved yet");

            this.Scalar(
                "update yaf_AspNetUsers set IsApproved = 1, LockoutEndDateUtc = '2099-01-01 00:00:00' where UserName = 'PasskeyRefused'; select 1");

            (await PasskeySignInAsync()).Should().Contain("You have been locked out");

            this.Scalar(
                $"""
                 update yaf_AspNetUsers set LockoutEndDateUtc = null where UserName = 'PasskeyRefused';
                 update yaf_User set Flags = Flags | 32 where UserID = {userId};
                 select 1
                 """);

            (await PasskeySignInAsync()).Should().Contain("The sign-in with the passkey failed.", "a deleted member does not sign in");
        }
        finally
        {
            this.Scalar(
                $"""
                 update yaf_AspNetUsers set IsApproved = 1, LockoutEndDateUtc = null where UserName = 'PasskeyRefused';
                 update yaf_User set Flags = Flags & ~32 where UserID = {userId};
                 delete from yaf_AspNetUserPasskeys where UserId = (select Id from yaf_AspNetUsers where UserName = 'PasskeyRefused');
                 select 1
                 """);
        }
    }
}
