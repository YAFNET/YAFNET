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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The spam log of the admin: an entry with plain text and one with the details (IP, address, user agent,
/// exception), the filter by date, the delete of an entry and of all entries.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Reviews_And_Clears_The_Spam_Log()
    {
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        const string Details =
            """{"Message":"Bot detected by the spam check","UserIP":"10.1.2.3","Url":"/Account/Register","UserAgent":"SpamBot/1.0","ExceptionSource":"BotCheck","ExceptionMessage":"listed","ExceptionStackTrace":"at BotCheck.Run()"}""";

        var plain = this.Scalar(
            $"insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type) values ('{now}', 1, 'Spam check', 'A spam message was reported', 2002); select last_insert_rowid()");
        var detailed = this.Scalar(
            $"insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type) values ('{now}', 1, 'Spam check', '{Details}', 2001); select last_insert_rowid()");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/SpamLog");

        OkPage(response, body);

        body.Should().Contain("A spam message was reported", "the plain entry is listed");
        body.Should().Contain("Bot detected by the spam check", "the detailed entry shows its message")
            .And.Contain("10.1.2.3").And.Contain("SpamBot/1.0").And.Contain("BotCheck");

        // a filter by a range without the entries
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/SpamLog",
            "ApplyButton",
            new Dictionary<string, string> { ["Input.SinceDate"] = "2020-01-01", ["Input.ToDate"] = "2020-01-31" });

        OkPage(response, body);

        body.Should().NotContain("A spam message was reported", "the entry is outside of the range");

        // the delete of an entry, then of all
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/SpamLog",
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"id={plain}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_EventLog where EventLogID = {plain}").Should().Be(0, $"the entry is deleted: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(admin, "/Admin/SpamLog", "DeleteAll");

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_EventLog where EventLogID = {detailed}").Should().Be(0, $"all entries are deleted: {Shorten(body)}");
    }
}
