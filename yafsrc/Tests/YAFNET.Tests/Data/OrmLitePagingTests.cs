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
using System.Threading.Tasks;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;
using ServiceStack.OrmLite.SqlServer;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// The paging of a query (Skip() and Take()).
/// </summary>
[TestFixture]
public class OrmLitePagingTests
{
    [Test]
    [Description("SQL Server: Take(0) returns no rows (it returned all rows), Skip(n).Take(0) isn't FETCH NEXT 0 ROWS, an error")]
    public void SqlServer_Take_Zero_Test()
    {
        var dialect = SqlServer2012Dialect.Provider;

        dialect.SqlExpression<PagedRow>().OrderBy(x => x.Id).Take(0).ToSelectStatement()
            .Should().StartWith("SELECT TOP 0 ");
        dialect.SqlExpression<PagedRow>().OrderBy(x => x.Id).Skip(5).Take(0).ToSelectStatement()
            .Should().StartWith("SELECT TOP 0 ").And.NotContain("FETCH NEXT");
        dialect.SqlExpression<PagedRow>().OrderBy(x => x.Id).Skip(5).Take(2).ToSelectStatement()
            .Should().EndWith("OFFSET 5 ROWS FETCH NEXT 2 ROWS ONLY");
    }

    [Test]
    [Description("SQLite: Take(0) returns no rows, as on SQL Server")]
    public void Sqlite_Take_Zero_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<PagedRow>();
        connection.InsertAll(Enumerable.Range(1, 3).Select(i => new PagedRow { Id = i }));

        connection.Select(connection.From<PagedRow>().OrderBy(x => x.Id).Take(0)).Should().BeEmpty();
        connection.Select(connection.From<PagedRow>().OrderBy(x => x.Id).Skip(1).Take(0)).Should().BeEmpty();
    }

    [Test]
    [Description("The async reads of a column, a lookup, a dictionary or a list of a query keep its paging, as the sync ones do (they returned all rows)")]
    public async Task Async_Reads_Keep_The_Paging_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<PagedRow>();
        connection.InsertAll(Enumerable.Range(1, 5).Select(i => new PagedRow { Id = i }));

        SqlExpression<PagedRow> Query() => connection.From<PagedRow>().OrderBy(x => x.Id).Skip(1).Take(2);

        (await connection.ColumnAsync<int>(Query().Select(x => x.Id))).Should().Equal(2, 3);
        (await connection.ColumnDistinctAsync<int>(Query().Select(x => x.Id))).Should().BeEquivalentTo([2, 3]);
        (await connection.LookupAsync<int, int>(Query().Select(x => new { x.Id, Id2 = x.Id }))).Keys.Should().BeEquivalentTo([2, 3]);
        (await connection.DictionaryAsync<int, int>(Query().Select(x => new { x.Id, Id2 = x.Id }))).Keys.Should().BeEquivalentTo([2, 3]);
        (await connection.KeyValuePairsAsync<int, int>(Query().Select(x => new { x.Id, Id2 = x.Id }))).Select(x => x.Key).Should().Equal(2, 3);
        (await connection.SqlListAsync<PagedRow>(Query())).Select(x => x.Id).Should().Equal(2, 3);
        (await connection.SqlColumnAsync<int>(Query().Select(x => x.Id))).Should().Equal(2, 3);
        (await connection.SqlScalarAsync<int>(Query().Select(x => x.Id))).Should().Be(2);

        connection.Column<int>(Query().Select(x => x.Id)).Should().Equal(2, 3);
    }

    [Test]
    [Description("RowCount() counts the rows of the query with its paging like RowCountAsync() (it counted all rows)")]
    public async Task Row_Count_Of_Paged_Query_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<PagedRow>();
        connection.InsertAll(Enumerable.Range(1, 5).Select(i => new PagedRow { Id = i }));

        connection.RowCount(connection.From<PagedRow>().OrderBy(x => x.Id).Skip(1).Take(2)).Should().Be(2);
        (await connection.RowCountAsync(connection.From<PagedRow>().OrderBy(x => x.Id).Skip(1).Take(2))).Should().Be(2);
        connection.RowCount(connection.From<PagedRow>().Where(x => x.Id > 1)).Should().Be(4);
        SqlServer2012Dialect.Provider.SqlExpression<PagedRow>().OrderBy(x => x.Id).Skip(1).Take(2).Clone().OrderBy()
            .ToSelectStatement(ServiceStack.OrmLite.QueryType.Select).Should().Contain("OFFSET 1 ROWS FETCH NEXT 2 ROWS ONLY");
    }

    [Test]
    [Description("RowCount() of a page of a grouped or DISTINCT query counts its rows without an ORDER BY (SQL Server ordered the page by the primary key, an error in a grouped query)")]
    public async Task Row_Count_Of_Paged_Grouped_Query_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<GroupedRow>();
        connection.InsertAll(Enumerable.Range(1, 7).Select(i => new GroupedRow { Id = i, Kind = i % 3 }));

        SqlExpression<GroupedRow> Grouped() => connection.From<GroupedRow>().GroupBy(x => x.Kind).Select(x => x.Kind);
        SqlExpression<GroupedRow> Distinct() => connection.From<GroupedRow>().SelectDistinct(x => x.Kind);

        connection.RowCount(Grouped().Skip(1).Take(10)).Should().Be(2);
        connection.RowCount(Grouped().Skip(2).Take(1)).Should().Be(1);
        connection.RowCount(Grouped().Skip(5).Take(2)).Should().Be(0);
        connection.RowCount(Grouped().Take(2)).Should().Be(2);
        connection.RowCount(Distinct().Skip(1)).Should().Be(2);
        (await connection.RowCountAsync(Grouped().Skip(1).Take(1))).Should().Be(1);
        (await connection.RowCountAsync(Distinct().Skip(2).Take(5))).Should().Be(1);
    }

    public class GroupedRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public int Kind { get; set; }
    }

    public class PagedRow
    {
        [PrimaryKey]
        public int Id { get; set; }
    }
}
