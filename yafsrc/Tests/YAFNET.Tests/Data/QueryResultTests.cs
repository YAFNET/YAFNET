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
using System.Threading.Tasks;

using YAF.Orm;
using YAF.Orm.Attributes;
using YAF.Orm.SqlServer;

using YAF.Tests.TestInfrastructure;

using DescriptionAttribute = NUnit.Framework.DescriptionAttribute;

/// <summary>
/// The rows and values of a query: paging, empty lists, NULL and the storage classes of SQLite.
/// </summary>
[TestFixture]
public class QueryResultTests
{
    private TestDatabase database;

    private System.Data.IDbConnection db;

    [SetUp]
    public void SetUp()
    {
        this.database = new TestDatabase();
        this.db = this.database.Open();
        this.db.CreateTable<ResultRow>();
    }

    [TearDown]
    public void TearDown()
    {
        this.db?.Dispose();
        this.database?.Dispose();
    }

    [Test]
    [Description("Not in an empty list is every row (NOT IN (NULL) was no row), in an empty list is no row")]
    public void Not_In_Empty_List_Is_Every_Row_Test()
    {
        this.AddRows(3);

        var none = new List<int>();
        var some = new List<int> { 2 };

        this.Ids(x => !none.Contains(x.Id)).Should().Equal(1, 2, 3);
        this.Ids(x => none.Contains(x.Id)).Should().BeEmpty();
        this.Ids(x => !Sql.In(x.Id, none)).Should().Equal(1, 2, 3);
        this.Ids(x => Sql.In(x.Id, none)).Should().BeEmpty();
        this.Ids(x => !some.Contains(x.Id)).Should().Equal(1, 3);
        this.Ids(x => x.Id > 1 && !none.Contains(x.Id)).Should().Equal(2, 3);
    }

    [Test]
    [Description("A comparison with the text \"null\" (e.g. a user with the display name null) finds the text, not the rows without a value")]
    public void Text_Null_Is_A_Value_Test()
    {
        this.db.Insert(new ResultRow { Id = 1, Name = "null" });
        this.db.Insert(new ResultRow { Id = 2, Name = null });
        this.db.Insert(new ResultRow { Id = 3, Name = "Null" });

        var name = "null";

        this.Ids(x => x.Name == name).Should().Equal(1);
        this.Ids(x => x.Name == "null").Should().Equal(1);
        this.Ids(x => x.Name != name).Should().Equal(3);
        this.Ids(x => x.Name == null).Should().Equal(2);
        this.Ids(x => x.Name != null).Should().Equal(1, 3);
    }

    [Test]
    [Description("A NULL read as an int by Column, ColumnDistinct, Lookup, Dictionary and their async methods is 0 (it threw a NullReferenceException)")]
    public void Null_Is_The_Default_Of_A_Value_Type_Test()
    {
        var (sql, numberSql) = this.AddNumbers();

        this.db.Column<int>(numberSql).Should().Equal(5, 0);
        this.db.ColumnDistinct<int>(numberSql).Should().BeEquivalentTo([5, 0]);
        this.db.Lookup<int, int>(sql)[2].Should().Equal(0);
        this.db.Dictionary<int, int>(sql)[2].Should().Be(0);
    }

    [Test]
    [Description("The async reads of a NULL as an int")]
    public async Task Null_Is_The_Default_Of_A_Value_Type_Async_Test()
    {
        var (sql, numberSql) = this.AddNumbers();

        (await this.db.ColumnAsync<int>(numberSql)).Should().Equal(5, 0);
        (await this.db.ColumnDistinctAsync<int>(numberSql)).Should().BeEquivalentTo([5, 0]);
        (await this.db.LookupAsync<int, int>(sql))[2].Should().Equal(0);
        (await this.db.DictionaryAsync<int, int>(sql))[2].Should().Be(0);
    }

    [Test]
    [Description("NULL in the column of a non-nullable property (LEFT JOIN without a match) gives its default, also after the first time")]
    public void Null_In_Column_Of_Non_Nullable_Property_Test()
    {
        this.AddRows(3);

        var table = this.db.GetDialect().QuoteTable<ResultRow>();
        var sql = $"SELECT a.\"Id\", b.\"Id\" AS \"Count\", b.\"When\" AS \"When\" FROM {table} a "
                  + $"LEFT JOIN {table} b ON b.\"Id\" = a.\"Id\" AND a.\"Id\" <> 2 ORDER BY a.\"Id\"";

        for (var i = 0; i < 3; i++)
        {
            var rows = this.db.Select<ResultSummary>(sql);

            rows.Select(r => r.Count).Should().Equal(1, 0, 3);
            rows[0].When.Should().NotBe(default);
            rows[1].When.Should().Be(default);
        }
    }

    [Test]
    [Description("A SQLite column can hold another storage class in each row (5 as INTEGER, 5.5 as REAL in a DECIMAL column), the later rows are read with their own type")]
    public void Column_Type_Changes_From_Row_To_Row_Test()
    {
        this.db.Insert(new ResultRow { Id = 1, Price = 5, Ratio = 4 });
        this.db.Insert(new ResultRow { Id = 2, Price = 5.5m, Ratio = 4.25 });

        for (var i = 0; i < 2; i++)
        {
            var rows = this.db.Select(this.db.From<ResultRow>().OrderBy(x => x.Id));

            rows.Select(r => r.Price).Should().Equal(5m, 5.5m);
            rows.Select(r => r.Ratio).Should().Equal(4d, 4.25d);
        }
    }

