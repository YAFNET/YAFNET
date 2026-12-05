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
/// Profile > Delete Account: a wrong password is refused, the account is suspended for 30 days (logged), deleted
/// (the posts of the user are deleted, the user is marked deleted and not approved); the host admin can't use the page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Suspends_Or_Deletes_The_Own_Account()
    {
        var pauserId = await this.RegisterAsync("Pauser");
        var leaverId = await this.RegisterAsync("Leaver");
        var messageId = await this.PostTopicAsync("Leaver", "Topic of a leaver", "Goodbye");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the host admin
        var (response, _) = await HtmlForms.GetAsync(admin, "/Profile/DeleteAccount");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the host admin can't delete the account");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LogUserSuspendedUnsuspended"] = "true" });

        try
        {
            // a wrong password, suspended
            using (var pauser = await this.SignInAsync("Pauser"))
            {
                var (refused, body) = await HtmlForms.SubmitAsync(
                    pauser,
                    "/Profile/DeleteAccount",
                    values: new Dictionary<string, string> { ["Option"] = "suspend", ["CurrentPassword"] = "Wrong-Password-1" });

                OkPage(refused, body);
                body.Should().Contain("The password you entered is not correct.");
                (await this.WhoAmIAsync(pauser)).Should().Be("Pauser");

                (response, body) = await HtmlForms.SubmitAsync(
                    pauser,
                    "/Profile/DeleteAccount",
                    values: new Dictionary<string, string> { ["Option"] = "suspend", ["CurrentPassword"] = HostApplication.Password });

                OkPage(response, body);
                (await this.WhoAmIAsync(pauser)).Should().BeNull("the user is signed out");
            }

            this.Scalar($"select count(*) from yaf_User where UserID = {pauserId} and Suspended is not null").Should().Be(1, "the account is suspended");
            this.Scalar("select count(*) from yaf_EventLog where Description like '%Pauser Suspended his own account until%'")
                .Should().Be(1, "the suspension is logged");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LogUserSuspendedUnsuspended"] = "false" });
        }

        // deleted
        using (var leaver = await this.SignInAsync("Leaver"))
        {
            var (deleted, body) = await HtmlForms.SubmitAsync(
                leaver,
                "/Profile/DeleteAccount",
                values: new Dictionary<string, string> { ["Option"] = "delete", ["CurrentPassword"] = HostApplication.Password });

            OkPage(deleted, body);
        }

        this.Scalar($"select count(*) from yaf_Message where MessageID = {messageId} and (Flags & 8) = 0").Should().Be(0, "the posts are deleted");
        this.Scalar($"select (Flags & 2) from yaf_User where UserID = {leaverId}").Should().Be(0, "the user is not approved");
        this.Scalar("select count(*) from yaf_AspNetUsers where UserName = 'Leaver' and IsApproved = 1").Should().Be(0);
    }
}
