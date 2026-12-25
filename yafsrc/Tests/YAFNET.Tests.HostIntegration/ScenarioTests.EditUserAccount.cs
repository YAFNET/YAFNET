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
/// Admin > Edit User > Change Password (an empty and a different confirmation, a password the rules refuse, a new
/// password with and without the notification mail) and Suspend (an admin and the guest are not suspended, a
/// suspension in days and in minutes and its end are logged).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Changes_Passwords_With_Checks()
    {
        var userId = await this.RegisterAsync("NewPassword");

        async Task<string> ChangeAsync(string password, string confirm, bool notify = false)
        {
            using var admin = await this.OpenEditUserAsync(userId);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersChangePass?userId={userId}",
                "ChangePassword",
                new Dictionary<string, string>
                {
                    ["Input.NewPassword"] = password,
                    ["Input.NewPasswordConfirm"] = confirm,
                    ["Input.EmailNotify"] = notify ? "true" : "false"
                });

            OkPage(response, body);

            return body;
        }

        (await ChangeAsync(string.Empty, string.Empty)).Should().Contain("Confirmation password does not match");
        (await ChangeAsync("New-Password-1", "Other-Password-1")).Should().Contain("Confirmation password does not match");
        (await ChangeAsync("short", "short")).Should().NotContain("User Password Changed", "the rules of the passwords refuse it");

        (await ChangeAsync("New-Password-1", "New-Password-1")).Should().Contain("User Password Changed");

        using (var browser = this.Host.CreateBrowser())
        {
            await this.LoginBodyAsync(browser, "NewPassword", "New-Password-1");

            (await this.WhoAmIAsync(browser)).Should().Be("NewPassword", "the user signs in with the new password");
        }

        (await ChangeAsync("Mailed-Password-2", "Mailed-Password-2", true)).Should().Contain("Notification Email Sent.");

        this.Mails.Sent.Should().Contain(
            m => m.To.Mailboxes.Any(a => a.Address == "newpassword@example.com") && m.TextBody.Contains("Mailed-Password-2"),
            "the user gets the new password");
    }

    [Test]
    public async Task Suspension_Without_A_Suspender_Can_Be_Removed()
    {
        var userId = await this.RegisterAsync("KillSuspended");
        var page = $"/Admin/EditUser/UsersSuspend?userId={userId}";

        // "Kill User" with "suspend" saved no suspender
        using (var admin = await this.OpenEditUserAsync(userId))
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersKill?userId={userId}",
                "Kill",
                new Dictionary<string, string> { ["Input.SuspendOrDelete"] = "suspend" });

            OkPage(response, body);
        }

        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().NotBeOfType<DBNull>();
        this.Scalar($"select SuspendedBy from yaf_User where UserID = {userId}").Should().BePositive("the admin suspended the user");

        // the suspender was deleted
        this.Scalar($"update yaf_User set SuspendedBy = 987654 where UserID = {userId}; select 1");

        using (var admin = await this.OpenEditUserAsync(userId))
        {
            var (response, body) = await HtmlForms.SubmitAsync(admin, page, "RemoveSuspension");

            OkPage(response, body);
        }

        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>("the suspension is removed");
    }

    [Test]
    public async Task Admin_Suspends_A_User_In_Days_And_Minutes()
    {
        var userId = await this.RegisterAsync("Suspendable");
        var otherAdminId = await this.RegisterAsync("SuspendAdmin");

        this.Scalar($"insert into yaf_UserGroup (UserID, GroupID) values ({otherAdminId}, {this.AdministratorsGroupId()}); select 1");

        var guestId = (int)this.Scalar("select min(UserID) from yaf_User where BoardID = 1 and (Flags & 4) = 4");

        async Task<string> SuspendAsync(int id, string handler, string count = "2", string unit = "1")
        {
            using var admin = await this.OpenEditUserAsync(id);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersSuspend?userId={id}",
                handler,
                new Dictionary<string, string>
                {
                    ["Input.SuspendCount"] = count, ["Input.SuspendUnit"] = unit, ["Input.SuspendedReason"] = "Test"
                });

            OkPage(response, body);

            return body;
        }

        DateTime Suspended(int id) => Convert.ToDateTime(this.Value($"select Suspended from yaf_User where UserID = {id}")).ToUniversalTime();

        // an admin, the guest
        await SuspendAsync(otherAdminId, "Suspend");
        await SuspendAsync(guestId, "Suspend");

        this.Value($"select Suspended from yaf_User where UserID in ({otherAdminId}, {guestId}) and Suspended is not null").Should().BeNull();

        using var host = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(host, new Dictionary<string, string> { ["Input.LogUserSuspendedUnsuspended"] = "true" });

        try
        {
            await SuspendAsync(userId, "Suspend", "2", "1");

            Suspended(userId).Should().BeCloseTo(DateTime.UtcNow.AddDays(2), TimeSpan.FromMinutes(5), "two days");

            await SuspendAsync(userId, "Suspend", "30", "3");

            Suspended(userId).Should().BeCloseTo(DateTime.UtcNow.AddMinutes(30), TimeSpan.FromMinutes(5), "30 minutes");

            await SuspendAsync(userId, "RemoveSuspension");

            this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>("the suspension ends");

            this.Scalar("select count(*) from yaf_EventLog where Description like '%User Suspendable was suspended by%'").Should().Be(2);
            this.Scalar("select count(*) from yaf_EventLog where Description like '%User Suspendable was un-suspended by%'").Should().Be(1);
        }
        finally
        {
            await this.HostSettingsAsync(host, new Dictionary<string, string> { ["Input.LogUserSuspendedUnsuspended"] = "false" });
        }
    }
}
