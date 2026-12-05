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
/// Admin > Users: the own account, the guest and an admin are not deleted, a member is deleted (a second post of the
/// dialog lists the users again); the bulk suspension in hours and in minutes is logged when the host settings say so.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Deletes_Users_And_Suspends_In_Hours_And_Minutes()
    {
        var memberId = await this.RegisterAsync("DeleteMe");
        var otherAdminId = await this.RegisterAsync("OtherAdmin");
        var suspendedId = await this.RegisterAsync("ShortSuspended");

        this.Scalar($"insert into yaf_UserGroup (UserID, GroupID) values ({otherAdminId}, {this.AdministratorsGroupId()}); select 1");

        var adminId = this.UserId(HostApplication.AdminName);
        var guestId = this.Scalar("select min(UserID) from yaf_User where BoardID = 1 and (Flags & 4) = 4");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<string> DeleteAsync(long id)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Users",
                "Delete",
                new Dictionary<string, string> { ["id"] = id.ToString() });

            OkPage(response, body);

            return body;
        }

        const string Exists = "select count(*) from yaf_User where UserID = {0}";

        (await DeleteAsync(adminId)).Should().Contain("delete yourself.");
        (await DeleteAsync(guestId)).Should().Contain("delete the Guest.");
        (await DeleteAsync(otherAdminId)).Should().Contain("delete the Admin.");

        this.Scalar(string.Format(Exists, adminId)).Should().Be(1);
        this.Scalar(string.Format(Exists, guestId)).Should().Be(1);
        this.Scalar(string.Format(Exists, otherAdminId)).Should().Be(1, "an admin is not deleted");

        (await DeleteAsync(memberId)).Should().Contain("The user DeleteMe was deleted.");

        this.Scalar(string.Format(Exists, memberId)).Should().Be(0, "the member is deleted");

        // the dialog is sent again: the list
        (await DeleteAsync(memberId)).Should().NotContain("was deleted.");

        // the suspension in hours and in minutes, logged
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LogUserSuspendedUnsuspended"] = "true" });

        try
        {
            foreach (var (unit, minutes) in new[] { ("2", 120), ("3", 2) })
            {
                var (response, body) = await HtmlForms.SubmitAsync(
                    admin,
                    "/Admin/Users",
                    "BulkSuspend",
                    new Dictionary<string, string>
                    {
                        ["SelectedUsers"] = suspendedId.ToString(), ["BulkSuspendCount"] = "2", ["BulkSuspendUnit"] = unit
                    });

                OkPage(response, body);

                var until = Convert.ToDateTime(this.Value($"select Suspended from yaf_User where UserID = {suspendedId}"));

                until.ToUniversalTime().Should().BeCloseTo(DateTime.UtcNow.AddMinutes(minutes), TimeSpan.FromMinutes(5), $"unit {unit}");
            }

            var (_, unsuspended) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Users",
                "BulkUnsuspend",
                new Dictionary<string, string> { ["SelectedUsers"] = suspendedId.ToString() });

            unsuspended.Should().NotBeNull();

            this.Scalar("select count(*) from yaf_EventLog where Description like '%User ShortSuspended was suspended by%'")
                .Should().Be(2, "both suspensions are logged");
            this.Scalar("select count(*) from yaf_EventLog where Description like '%User ShortSuspended was un-suspended by%'")
                .Should().Be(1, "the end of the suspension is logged");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LogUserSuspendedUnsuspended"] = "false" });
        }
    }
}