    [Test]
    [Description("Take(0) returns no rows (it returned all rows), SQL Server has no FETCH NEXT 0 ROWS")]
    public void Take_Zero_Test()
    {
        this.AddRows(3);

        this.db.Select(this.db.From<ResultRow>().OrderBy(x => x.Id).Take(0)).Should().BeEmpty();
        this.db.Select(this.db.From<ResultRow>().OrderBy(x => x.Id).Skip(1).Take(0)).Should().BeEmpty();

        new SqlServerDialect().From<ResultRow>().OrderBy(x => x.Id).Skip(5).Take(0).ToInlineSql().Should().NotContain("FETCH NEXT 0");
    }

    [Test]
    [Description("The reads of a column or a dictionary of a query keep its paging")]
    public void Reads_Keep_The_Paging_Test()
    {
        this.AddRows(5);

        this.db.Column<int>(this.Page().Select(x => x.Id)).Should().Equal(2, 3);
        this.db.Dictionary<int, int>(this.Page().Select(x => new { x.Id, Id2 = x.Id })).Keys.Should().BeEquivalentTo([2, 3]);
    }

    [Test]
    [Description("The async reads of a column, a lookup or a dictionary of a query keep its paging (they returned all rows)")]
    public async Task Async_Reads_Keep_The_Paging_Test()
    {
        this.AddRows(5);

        (await this.db.ColumnAsync<int>(this.Page().Select(x => x.Id))).Should().Equal(2, 3);
        (await this.db.ColumnDistinctAsync<int>(this.Page().Select(x => x.Id))).Should().BeEquivalentTo([2, 3]);
        (await this.db.LookupAsync<int, int>(this.Page().Select(x => new { x.Id, Id2 = x.Id }))).Select(x => x.Key).Should().BeEquivalentTo([2, 3]);
        (await this.db.DictionaryAsync<int, int>(this.Page().Select(x => new { x.Id, Id2 = x.Id }))).Keys.Should().BeEquivalentTo([2, 3]);
        (await this.db.SelectAsync(this.Page())).Select(x => x.Id).Should().Equal(2, 3);
    }

    [Test]
    [Description("RowCount() counts the rows of the query with its paging (it counted all rows), also of a grouped or DISTINCT query")]
    public void Row_Count_Of_Paged_Query_Test()
    {
        this.AddRows(7);

        this.db.RowCount(this.Page()).Should().Be(2);
        this.db.RowCount(this.db.From<ResultRow>().Where(x => x.Id > 1)).Should().Be(6);

        this.db.RowCount(this.Grouped().Skip(1).Take(10)).Should().Be(2);
        this.db.RowCount(this.Grouped().Skip(2).Take(1)).Should().Be(1);
        this.db.RowCount(this.Grouped().Skip(5).Take(2)).Should().Be(0);
        this.db.RowCount(this.Grouped().Take(2)).Should().Be(2);
        this.db.RowCount(this.Distinct().Skip(1)).Should().Be(2);
    }

    [Test]
    [Description("RowCountAsync() counts the rows as RowCount()")]
    public async Task Row_Count_Async_Of_Paged_Query_Test()
    {
        this.AddRows(7);

        (await this.db.RowCountAsync(this.Page())).Should().Be(2);
        (await this.db.RowCountAsync(this.Grouped().Skip(1).Take(1))).Should().Be(1);
        (await this.db.RowCountAsync(this.Distinct().Skip(2).Take(5))).Should().Be(1);
    }

    private (string Sql, string NumberSql) AddNumbers()
    {
        this.db.Insert(new ResultRow { Id = 1, Number = 5 });
        this.db.Insert(new ResultRow { Id = 2, Number = null });

        var table = this.db.GetDialect().QuoteTable<ResultRow>();

        return ($"SELECT Id, Number FROM {table} ORDER BY Id", $"SELECT Number FROM {table} ORDER BY Id");
    }

    private Query<ResultRow> Page() => this.db.From<ResultRow>().OrderBy(x => x.Id).Skip(1).Take(2);

    private Query<ResultRow> Grouped() => this.db.From<ResultRow>().GroupBy(x => x.Kind).Select(x => x.Kind);

    private Query<ResultRow> Distinct() => this.db.From<ResultRow>().SelectDistinct(x => x.Kind);

    private void AddRows(int count)
    {
        this.db.InsertAll(
            Enumerable.Range(1, count).Select(
                i => new ResultRow { Id = i, Kind = i % 3, When = new DateTime(2026, 1, i, 0, 0, 0, DateTimeKind.Utc) }));
    }

    private int[] Ids(System.Linq.Expressions.Expression<Func<ResultRow, bool>> where) =>
        [.. this.db.Select(where).Select(x => x.Id).Order()];

    [Alias("ResultRow")]
    public class ResultRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public int Kind { get; set; }

        public string Name { get; set; }

        public int? Number { get; set; }

        public decimal Price { get; set; }

        public double Ratio { get; set; }

        public DateTime When { get; set; }
    }

    public class ResultSummary
    {
        public int Id { get; set; }

        public int Count { get; set; }

        public DateTime When { get; set; }
    }
}
