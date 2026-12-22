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

using System.Globalization;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The event log and the spam log of an admin with the persian calendar: the date fields show yyyy-MM-dd (the
/// date field of the browser shows nothing else), the dates the browser sends (yyyy-MM-dd) filter the entries,
/// a persian date is read too.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("/Admin/EventLog", 2)]
    [TestCase("/Admin/SpamLog", 2002)]
    public async Task Persian_Admin_Filters_The_Log_By_Date(string page, int type)
    {
        var name = $"PersianAdmin{type}";

        await this.RegisterAsync(name);

        var userId = this.Scalar($"select UserID from yaf_User where Name = '{name}'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (granted, grantedBody) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Users",
            "BulkAddRole",
            new Dictionary<string, string> { ["SelectedUsers"] = userId.ToString(), ["BulkRole"] = this.AdministratorsGroupId() });

        OkPage(granted, grantedBody);

        // a host admin (all admin pages) with the persian language
        this.Scalar($"update yaf_User set Flags = Flags | 1, Culture = 'fa-IR', LanguageFile = 'persian.json' where UserID = {userId}; select 1");

        var today = DateTime.UtcNow.Date;

        string Day(int days) => today.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        this.Scalar(
            $"""
             insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type) values ('{Day(-20)} 10:00:00', 1, 'Persian log', 'Persian entry older', {type});
             insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type) values ('{Day(-2)} 10:00:00', 1, 'Persian log', 'Persian entry newer', {type});
             select 1
             """);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.UseFarsiCalender"] = "true", ["Input.AllowUserLanguage"] = "true" });

        try
        {
            using var persian = await this.SignInAsync(name);

            var (response, body) = await HtmlForms.GetAsync(persian, page);

            OkPage(response, body);

            Regex.Match(body, @"<input[^>]*name=""Input\.SinceDate""[^>]*>").Value.Should().Contain($"value=\"{Day(-365)}\"", "the date field shows yyyy-MM-dd");
            Regex.Match(body, @"<input[^>]*name=""Input\.ToDate""[^>]*>").Value.Should().Contain($"value=\"{Day(0)}\"");
            // the list is sorted by the time of the entries: the filters end yesterday, the entries of today (of the
            // other tests) would push the entries of this test to a later page
            async Task<string> FilterAsync(string since, string to)
            {
                var (filtered, filteredBody) = await HtmlForms.SubmitAsync(
                    persian,
                    page,
                    "ApplyButton",
                    new Dictionary<string, string> { ["Input.SinceDate"] = since, ["Input.ToDate"] = to });

                OkPage(filtered, filteredBody);

                return filteredBody;
            }

            // the dates of the date fields
            (await FilterAsync(Day(-10), Day(-1))).Should().Contain("Persian entry newer").And.NotContain("Persian entry older");
            (await FilterAsync(Day(-30), Day(-10))).Should().Contain("Persian entry older").And.NotContain("Persian entry newer");

            // a persian date
            var calendar = new PersianCalendar();
            var since = today.AddDays(-10);
            var persianSince = $"{calendar.GetYear(since)}/{calendar.GetMonth(since):00}/{calendar.GetDayOfMonth(since):00}";

            (await FilterAsync(persianSince, Day(-1))).Should().Contain("Persian entry newer").And.NotContain("Persian entry older");

            // no date: the default
            (await FilterAsync("no date", Day(-1))).Should().Contain("Persian entry older").And.Contain("Persian entry newer");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.UseFarsiCalender"] = "false", ["Input.AllowUserLanguage"] = "false" });

            this.Scalar("delete from yaf_EventLog where Source = 'Persian log'; select 1");
        }
    }
}
