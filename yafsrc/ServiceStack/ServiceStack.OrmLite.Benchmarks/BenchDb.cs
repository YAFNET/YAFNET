namespace ServiceStack.OrmLite.Benchmarks;

using System.Data.Common;

using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

using ServiceStack.OrmLite.Sqlite;
using ServiceStack.OrmLite.SqlServer;

/// <summary>
/// Two shared in-memory SQLite databases (no disk I/O, only ORM + driver cost) with the same rows,
/// one created and filled by OrmLite, one by EF Core, each ORM reads the dates in its own format.
/// </summary>
public sealed class BenchDb : IDisposable
{
    public const int Members = 1000;
    public const int Forums = 50;
    public const int Topics = 10000;

    /// <summary>
    /// The SQL Server of ORMBENCH_DB=SqlServer: LocalDB, with one database for OrmLite and one for EF Core, the tables are created again by each setup.
    /// </summary>
    private const string SqlServer = @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true";

    private readonly SqliteConnection? ormKeepAlive;
    private readonly SqliteConnection? efKeepAlive;

    public BenchDb()
    {
        if (IsSqlServer)
        {
            this.OrmConnectionString = CreateSqlServerDatabase("OrmBenchOrmLite");
            this.EfConnectionString = CreateSqlServerDatabase("OrmBenchEf");

            // the dialect of YAF (datetime columns), EF Core creates datetime2 columns
            this.Factory = new OrmLiteConnectionFactory(this.OrmConnectionString, SqlServer2012Dialect.Provider);

            this.EfFactory = new PooledDbContextFactory<BenchContext>(
                new DbContextOptionsBuilder<BenchContext>().UseSqlServer(this.EfConnectionString).Options);
        }
        else
        {
            var id = Guid.NewGuid().ToString("N");
            this.OrmConnectionString = $"Data Source=orm{id};Mode=Memory;Cache=Shared";
            this.EfConnectionString = $"Data Source=ef{id};Mode=Memory;Cache=Shared";

            this.ormKeepAlive = new SqliteConnection(this.OrmConnectionString);
            this.ormKeepAlive.Open();
            this.efKeepAlive = new SqliteConnection(this.EfConnectionString);
            this.efKeepAlive.Open();

            this.Factory = new OrmLiteConnectionFactory(this.OrmConnectionString, SqliteOrmLiteDialectProvider.Instance);

            this.EfFactory = new PooledDbContextFactory<BenchContext>(
                new DbContextOptionsBuilder<BenchContext>().UseSqlite(this.EfConnectionString).Options);
        }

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
            db.DropAndCreateTable<Member>();
            db.DropAndCreateTable<Topic>();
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
            if (IsSqlServer)
            {
                ctx.Database.ExecuteSqlRaw("DROP TABLE IF EXISTS [Topic]; DROP TABLE IF EXISTS [Member];");
                ctx.GetService<IRelationalDatabaseCreator>().CreateTables();
            }
            else
            {
                ctx.Database.EnsureCreated();
            }

            ctx.Members.AddRange(members);
            ctx.Topics.AddRange(topics);
            ctx.SaveChanges();
        }
    }

    /// <summary>
    /// Whether the benchmarks run on SQL Server (ORMBENCH_DB=SqlServer) instead of SQLite.
    /// </summary>
    public static bool IsSqlServer { get; } =
        string.Equals(Environment.GetEnvironmentVariable("ORMBENCH_DB"), "SqlServer", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The SQL of the id of the inserted row, for Dapper.
    /// </summary>
    public static string LastInsertId => IsSqlServer ? "SELECT CAST(SCOPE_IDENTITY() AS bigint)" : "SELECT last_insert_rowid()";

    public string OrmConnectionString { get; }

    public string EfConnectionString { get; }

    public OrmLiteConnectionFactory Factory { get; }

    public PooledDbContextFactory<BenchContext> EfFactory { get; }

    /// <summary>
    /// The first 20 rows of a SELECT, for Dapper.
    /// </summary>
    public static string Top20(string select) =>
        IsSqlServer ? "SELECT TOP 20 " + select["SELECT ".Length..] : select + " LIMIT 20";

    /// <summary>
    /// A connection of the driver to the database of OrmLite, for Dapper.
    /// </summary>
    public DbConnection RawConnection() =>
        IsSqlServer ? new SqlConnection(this.OrmConnectionString) : new SqliteConnection(this.OrmConnectionString);

    public void Dispose()
    {
        this.ormKeepAlive?.Dispose();
        this.efKeepAlive?.Dispose();
    }

    private static string CreateSqlServerDatabase(string name)
    {
        using (var master = new SqlConnection(SqlServer + ";Database=master"))
        {
            master.Open();
            using var cmd = master.CreateCommand();
            cmd.CommandText = $"IF DB_ID('{name}') IS NULL CREATE DATABASE [{name}]";
            cmd.ExecuteNonQuery();
        }

        return SqlServer + ";Database=" + name;
    }
}
