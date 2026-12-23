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
/// Admin > Run SQL: the host admin sees the rows of a query (the object qualifier is replaced), the error of a
/// wrong statement and the records an update changed; a board admin who may open the page is refused (also the
/// database page, which works on all boards too).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Run_Sql_Shows_Rows_Errors_And_Changes_Only_To_The_Host_Admin()
    {
        const string Page = "/Admin/RunSql";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var body = await RunSqlAsync(
            admin,
            HostDatabase.Kind == HostDatabaseKind.PostgreSQL
                ? $"select \"Name\" from \"{{objectQualifier}}User\" where \"Name\" = '{HostApplication.AdminName}'"
                : $"select Name from {{objectQualifier}}User where Name = '{HostApplication.AdminName}'");

        body.Should().Contain("1 rows").And.MatchRegex($"<td[^>]*>\\s*{HostApplication.AdminName}\\s*</td>");

        body = await RunSqlAsync(admin, "select * from yaf_TableThatDoesNotExist");

        body.Should().ContainAny("no such table", "Invalid object name", "doesn't exist", "does not exist", "doesn&#x27;t exist");

        body = await RunSqlAsync(admin, HostDatabase.Kind == HostDatabaseKind.PostgreSQL ? "update \"yaf_Board\" set \"Name\" = \"Name\"" : "update yaf_Board set Name = Name");

        body.Should().Contain("record(s) affected.");

        // a board admin who may open the pages
        var userId = await this.RegisterAsync("BoardAdminRunSql");

        this.Scalar(
            $"""
             insert into yaf_UserGroup (UserID, GroupID) values ({userId}, {this.AdministratorsGroupId()});
             insert into yaf_AdminPageUserAccess (UserID, PageName) values ({userId}, 'Admin_RunSql');
             insert into yaf_AdminPageUserAccess (UserID, PageName) values ({userId}, 'Admin_ReIndex');
             select 1
             """);

        using var boardAdmin = await this.SignInAsync("BoardAdminRunSql");

        foreach (var page in new[] { Page, "/Admin/ReIndex" })
        {
            using var response = await boardAdmin.GetAsync(page);

            response.StatusCode.Should().Be(HttpStatusCode.Redirect, page);
            response.Headers.Location!.OriginalString.Should().StartWith("/Info/", $"only the host admin opens {page}");
        }

        async Task<string> RunSqlAsync(HttpClient client, string sql)
        {
            var form = await AntiforgeryAsync(client, Page);

            form["Editor"] = sql;

            using var content = new FormUrlEncodedContent(form);
            using var post = await client.PostAsync($"{Page}/RunQuery", content);

            var html = await post.Content.ReadAsStringAsync();

            OkPage(post, html);

            return html;
        }
    }
}
