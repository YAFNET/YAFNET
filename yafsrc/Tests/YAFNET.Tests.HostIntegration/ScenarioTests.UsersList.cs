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

using System.Net;
using System.Xml.Linq;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Users: the filter of the join date (in hours and since the last visit), the export of the users as xml, the
/// lock of the inactive accounts, a bulk role without a role and the users that are skipped by the bulk actions.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Filters_Exports_And_Locks_Users()
    {
        var inactiveId = await this.RegisterAsync("LongGone");
        var activeId = await this.RegisterAsync("RecentVisitor");

        this.Scalar($"update yaf_User set LastVisit = '2020-01-01 10:00:00', Joined = '2020-01-01 10:00:00' where UserID = {inactiveId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Users";

        // the users that joined in the last hour, since the last visit (with the name: the list has pages)
        static string Row(int id) => $"name=\"SelectedUsers\" value=\"{id}\"";

        async Task<string> SearchAsync(string since, string name)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Search",
                new Dictionary<string, string> { ["Input.Since"] = since, ["Input.Name"] = name });

            OkPage(response, body);

            return body;
        }

        (await SearchAsync("-1", "RecentVisitor")).Should().Contain(Row(activeId), "the user joined now");
        (await SearchAsync("-1", "LongGone")).Should().NotContain(Row(inactiveId), "the user joined years ago");
        (await SearchAsync("9999", "LongGone")).Should().Contain(Row(inactiveId), "all users");
        (await SearchAsync("0", "LongGone")).Should().NotContain(Row(inactiveId), "the user joined before the last visit of the admin");

        // the export
        var form = await AntiforgeryAsync(admin, Page);

        using (var export = await admin.PostAsync($"{Page}?handler=ExportUsersXml", new FormUrlEncodedContent(form)))
        {
            export.StatusCode.Should().Be(HttpStatusCode.OK);
            export.Content.Headers.ContentType!.MediaType.Should().Be("application/xml");
            export.Content.Headers.ContentDisposition!.FileName.Should().Contain("YafUsersExport-");

            var xml = XDocument.Parse(await export.Content.ReadAsStringAsync());

            xml.Descendants("Name").Select(n => n.Value).Should().Contain(["LongGone", "RecentVisitor", HostApplication.AdminName]);
        }

        // a bulk role without a role, the users that are skipped
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "BulkAddRole",
            new Dictionary<string, string> { ["SelectedUsers"] = activeId.ToString(), ["BulkRole"] = "0" });

        OkPage(response, body);

        body.Should().Contain("Select a role.");

        var guestId = this.Scalar("select min(UserID) from yaf_User where BoardID = 1 and (Flags & 4) = 4");
        var adminId = this.UserId(HostApplication.AdminName);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "BulkApprove",
            new Dictionary<string, string> { ["SelectedUsers"] = $"{adminId}" });

        OkPage(response, body);

        body.Should().Contain("1 users were skipped", "the own account is skipped");

        var registeredGroup = this.Scalar($"select min(GroupID) from yaf_UserGroup where UserID = {activeId}");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "BulkRemoveRole",
            new Dictionary<string, string> { ["SelectedUsers"] = $"{activeId}", ["BulkRole"] = registeredGroup.ToString() });

        OkPage(response, body);

        body.Should().Contain("1 users were skipped", "a user keeps the last role");
        this.Scalar($"select count(*) from yaf_UserGroup where UserID = {activeId}").Should().Be(1);

        this.Scalar($"select count(*) from yaf_User where UserID = {guestId}").Should().Be(1);

        // the inactive accounts
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "LockAccounts", new Dictionary<string, string> { ["Input.YearsOld"] = "2" });

        OkPage(response, body);

        body.Should().Contain("inactive account(s) were locked.");

        this.Scalar($"select Flags & 2 from yaf_User where UserID = {inactiveId}").Should().Be(0, "the inactive account is locked");
        this.Scalar($"select Flags & 2 from yaf_User where UserID = {activeId}").Should().Be(2, "the active account stays");
        this.Scalar($"select Flags & 2 from yaf_User where UserID = {adminId}").Should().Be(2);
        this.Scalar("select count(*) from yaf_EventLog where Description like '%inactive account(s) (no visit for more than 2 year(s)) were locked%'")
            .Should().Be(1, "the lock is logged");
    }
}
