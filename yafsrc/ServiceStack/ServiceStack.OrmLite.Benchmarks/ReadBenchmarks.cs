namespace ServiceStack.OrmLite.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

using Dapper;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// The reads YAF does most: a row by its id, a page of a topic list, a join into a view model, a count.
/// Each operation opens its own connection (pooled) / context (pooled), like a request does.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class ReadBenchmarks
{
    private static readonly Func<BenchContext, int, Topic?> EfById =
        EF.CompileQuery((BenchContext c, int id) => c.Topics.AsNoTracking().FirstOrDefault(t => t.Id == id));

    private static readonly Func<BenchContext, int, IEnumerable<TopicRow>> EfPage =
        EF.CompileQuery((BenchContext c, int forumId) => c.Topics.AsNoTracking()
            .Where(t => t.ForumId == forumId)
            .OrderByDescending(t => t.LastPosted)
            .Take(20)
            .Join(c.Members, t => t.MemberId, m => m.Id, (t, m) => new TopicRow
                {
                    Id = t.Id, Title = t.Title, LastPosted = t.LastPosted, NumPosts = t.NumPosts, MemberName = m.Name
                }));

    private static readonly CompiledQuery<Topic, int> OrmById =
        OrmLiteQuery.Compile<Topic, int>((q, id) => q.Where(t => t.Id == id));

    private static readonly CompiledQuery<Topic, int> OrmTopics =
        OrmLiteQuery.Compile<Topic, int>((q, forumId) => q.Where(t => t.ForumId == forumId).OrderByDescending(t => t.LastPosted).Limit(20));

    private static readonly CompiledQuery<Topic, int> OrmJoin =
        OrmLiteQuery.Compile<Topic, int>((q, forumId) => q
            .Join<Member>((t, m) => t.MemberId == m.Id)
            .Where(t => t.ForumId == forumId)
            .OrderByDescending(t => t.LastPosted)
            .Limit(20)
            .Select<Topic, Member>((t, m) => new { t.Id, t.Title, t.LastPosted, t.NumPosts, MemberName = m.Name }));

    private BenchDb data = null!;
    private int i;

    [GlobalSetup]
    public void Setup() => this.data = new BenchDb();

    [GlobalCleanup]
    public void Cleanup() => this.data.Dispose();

    private int NextId() => (this.i++ % BenchDb.Topics) + 1;

    private int NextForum() => (this.i++ % BenchDb.Forums) + 1;

    // ---------- by id ----------
    [Benchmark(Baseline = true), BenchmarkCategory("ById")]
    public Topic? ById_Dapper()
    {
        using var c = new SqliteConnection(this.data.OrmConnectionString);
        return c.QueryFirstOrDefault<Topic>("SELECT * FROM \"Topic\" WHERE \"Id\" = @id", new { id = this.NextId() });
    }

    [Benchmark, BenchmarkCategory("ById")]
    public Topic ById_OrmLite()
    {
        using var db = this.data.Factory.OpenDbConnection();
        return db.SingleById<Topic>(this.NextId());
    }

    [Benchmark, BenchmarkCategory("ById")]
    public Topic ById_OrmLite_Where()
    {
        var id = this.NextId();
        using var db = this.data.Factory.OpenDbConnection();
        return db.Single<Topic>(t => t.Id == id);
    }

    [Benchmark, BenchmarkCategory("ById")]
    public List<Topic> ById_OrmLite_Compiled()
    {
        using var db = this.data.Factory.OpenDbConnection();
        return db.Select(OrmById, this.NextId());
    }

    [Benchmark, BenchmarkCategory("ById")]
    public Topic? ById_EF()
    {
        var id = this.NextId();
        using var ctx = this.data.EfFactory.CreateDbContext();
        return ctx.Topics.AsNoTracking().FirstOrDefault(t => t.Id == id);
    }

    [Benchmark, BenchmarkCategory("ById")]
    public Topic? ById_EF_Compiled()
    {
        using var ctx = this.data.EfFactory.CreateDbContext();
        return EfById(ctx, this.NextId());
    }

    // ---------- page of 20 entities ----------
    [Benchmark(Baseline = true), BenchmarkCategory("Page20")]
    public List<Topic> Page20_Dapper()
    {
        using var c = new SqliteConnection(this.data.OrmConnectionString);
        return c.Query<Topic>(
            "SELECT * FROM \"Topic\" WHERE \"ForumId\" = @f ORDER BY \"LastPosted\" DESC LIMIT 20",
            new { f = this.NextForum() }).AsList();
    }

    [Benchmark, BenchmarkCategory("Page20")]
    public List<Topic> Page20_OrmLite()
    {
        var f = this.NextForum();
        using var db = this.data.Factory.OpenDbConnection();
        return db.Select(db.From<Topic>().Where(t => t.ForumId == f).OrderByDescending(t => t.LastPosted).Limit(20));
    }

    [Benchmark, BenchmarkCategory("Page20")]
    public List<Topic> Page20_OrmLite_Compiled()
    {
        using var db = this.data.Factory.OpenDbConnection();
        return db.Select(OrmTopics, this.NextForum());
    }

    [Benchmark, BenchmarkCategory("Page20")]
    public List<Topic> Page20_EF()
    {
        var f = this.NextForum();
        using var ctx = this.data.EfFactory.CreateDbContext();
        return ctx.Topics.AsNoTracking().Where(t => t.ForumId == f).OrderByDescending(t => t.LastPosted).Take(20).ToList();
    }

    // ---------- join + projection ----------
    [Benchmark(Baseline = true), BenchmarkCategory("Join20")]
    public List<TopicRow> Join20_Dapper()
    {
        using var c = new SqliteConnection(this.data.OrmConnectionString);
        return c.Query<TopicRow>(
            "SELECT t.\"Id\", t.\"Title\", t.\"LastPosted\", t.\"NumPosts\", m.\"Name\" AS \"MemberName\" FROM \"Topic\" t INNER JOIN \"Member\" m ON t.\"MemberId\" = m.\"Id\" WHERE t.\"ForumId\" = @f ORDER BY t.\"LastPosted\" DESC LIMIT 20",
            new { f = this.NextForum() }).AsList();
    }

    [Benchmark, BenchmarkCategory("Join20")]
    public List<TopicRow> Join20_OrmLite()
    {
        var f = this.NextForum();
        using var db = this.data.Factory.OpenDbConnection();
        var q = db.From<Topic>()
            .Join<Member>((t, m) => t.MemberId == m.Id)
            .Where(t => t.ForumId == f)
            .OrderByDescending(t => t.LastPosted)
            .Limit(20)
            .Select<Topic, Member>((t, m) => new { t.Id, t.Title, t.LastPosted, t.NumPosts, MemberName = m.Name });
        return db.Select<TopicRow>(q);
    }

    [Benchmark, BenchmarkCategory("Join20")]
    public List<TopicRow> Join20_OrmLite_Compiled()
    {
        using var db = this.data.Factory.OpenDbConnection();
        return db.Select<TopicRow, Topic>(OrmJoin.Bind(db, this.NextForum()));
    }

    [Benchmark, BenchmarkCategory("Join20")]
    public List<TopicRow> Join20_EF()
    {
        var f = this.NextForum();
        using var ctx = this.data.EfFactory.CreateDbContext();
        return ctx.Topics.Where(t => t.ForumId == f)
            .OrderByDescending(t => t.LastPosted)
            .Take(20)
            .Join(ctx.Members, t => t.MemberId, m => m.Id, (t, m) => new TopicRow
                {
                    Id = t.Id, Title = t.Title, LastPosted = t.LastPosted, NumPosts = t.NumPosts, MemberName = m.Name
                }).ToList();
    }

    [Benchmark, BenchmarkCategory("Join20")]
    public List<TopicRow> Join20_EF_Compiled()
    {
        using var ctx = this.data.EfFactory.CreateDbContext();
        return EfPage(ctx, this.NextForum()).ToList();
    }

    // ---------- count ----------
    [Benchmark(Baseline = true), BenchmarkCategory("Count")]
    public long Count_Dapper()
    {
        using var c = new SqliteConnection(this.data.OrmConnectionString);
        return c.ExecuteScalar<long>("SELECT COUNT(*) FROM \"Topic\" WHERE \"ForumId\" = @f", new { f = this.NextForum() });
    }

    [Benchmark, BenchmarkCategory("Count")]
    public long Count_OrmLite()
    {
        var f = this.NextForum();
        using var db = this.data.Factory.OpenDbConnection();
        return db.Count<Topic>(t => t.ForumId == f);
    }

    [Benchmark, BenchmarkCategory("Count")]
    public int Count_EF()
    {
        var f = this.NextForum();
        using var ctx = this.data.EfFactory.CreateDbContext();
        return ctx.Topics.Count(t => t.ForumId == f);
    }

    // ---------- 500 rows ----------
    [Benchmark(Baseline = true), BenchmarkCategory("All500")]
    public List<Topic> All500_Dapper()
    {
        using var c = new SqliteConnection(this.data.OrmConnectionString);
        return c.Query<Topic>("SELECT * FROM \"Topic\" WHERE \"Id\" <= 500").AsList();
    }

    [Benchmark, BenchmarkCategory("All500")]
    public List<Topic> All500_OrmLite()
    {
        using var db = this.data.Factory.OpenDbConnection();
        return db.Select<Topic>(t => t.Id <= 500);
    }

    [Benchmark, BenchmarkCategory("All500")]
    public List<Topic> All500_EF()
    {
        using var ctx = this.data.EfFactory.CreateDbContext();
        return ctx.Topics.AsNoTracking().Where(t => t.Id <= 500).ToList();
    }

    // ---------- async page ----------
    [Benchmark(Baseline = true), BenchmarkCategory("Page20Async")]
    public async Task<List<Topic>> Page20Async_Dapper()
    {
        await using var c = new SqliteConnection(this.data.OrmConnectionString);
        return (await c.QueryAsync<Topic>(
            "SELECT * FROM \"Topic\" WHERE \"ForumId\" = @f ORDER BY \"LastPosted\" DESC LIMIT 20",
            new { f = this.NextForum() })).AsList();
    }

    [Benchmark, BenchmarkCategory("Page20Async")]
    public async Task<List<Topic>> Page20Async_OrmLite()
    {
        var f = this.NextForum();
        using var db = await this.data.Factory.OpenDbConnectionAsync();
        return await db.SelectAsync(db.From<Topic>().Where(t => t.ForumId == f).OrderByDescending(t => t.LastPosted).Limit(20));
    }

    [Benchmark, BenchmarkCategory("Page20Async")]
    public async Task<List<Topic>> Page20Async_EF()
    {
        var f = this.NextForum();
        await using var ctx = this.data.EfFactory.CreateDbContext();
        return await ctx.Topics.AsNoTracking().Where(t => t.ForumId == f).OrderByDescending(t => t.LastPosted).Take(20).ToListAsync();
    }
}
