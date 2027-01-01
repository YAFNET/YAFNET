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

using System.Globalization;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Event Log with an entry of every type (and an unknown one) and every kind of description (the details of
/// an exception as JSON, plain text, a JSON array, broken JSON): the list, the filter by type, the delete of an entry
/// and of all entries.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Reads_Filters_And_Deletes_The_Event_Log()
    {
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        const string Details =
            """{"Message":"The <details>","UserIP":"10.1.2.3","Url":"/topic/1?x=<y>","UserAgent":"Agent/1.0","ExceptionSource":"Source","ExceptionMessage":"Failed","ExceptionStackTrace":"at A.B()\n at C.D()","Extra":[1,2]}""";

        var descriptions = new[] { Details, "Plain <text>", "[1, 2]", "{broken", """{"Message":["not","a","string"]}""" };
        var types = new[] { 0, 1, 2, 3, 4, 1000, 1001, 1002, 1003, 1004, 1005, 1006, 1007, 1008, 1009, 1010, 2000, 2001, 2002, 2003, 77 };

        var rows = types.Select(
            (type, i) => $"insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type) values ('{now}', 1, 'Event log test', '{descriptions[i % descriptions.Length].Replace("'", "''")}', {type})");

        this.Scalar($"{string.Join(";\n", rows)}; select 1");

        const string Entries = "select count(*) from yaf_EventLog where Source = 'Event log test'";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/EventLog";

        // two pages: an entry that is written in the background at the same time moves the entries
        var (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?p=2");

        OkPage(response, body);

        var secondPage = body;

        (response, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(response, body);

        body += secondPage;

        body.Should().Contain("The &lt;details&gt;", "the details are shown as text").And.Contain("Plain &lt;text&gt;");

        // the badge of the exception source follows the theme of the browser (also "auto", the system setting),
        // the server doesn't choose a light or dark color
        body.Should().Contain("""<span class="badge bg-body-tertiary text-body-emphasis border m-1"><i class="fa-solid fa-code me-1"></i>Source</span>""")
            .And.NotContain("text-bg-dark m-1").And.NotContain("text-bg-light m-1");

        // the filter by type
        foreach (var type in new[] { "1000", "0", "-1" })
        {
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "TypeFilter",
                new Dictionary<string, string> { ["Input.Type"] = type });

            OkPage(response, body);
        }

        // an entry is deleted, then all
        var one = this.Scalar("select max(EventLogID) from yaf_EventLog where Source = 'Event log test'");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Delete",
            button: b => b.GetAttribute("formaction")?.EndsWith($"id={one}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_EventLog where EventLogID = {one}").Should().Be(0, $"the entry is deleted: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeleteAll");

        OkPage(response, body);

        this.Scalar($"{Entries} and Type not in (4, 1000, 1001, 1002, 1003, 1004, 1006, 1007, 1008, 1009, 1010)").Should()
            .Be(0, $"all entries are deleted: {Shorten(body)}");
        this.Scalar(Entries).Should().Be(11, "the entries of the audit log are kept");

        // they are listed on the audit log (which has no delete)
        (response, body) = await HtmlForms.GetAsync(admin, "/Admin/AuditLog");

        OkPage(response, body);
        body.Should().Contain("Event log test").And.Contain("Role Assigned").And.Contain("E-mail Changed");

        this.Scalar("delete from yaf_EventLog where Source = 'Event log test'; select 1");
    }
}
