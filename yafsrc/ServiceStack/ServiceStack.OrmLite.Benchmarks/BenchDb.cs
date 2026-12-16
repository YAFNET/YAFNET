namespace ServiceStack.OrmLite.Benchmarks;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

using ServiceStack.OrmLite.Sqlite;

/// <summary>
/// Two shared in-memory SQLite databases (no disk I/O, only ORM + driver cost) with the same rows,
/// one created and filled by OrmLite, one by EF Core, each ORM reads the dates in its own format.
/// </summary>
public sealed class BenchDb : IDisposable
{
    public const int Members = 1000;
    public const int Forums = 50;
    public const int Topics = 10000;

    private readonly SqliteConnection ormKeepAlive;
    private readonly SqliteConnection efKeepAlive;

    public BenchDb()
    {
        var id = Guid.NewGuid().ToString("N");
        this.OrmConnectionString = $"Data Source=orm{id};Mode=Memory;Cache=Shared";
        this.EfConnectionString = $"Data Source=ef{id};Mode=Memory;Cache=Shared";

        this.ormKeepAlive = new SqliteConnection(this.OrmConnectionString);
        this.ormKeepAlive.Open();
        this.efKeepAlive = new SqliteConnection(this.EfConnectionString);
        this.efKeepAlive.Open();

        this.Factory = new OrmLiteConnectionFactory(this.OrmConnectionString, SqliteOrmLiteDialectProvider.Instance);

        var options = new DbContextOptionsBuilder<BenchContext>()
            .UseSqlite(this.EfConnectionString)
            .Options;
        this.EfFactory = new PooledDbContextFactory<BenchContext>(options);

        var members = Enumerable.Range(1, Members).Select(i => new Member
            {
                Name = "member" + i, Email = $"member{i}@example.com", Joined = new DateTime(2020, 1, 1).AddHours(i), NumPosts = i % 300, Flags = i % 4
            }).ToList();
        var topics = Enumerable.Range(1, Topics).Select(i => new Topic
            {
                ForumId = (i % Forums) + 1,
                MemberId = (i % Members) + 1,
                Title = "Topic number " + i,
                Description = i % 3 == 0 ? null : "Description of topic " + i,
                Posted = new DateTime(2021, 1, 1).AddMinutes(i * 7),
                LastPosted = new DateTime(2021, 1, 1).AddMinutes(i * 11),
                Views = i * 3,
                NumPosts = i % 50,
                Flags = i % 8
            }).ToList();

        using (var db = this.Factory.OpenDbConnection())
        {
            db.CreateTable<Member>();
            db.CreateTable<Topic>();
            using var trans = db.OpenTransaction();
            db.InsertAll(members);
            db.InsertAll(topics);
            trans.Commit();
        }

        foreach (var m in members)
        {
            m.Id = 0;
        }

        foreach (var t in topics)
        {
            t.Id = 0;
        }

        using (var ctx = this.EfFactory.CreateDbContext())
        {
            ctx.Database.EnsureCreated();
            ctx.Members.AddRange(members);
            ctx.Topics.AddRange(topics);
            ctx.SaveChanges();
        }
    }

    public string OrmConnectionString { get; }

    public string EfConnectionString { get; }

    public OrmLiteConnectionFactory Factory { get; }

    public PooledDbContextFactory<BenchContext> EfFactory { get; }

    public void Dispose()
    {
        this.ormKeepAlive.Dispose();
        this.efKeepAlive.Dispose();
    }
}
