using System.Text.Json;

using BenchmarkDotNet.Running;

using ServiceStack.OrmLite;
using ServiceStack.OrmLite.Benchmarks;

if (args.Length > 0 && args[0] == "--verify")
{
    // the compiled row reader must give the same rows as the converters
    var b = new ReadBenchmarks();
    b.Setup();
    string Snapshot() => JsonSerializer.Serialize(new object[]
        {
            b.All500_OrmLite(), b.ById_OrmLite(), b.ById_OrmLite_Where(), b.Page20_OrmLite(), b.Join20_OrmLite(),
            b.Page20Async_OrmLite().GetAwaiter().GetResult(), b.ById_OrmLite_Compiled(), b.Page20_OrmLite_Compiled(), b.Join20_OrmLite_Compiled()
        });
    OrmLiteConfig.DisableRowMaterializer = true;
    var slow = Snapshot();
    OrmLiteConfig.DisableRowMaterializer = false;
    b = new ReadBenchmarks();
    b.Setup();
    var fast = Snapshot();
    // the join gives the same rows compiled and not compiled
    var b2 = new ReadBenchmarks();
    b2.Setup();
    var j1 = JsonSerializer.Serialize(b2.Join20_OrmLite());
    var b3 = new ReadBenchmarks();
    b3.Setup();
    var j2 = JsonSerializer.Serialize(b3.Join20_OrmLite_Compiled());
    Console.WriteLine(j1 == j2 ? "JOIN SAME" : "JOIN DIFFERENT\n" + j1 + "\n" + j2);
    Console.WriteLine(slow == fast ? $"SAME ({slow.Length} chars)" : "DIFFERENT");
    if (slow != fast)
    {
        File.WriteAllText("slow.json", slow);
        File.WriteAllText("fast.json", fast);
    }

    // NULL in the column of a non-nullable int (LEFT JOIN without a match)
    using (var db = new BenchDb())
    using (var c = db.Factory.OpenDbConnection())
    {
        const string Sql = "SELECT t.\"Id\", t.\"Title\", t.\"LastPosted\", m.\"NumPosts\" AS \"NumPosts\", m.\"Name\" AS \"MemberName\" FROM \"Topic\" t LEFT JOIN \"Member\" m ON m.\"Id\" = t.\"MemberId\" + (CASE WHEN t.\"Id\" % 2 = 0 THEN 100000 ELSE 0 END) WHERE t.\"Id\" <= 6 ORDER BY t.\"Id\"";
        for (var run = 0; run < 3; run++)
        {
            var rows = c.Select<TopicRow>(Sql);
            Console.WriteLine(string.Join(" | ", rows.Select(r => $"{r.Id}:{r.NumPosts}:{r.MemberName ?? "null"}")));
        }
    }

    return;
}

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
