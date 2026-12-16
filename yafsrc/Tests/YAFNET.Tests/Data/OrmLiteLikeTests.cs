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


namespace YAF.Tests.Data;

using System;
using System.Globalization;
using System.Linq;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;
using ServiceStack.OrmLite.PostgreSQL;
using ServiceStack.OrmLite.SqlServer;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// Contains(), StartsWith() and EndsWith() of OrmLite: upper(column) like the pattern, with its wildcards escaped.
/// </summary>
[TestFixture]
[NonParallelizable]
public class OrmLiteLikeTests
{
    [Test]
    [Description("SQL Server: a [ of the text is escaped, [SOLVED] matched every text with one of the letters S, O, L, V, E or D")]
    public void SqlServer_Escapes_The_Bracket_Test()
    {
        var q = SqlServerDialect.Provider.SqlExpression<LikeRow>().Where(x => x.Name.Contains("[SOLVED]"));

        q.ToSelectStatement().Should().Contain("escape '^'");
        q.Params[0].Value.Should().Be("%^[SOLVED]%");
    }

    [TearDown]
    public void TearDown() => OrmLiteConfig.StripUpperInLike = true;

    [Test]
    [Description("PostgreSQL: ILIKE, its LIKE is case sensitive (Contains(\"admin\") didn't find \"Admin\" as on the other databases)")]
    public void PostgreSql_Ignores_The_Case_Test()
    {
        PostgreSqlDialect.Provider.SqlExpression<LikeRow>().Where(x => x.Name.Contains("admin")).ToSelectStatement()
            .Should().Contain("\"name\" ilike ");
        SqlServerDialect.Provider.SqlExpression<LikeRow>().Where(x => x.Name.Contains("admin")).ToSelectStatement()
            .Should().Contain("\"Name\" like ");
    }

    [Test]
    [Description("With OrmLiteConfig.StripUpperInLike off, the pattern is upper-cased with the invariant culture, not the culture of the request (Turkish i)")]
    public void Pattern_Is_Upper_Case_Invariant_Test()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            OrmLiteConfig.StripUpperInLike = false;

            var q = SqlServerDialect.Provider.SqlExpression<LikeRow>().Where(x => x.Name.StartsWith("admin"));
            q.Params[0].Value.Should().Be("ADMIN%");

            using var db = new TestDatabase();
            using var connection = db.Open();
            connection.CreateTable<LikeRow>();
            connection.Insert(new LikeRow { Name = "Admin" });

            connection.Select<LikeRow>(x => x.Name.Contains("admin")).Should().ContainSingle();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    [Description("SQLite: a text with a non-ASCII letter finds itself (upper() of SQLite only changes a-z), [ and % are literal")]
    public void Sqlite_Finds_Non_Ascii_And_Wildcards_Test([Values(true, false)] bool stripUpper)
    {
        OrmLiteConfig.StripUpperInLike = stripUpper;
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

    private static string[] Names(System.Collections.Generic.List<LikeRow> rows) => rows.Select(r => r.Name).ToArray();

    [Alias("LikeRow")]
    public class LikeRow
    {
        [AutoIncrement]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
