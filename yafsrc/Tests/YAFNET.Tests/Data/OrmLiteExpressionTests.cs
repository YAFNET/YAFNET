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

using System.Linq;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;
using ServiceStack.OrmLite.PostgreSQL;
using ServiceStack.OrmLite.SqlServer;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// The SQL of the expressions of a query.
/// </summary>
[TestFixture]
public class OrmLiteExpressionTests
{
    private TestDatabase db;

    private System.Data.IDbConnection connection;

    public enum ExpressionKind
    {
        A = 1,

        B = 2
    }

    [SetUp]
    public void SetUp()
    {
        this.db = new TestDatabase();
        this.connection = this.db.Open();
        this.connection.CreateTable<ExpressionRow>();
        this.connection.InsertAll(
            Enumerable.Range(1, 4).Select(
                i => new ExpressionRow { Id = i, Kind = i % 2 == 0 ? ExpressionKind.B : ExpressionKind.A }));
    }

    [TearDown]
    public void TearDown()
    {
        this.connection?.Dispose();
        this.db?.Dispose();
    }

    [Test]
    [Description("The minus of a column and the length of an array are in the SQL (they were left out: -x.Id < -2 was Id < -2, x.Id <= array.Length compared with the array)")]
    public void Minus_And_Array_Length_Test()
    {
        var ids = new[] { 1, 2 };
        var min = 2;

        this.Ids(x => -x.Id < -2).Should().Equal(3, 4);
        this.Ids(x => x.Id > -min + 3).Should().Equal(2, 3, 4);
        this.Ids(x => x.Id <= ids.Length).Should().Equal(1, 2);
    }

    [Test]
    [Description("A ternary of conditions in && and || is the condition it chose (it threw an InvalidCastException)")]
    public void Ternary_In_And_Test()
    {
        var flag = true;

        this.Ids(x => (flag ? x.Id > 1 : x.Id < 3) && x.Id != 2).Should().Equal(3, 4);
        this.Ids(x => x.Id != 2 && (!flag ? x.Id > 1 : x.Id < 3)).Should().Equal(1);
        this.Ids(x => x.Id == 4 || (flag ? x.Id == 1 : x.Id == 2)).Should().Equal(1, 4);
    }

    [Test]
    [Description("An enum on the left of a comparison is its value like on the right (it was its quoted text and found nothing)")]
    public void Enum_On_The_Left_Test()
    {
        this.Ids(x => ExpressionKind.B == x.Kind).Should().Equal(2, 4);
        this.Ids(x => x.Kind == ExpressionKind.B).Should().Equal(2, 4);
    }

    [Test]
    [Description("% is the operator of SQL Server (it has no MOD()), ^ is # on PostgreSQL (^ is its power) and on SQLite, which has no operator for it, (a | b) - (a & b)")]
    public void Modulo_And_Exclusive_Or_Test()
    {
        SqlServer2012Dialect.Provider.SqlExpression<ExpressionRow>().Where(x => x.Id % 2 == 0).WhereExpression
            .Should().Contain("(\"Id\" % @0)");
        PostgreSqlDialect.Provider.SqlExpression<ExpressionRow>().Where(x => (x.Id ^ 1) == 0).WhereExpression
            .Should().Contain("(\"id\" # :0)");
        SqlServer2012Dialect.Provider.SqlExpression<ExpressionRow>().Where(x => (x.Id ^ 1) == 0).WhereExpression
            .Should().Contain("(\"Id\" ^ @0)");

        this.Ids(x => x.Id % 2 == 0).Should().Equal(2, 4);
        this.Ids(x => (x.Id ^ 1) == 0).Should().Equal(1);
        this.Ids(x => (x.Id ^ 3) == 1).Should().Equal(2);
    }

    [Test]
    [Description("SQL Server: the TOP of Take() is added to the SELECT, not to the comment of TagWith() in front of it (SELECT TOP 1 SELECT)")]
    public void SqlServer_Tag_With_Take_Test()
    {
        var sql = SqlServer2012Dialect.Provider.SqlExpression<ExpressionRow>().TagWith("tag").Take(1).ToSelectStatement();

        sql.Should().StartWith("-- tag").And.Contain("SELECT TOP 1 \"Id\"");
        sql.Split("SELECT").Length.Should().Be(2);

        SqlServerDialect.Provider.SqlExpression<ExpressionRow>().TagWith("tag").Take(1).ToSelectStatement()
            .Should().StartWith("-- tag").And.Contain("SELECT TOP 1 \"Id\"");
    }

    private int[] Ids(System.Linq.Expressions.Expression<System.Func<ExpressionRow, bool>> where) =>
        [.. this.connection.Select(where).Select(x => x.Id).Order()];

    public class ExpressionRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public ExpressionKind Kind { get; set; }
    }
}
