namespace ServiceStack.OrmLite.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

using ServiceStack.OrmLite.Sqlite;

/// <summary>
/// The SQL statement and the parameters of a query built from its expressions, without a database:
/// what a query that isn't compiled costs on top of a compiled one.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class SqlBuildBenchmarks
{
    private readonly IOrmLiteDialectProvider dialect = SqliteOrmLiteDialectProvider.Instance;

    private int i;

    [Benchmark, BenchmarkCategory("SqlBuild")]
    public string SqlBuild_Where()
    {
        var id = ++this.i;
        return this.dialect.SqlExpression<Topic>().Where(t => t.Id == id).ToSelectStatement();
    }

    [Benchmark, BenchmarkCategory("SqlBuild")]
    public string SqlBuild_Page()
    {
        var f = ++this.i;
        return this.dialect.SqlExpression<Topic>().Where(t => t.ForumId == f).OrderByDescending(t => t.LastPosted).Limit(20)
            .ToSelectStatement();
    }

    [Benchmark, BenchmarkCategory("SqlBuild")]
    public string SqlBuild_Join()
    {
        var f = ++this.i;
        return this.dialect.SqlExpression<Topic>()
            .Join<Member>((t, m) => t.MemberId == m.Id)
            .Where(t => t.ForumId == f)
            .OrderByDescending(t => t.LastPosted)
            .Limit(20)
            .Select<Topic, Member>((t, m) => new { t.Id, t.Title, t.LastPosted, t.NumPosts, MemberName = m.Name })
            .SelectInto<TopicRow>(QueryType.Select);
    }
}
