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

using System.Linq;

using SlimRow;
using SlimRow.Attributes;
using SlimRow.PostgreSQL;
using SlimRow.SqlServer;

using YAF.Tests.TestInfrastructure;

using DescriptionAttribute = NUnit.Framework.DescriptionAttribute;

/// <summary>
/// Contains(), StartsWith() and EndsWith() in the condition of a query (the searches of the forum), the wildcards of the text
/// are escaped.
/// </summary>
[TestFixture]
public class LikeTests
{
    [Test]
    [Description("SQL Server: a [ of the text is escaped, [SOLVED] matched every text with one of the letters S, O, L, V, E or D")]
    public void SqlServer_Escapes_The_Bracket_Test()
    {
        var sql = new SqlServerDialect().From<LikeRow>().Where(x => x.Name.Contains("[SOLVED]")).ToInlineSql();

        sql.Should().MatchRegex(@"LIKE N'%(.)\[SOLVED\]%' ESCAPE '\1'");
    }

    [Test]
    [Description("PostgreSQL: ILIKE, its LIKE is case sensitive (Contains(\"admin\") didn't find \"Admin\" as on the other databases)")]
    public void PostgreSql_Ignores_The_Case_Test()
    {
        new PostgreSqlDialect().From<LikeRow>().Where(x => x.Name.Contains("admin")).ToInlineSql().Should().Contain(" ILIKE ");
        new SqlServerDialect().From<LikeRow>().Where(x => x.Name.Contains("admin")).ToInlineSql().Should().Contain(" LIKE ");
    }

    [Test]
    [Description("SQLite: a text with a non-ASCII letter finds itself, the case of the letters a-z does not matter, [ and % are literal")]
    public void Sqlite_Finds_Non_Ascii_And_Wildcards_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<LikeRow>();
        connection.Insert(new LikeRow { Name = "über alles" });
        connection.Insert(new LikeRow { Name = "Grüße" });
        connection.Insert(new LikeRow { Name = "[SOLVED] question" });
        connection.Insert(new LikeRow { Name = "SOLVED" });
        connection.Insert(new LikeRow { Name = "100% sure" });

        Names(connection.Select<LikeRow>(x => x.Name.Contains("über"))).Should().Equal("über alles");
        Names(connection.Select<LikeRow>(x => x.Name.StartsWith("Über alles"))).Should().BeEmpty();
        Names(connection.Select<LikeRow>(x => x.Name.EndsWith("GRÜßE"))).Should().BeEmpty();
        Names(connection.Select<LikeRow>(x => x.Name.EndsWith("grüße"))).Should().Equal("Grüße");
        Names(connection.Select<LikeRow>(x => x.Name.Contains("[solved]"))).Should().Equal("[SOLVED] question");
        Names(connection.Select<LikeRow>(x => x.Name.Contains("0%"))).Should().Equal("100% sure");
    }

    private static string[] Names(List<LikeRow> rows) => [.. rows.Select(r => r.Name)];

    [Alias("LikeRow")]
    public class LikeRow
    {
        [AutoIncrement]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
