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
/// Admin > Audit Log: the actions of the administrators are listed there (not in the event log) and can't be deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Audit_Log_Lists_The_Role_Changes_Of_The_Administrators()
    {
        var userId = await this.RegisterAsync("AuditLogMember");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        foreach (var handler in new[] { "BulkAddRole", "BulkRemoveRole" })
        {
            var (changed, changedBody) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Users",
                handler,
                new Dictionary<string, string> { ["SelectedUsers"] = userId.ToString(), ["BulkRole"] = this.AdministratorsGroupId() });

            OkPage(changed, changedBody);
        }

        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/AuditLog");

        OkPage(response, body);
        body.Should().Contain("User AuditLogMember was added to the role Administrators by")
            .And.Contain("User AuditLogMember was removed from the role Administrators by")
            .And.Contain("Audit Log");
        body.Should().NotContain("DeleteAll", "the entries of the audit log can't be deleted");

        (response, body) = await HtmlForms.GetAsync(admin, "/Admin/EventLog");

        OkPage(response, body);
        body.Should().NotContain("AuditLogMember", "the event log does not list the audit entries");

        // the delete of all entries of the event log does not delete an entry of the audit log, the page of the audit log
        // deletes nothing
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

        this.Scalar(
            $"insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type) values ('{now}', 1, 'Audit log test', 'A diagnostic entry', 0); select 1");

        var id = this.Scalar(
            "select max(EventLogID) from yaf_EventLog where Type = 1006 and Description like '%AuditLogMember%'").ToString();

        var diagnostic = this.Scalar("select EventLogID from yaf_EventLog where Source = 'Audit log test'");

        foreach (var handler in new[] { "DeleteAll", $"Delete&id={diagnostic}" })
        {
            using var refused = await admin.PostAsync(
                $"/Admin/AuditLog?handler={handler}",
                new FormUrlEncodedContent(await AntiforgeryAsync(admin, "/Admin/AuditLog")));

            refused.EnsureSuccessStatusCode();
        }

        this.Scalar("select count(*) from yaf_EventLog where Source = 'Audit log test'").Should().Be(1, "only the page of the event log deletes it");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EventLog",
            "DeleteAll",
            new Dictionary<string, string>());

        OkPage(response, body);

        this.Scalar("select count(*) from yaf_EventLog where Source = 'Audit log test'").ToString().Should().Be("0");
        this.Scalar($"select count(*) from yaf_EventLog where EventLogID = {id}").ToString().Should().Be("1");
    }
}
