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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.Services;

using System.Runtime.InteropServices;

using YAF.Core.Logger;
using YAF.Types.Constants;

/// <summary>
/// <see cref="EventLogIssueReport"/>: the text of an event log entry for a bug report.
/// </summary>
[TestFixture]
public class EventLogIssueReportTests
{
    private const string Description =
        """{"Message":"Error loading | the page","UserIP":"203.0.113.10","Url":"forum.example.com/Posts/5?p=2","UserAgent":"Agent/1.0","ExceptionMessage":"boom","ExceptionStackTrace":"System.InvalidOperationException: boom\n   at A.B()","ExceptionSource":"YAF.Core"}""";

    [Test]
    [Description("The report has the versions, the source, the path of the url, the message and the exception, not the IP address, the user agent and the host of the forum")]
    public void Report_Test()
    {
        var report = EventLogIssueReport.Create(
            EventLogTypes.Error,
            "YAF.Pages.Posts",
            new DateTime(2026, 12, 22, 6, 30, 0, DateTimeKind.Utc),
            1,
            null,
            Description,
            "4.2.3",
            "Microsoft.Data.SqlClient");

        report.Should().StartWith("**Error** in the event log (2026-12-22 06:30 UTC)")
            .And.Contain("| YAF.NET | 4.2.3 |")
            .And.Contain("| Database | Microsoft.Data.SqlClient |")
            .And.Contain($"| .NET | {RuntimeInformation.FrameworkDescription} |")
            .And.Contain("| Source | YAF.Pages.Posts |")
            .And.Contain("| Url | /Posts/5?p=2 |")
            .And.Contain("**Message:** Error loading | the page")
            .And.Contain($"```text{Environment.NewLine}System.InvalidOperationException: boom\n   at A.B(){Environment.NewLine}```");

        report.Should().NotContain("203.0.113.10").And.NotContain("Agent/1.0").And.NotContain("forum.example.com");
    }

    [Test]
    [Description("A repeated entry shows how often and since when, a plain text entry is the message, a pipe in a table value is escaped")]
    public void Repeated_And_Plain_Text_Test()
    {
        var report = EventLogIssueReport.Create(
            EventLogTypes.Warning,
            "a|b",
            new DateTime(2026, 12, 22, 6, 30, 0, DateTimeKind.Utc),
            4,
            new DateTime(2026, 12, 22, 5, 0, 0, DateTimeKind.Utc),
            "an old entry\nin two lines",
            "4.2.3",
            "SQLite");

        report.Should().StartWith("**Warning** in the event log (2026-12-22 06:30 UTC, 4 times since 2026-12-22 05:00 UTC)")
            .And.Contain("| Source | a\\|b |")
            .And.Contain("**Message:** an old entry in two lines")
            .And.NotContain("| Url |");
    }

    [Test]
    [Description("The fence of the code block is longer than the backticks in the stack trace")]
    public void Code_Fence_Test()
    {
        var report = EventLogIssueReport.Create(
            EventLogTypes.Error,
            "s",
            DateTime.UtcNow,
            1,
            null,
            """{"Message":"m","ExceptionStackTrace":"a ````b"}""",
            "4.2.3",
            "SQLite");

        report.Should().Contain("`````text").And.EndWith("`````" + Environment.NewLine);
    }
}
