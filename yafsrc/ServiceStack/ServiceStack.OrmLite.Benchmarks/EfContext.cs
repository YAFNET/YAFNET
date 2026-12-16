namespace ServiceStack.OrmLite.Benchmarks;

using Microsoft.EntityFrameworkCore;

public class BenchContext(DbContextOptions<BenchContext> options) : DbContext(options)
{
    public DbSet<Member> Members => this.Set<Member>();

    public DbSet<Topic> Topics => this.Set<Topic>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Topic>().HasIndex(t => t.ForumId);
    }
}
