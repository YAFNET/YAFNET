namespace ServiceStack.OrmLite.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

using Dapper;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Inserts and updates: one row (with the new id), a single column update by id, a batch of 100 rows.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class WriteBenchmarks
{
    private BenchDb data = null!;
    private int i;

    [GlobalSetup]
    public void Setup() => this.data = new BenchDb();

    [GlobalCleanup]
    public void Cleanup() => this.data.Dispose();

    private static Topic NewTopic(int i) => new()
        {
            ForumId = (i % BenchDb.Forums) + 1,
            MemberId = (i % BenchDb.Members) + 1,
            Title = "New topic " + i,
            Description = "Description",
            Posted = DateTime.UtcNow,
            LastPosted = DateTime.UtcNow,
            Views = 0,
            NumPosts = 1
        };

    private int NextId() => (this.i++ % BenchDb.Topics) + 1;

    // ---------- insert one ----------
    [Benchmark(Baseline = true), BenchmarkCategory("Insert")]
    public long Insert_Dapper()
    {
        var t = NewTopic(this.i++);
        using var c = new SqliteConnection(this.data.OrmConnectionString);
        return c.ExecuteScalar<long>(
            "INSERT INTO \"Topic\" (\"ForumId\",\"MemberId\",\"Title\",\"Description\",\"Posted\",\"LastPosted\",\"Views\",\"NumPosts\",\"Flags\") VALUES (@ForumId,@MemberId,@Title,@Description,@Posted,@LastPosted,@Views,@NumPosts,@Flags); SELECT last_insert_rowid()",
            t);
    }

    [Benchmark, BenchmarkCategory("Insert")]
    public long Insert_OrmLite()
    {
        var t = NewTopic(this.i++);
        using var db = this.data.Factory.OpenDbConnection();
        return db.Insert(t, selectIdentity: true);
    }

    [Benchmark, BenchmarkCategory("Insert")]
    public int Insert_EF()
    {
        var t = NewTopic(this.i++);
        using var ctx = this.data.EfFactory.CreateDbContext();
        ctx.Topics.Add(t);
        ctx.SaveChanges();
        return t.Id;
    }

    // ---------- update one column ----------
    [Benchmark(Baseline = true), BenchmarkCategory("UpdateOnly")]
    public int UpdateOnly_Dapper()
    {
        var id = this.NextId();
        using var c = new SqliteConnection(this.data.OrmConnectionString);
        return c.Execute("UPDATE \"Topic\" SET \"Views\" = @v WHERE \"Id\" = @id", new { v = this.i, id });
    }

    [Benchmark, BenchmarkCategory("UpdateOnly")]
    public int UpdateOnly_OrmLite()
    {
        var id = this.NextId();
        var v = this.i;
        using var db = this.data.Factory.OpenDbConnection();
        return db.UpdateOnly(() => new Topic { Views = v }, t => t.Id == id);
    }

    [Benchmark, BenchmarkCategory("UpdateOnly")]
    public int UpdateOnly_EF()
    {
        var id = this.NextId();
        var v = this.i;
        using var ctx = this.data.EfFactory.CreateDbContext();
        return ctx.Topics.Where(t => t.Id == id).ExecuteUpdate(s => s.SetProperty(t => t.Views, v));
    }

    // ---------- update a whole entity (read, change, save) ----------
    [Benchmark, BenchmarkCategory("ReadUpdate")]
    public int ReadUpdate_OrmLite()
    {
        var id = this.NextId();
        using var db = this.data.Factory.OpenDbConnection();
        var t = db.SingleById<Topic>(id);
        t.Views++;
        return db.Update(t);
    }

    [Benchmark, BenchmarkCategory("ReadUpdate")]
    public int ReadUpdate_EF()
    {
        var id = this.NextId();
        using var ctx = this.data.EfFactory.CreateDbContext();
        var t = ctx.Topics.First(x => x.Id == id);
        t.Views++;
        return ctx.SaveChanges();
    }

    // ---------- insert 100 in a transaction ----------
    [Benchmark, BenchmarkCategory("Insert100")]
    public void Insert100_OrmLite()
    {
        var list = Enumerable.Range(this.i, 100).Select(NewTopic).ToList();
        this.i += 100;
        using var db = this.data.Factory.OpenDbConnection();
        db.InsertAll(list);
    }

    [Benchmark, BenchmarkCategory("Insert100")]
    public void Insert100_EF()
    {
        var list = Enumerable.Range(this.i, 100).Select(NewTopic).ToList();
        this.i += 100;
        using var ctx = this.data.EfFactory.CreateDbContext();
        ctx.Topics.AddRange(list);
        ctx.SaveChanges();
    }
}
