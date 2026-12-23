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

namespace YAF.Tests.Data;

using SlimRow;
using SlimRow.MySql;
using SlimRow.PostgreSQL;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// The date functions of the dialects, PostgreSQL and MySQL are not covered by the database tests (they run on SQLite).
/// </summary>
[TestFixture]
public class DialectDateDiffTests
{
    [Test]
    [Description("PostgreSQL: the minutes and days are the whole difference (EXTRACT(Minute) is only the minutes part of the interval, 2:05 hours were 5 minutes)")]
    public void PostgreSql_Whole_Difference_Test()
    {
        var dialect = new PostgreSqlDialect();

        dialect.DateDiff("minute", "a", "b").Should().Be("CAST(TRUNC(EXTRACT(EPOCH FROM (b) - (a)) / 60) AS INTEGER)");
        dialect.DateDiff("dd", "a", "b").Should().Be("CAST(TRUNC(EXTRACT(EPOCH FROM (b) - (a)) / 86400) AS INTEGER)");
    }

    [Test]
    [Description("MySQL: the current time is the time, not the date (UTC_DATE() is midnight: the active users of the day were never removed)")]
    public void MySql_Utc_Now_Is_Time_Test()
    {
        new MySqlDialect().UtcNow.Should().Be("UTC_TIMESTAMP()");
    }

    [Test]
    [Description("SQLite: the complete minutes and days between two dates")]
    public void Sqlite_Difference_Test()
    {
        using var database = new TestDatabase();
        using var db = database.Open();
        var dialect = db.GetDialect();

        int Difference(string part, string from, string to) => db.Scalar<int>($"SELECT {dialect.DateDiff(part, $"'{from}'", $"'{to}'")}");

        Difference("minute", "2026-12-16 08:00:00", "2026-12-16 10:05:00").Should().Be(125);
        Difference("dd", "2026-12-14 08:00:00", "2026-12-16 10:05:00").Should().Be(2);
    }
}
