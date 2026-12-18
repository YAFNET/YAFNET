namespace YAF.Tests.HostIntegration;

using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

using ServiceStack.OrmLite;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Not a test: profiles the SQL of every page (count, time, repeated statements). Run with YAF_QUERY_PROFILE=path.
/// </summary>
[TestFixture]
[NonParallelizable]
public class QueryProfileTests : ForumHostTests
{
    private static readonly string[] SkippedPaths =
    [
        "/Account/Logout", "/Admin/RestartApp", "/api/", "/resource", "/serviceworker", "/manifest", "/Sitemap.xml",
        "/lib/", "/css/", "/js/", "/images/", "/uploads/", "/Content/", "/hubs/", "/host/", "/Admin/TestData",
        "/Admin/RunSql", "/Admin/Restore", "/Admin/ReIndex", "/Admin/Backup", "/Admin/Pm", "/Admin/Prune", "/Delete",
        "/Admin/Users", "/RssTopic", "/Feed"
    ];

    private static readonly ConcurrentQueue<(string Sql, double Ms)> Statements = new();

    private static readonly ConcurrentDictionary<IDbCommand, long> Started = new();

    [Test]
    public async Task Cpu_Profile()
    {
        var folder = Environment.GetEnvironmentVariable("YAF_CPU_PROFILE");

        if (folder is null)
        {
            Assert.Ignore("set YAF_CPU_PROFILE");
        }

        using var admin = await this.CreateDataAsync();
        using var guest = this.Host.CreateBrowser();
        using var member = await this.SignInAsync("Member");

        var topic = this.Scalar("select min(TopicID) from yaf_Topic where NumPosts >= 15");
        var forum = this.Scalar("select min(ForumID) from yaf_Forum where NumTopics >= 10");

        // the canonical urls (the test server does not follow redirects)
        async Task<string> CanonicalAsync(string url)
        {
            for (var i = 0; i < 5; i++)
            {
                using var response = await guest.GetAsync(url);

                if (response.Headers.Location is null)
                {
                    return url;
                }

                url = response.Headers.Location.IsAbsoluteUri
                          ? response.Headers.Location.PathAndQuery
                          : response.Headers.Location.OriginalString;
            }

            return url;
        }

        var forumUrl = await CanonicalAsync($"/forum/{forum}/x");
        var topicUrl = await CanonicalAsync($"/topic/{topic}/x");
        TestContext.Out.WriteLine($"{forumUrl} {topicUrl}");

        string[] Urls(string user) => user switch
        {
            "admin" => ["/Admin/HostSettings/ServerInfo", "/Admin/HostSettings", "/Admin/BBCodes", "/Admin/EventLog"],
            "member" => [topicUrl],
            _ => ["/", forumUrl, topicUrl]
        };

        async Task RunAsync(HttpClient browser, string user, int times)
        {
            foreach (var url in Urls(user))
            {
                for (var i = 0; i < times; i++)
                {
                    using var response = await browser.GetAsync(url);
                    response.EnsureSuccessStatusCode();
                    await response.Content.ReadAsStringAsync();
                }
            }
        }

        // warm up, then wait for the trace
        await RunAsync(member, "member", 3);
        await RunAsync(guest, "guest", 3);
        await RunAsync(admin, "admin", 3);

        await File.WriteAllTextAsync(Path.Combine(folder, "ready"), Environment.ProcessId.ToString());

        var wait = Stopwatch.StartNew();

        while (!File.Exists(Path.Combine(folder, "go")) && wait.Elapsed < TimeSpan.FromMinutes(5))
        {
            await Task.Delay(200);
        }

        foreach (var (browser, user, times) in new[] { (member, "member", 300) })
        {
            var watch = Stopwatch.StartNew();
            await RunAsync(browser, user, times);
            TestContext.Out.WriteLine($"{user}: {watch.Elapsed.TotalMilliseconds / times / Urls(user).Length:F1} ms per page");
        }

        await File.WriteAllTextAsync(Path.Combine(folder, "done"), "done");

        // the trace needs the process for its rundown (the method names)
        wait.Restart();

        while (!File.Exists(Path.Combine(folder, "end")) && wait.Elapsed < TimeSpan.FromMinutes(5))
        {
            await Task.Delay(200);
        }
    }

    [Test]
    public async Task Query_Plans()
    {
        var output = Environment.GetEnvironmentVariable("YAF_QUERY_PLANS");

        if (output is null)
        {
            Assert.Ignore("set YAF_QUERY_PLANS");
        }

        using var admin = await this.CreateDataAsync();

        var statements = new ConcurrentDictionary<string, (string[] Names, object[] Values, int Count)>();
        Type connectionType = null;
        string connectionString = null;

        OrmLiteConfig.BeforeExecFilter = cmd =>
        {
            connectionType ??= cmd.Connection.GetType();
            connectionString ??= cmd.Connection.ConnectionString;

            var parameters = cmd.Parameters.Cast<IDbDataParameter>().ToArray();

            statements.AddOrUpdate(
                cmd.CommandText,
                _ => (parameters.Select(p => p.ParameterName).ToArray(), parameters.Select(p => p.Value).ToArray(), 1),
                (_, old) => (old.Names, old.Values, old.Count + 1));
        };

        try
        {
            using var guest = this.Host.CreateBrowser();
            using var member = await this.SignInAsync("Member");

            await CrawlAsync(guest, "guest", new StringBuilder());
            await CrawlAsync(member, "member", new StringBuilder());
            await CrawlAsync(admin, "admin", new StringBuilder());
        }
        finally
        {
            OrmLiteConfig.BeforeExecFilter = null;
        }

        using var connection = (IDbConnection)Activator.CreateInstance(connectionType);
        connection.ConnectionString = connectionString;
        connection.Open();

        var report = new StringBuilder();

        foreach (var (sql, (names, values, count)) in statements.OrderByDescending(s => s.Value.Count))
        {
            if (!sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
                && !sql.TrimStart().StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase)
                && !sql.TrimStart().StartsWith("DELETE", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            using var cmd = connection.CreateCommand();
            cmd.CommandText = "EXPLAIN QUERY PLAN " + sql;

            for (var i = 0; i < names.Length; i++)
            {
                var p = cmd.CreateParameter();
                p.ParameterName = names[i];
                p.Value = values[i] ?? DBNull.Value;
                cmd.Parameters.Add(p);
            }

            var plan = new List<string>();

            try
            {
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    plan.Add(reader.GetValue(3)?.ToString());
                }
            }
            catch (Exception ex)
            {
                plan.Add("ERROR " + ex.Message);
            }

            // a full scan of a table (not of an index, not a temp b-tree)
            var scans = plan.Where(p => Regex.IsMatch(p ?? string.Empty, @"^SCAN (?!.*USING (COVERING )?INDEX)")).ToList();

            if (scans.Count == 0)
            {
                continue;
            }

            report.AppendLine($"### x{count}: {string.Join(" | ", scans)}");
            report.AppendLine(sql.Length > 1500 ? sql[..1500] : sql);
            report.AppendLine("  PLAN: " + string.Join(" / ", plan));
            report.AppendLine();
        }

        await File.WriteAllTextAsync(output, report.ToString());
    }

    [Test]
    public async Task Profile_Pages()
    {
        var output = Environment.GetEnvironmentVariable("YAF_QUERY_PROFILE");

        if (output is null)
        {
            Assert.Ignore("set YAF_QUERY_PROFILE");
        }

        using var admin = await this.CreateDataAsync();



        OrmLiteConfig.BeforeExecFilter = cmd => Started[cmd] = Stopwatch.GetTimestamp();
        OrmLiteConfig.AfterExecFilter = cmd =>
        {
            var ms = Started.TryRemove(cmd, out var start) ? Stopwatch.GetElapsedTime(start).TotalMilliseconds : 0;
            Statements.Enqueue((cmd.CommandText, ms));
        };

        var report = new StringBuilder();

        try
        {
            using var guest = this.Host.CreateBrowser();
            using var member = await this.SignInAsync("Member");

            await CrawlAsync(guest, "guest", report);
            await CrawlAsync(member, "member", report);
            await CrawlAsync(admin, "admin", report);
        }
        finally
        {
            OrmLiteConfig.BeforeExecFilter = null;
            OrmLiteConfig.AfterExecFilter = null;
        }

        await File.WriteAllTextAsync(output, report.ToString());
    }

    [Test]
    public async Task Resolve_Count()
    {
        var output = Environment.GetEnvironmentVariable("YAF_RESOLVE_COUNT");

        if (output is null)
        {
            Assert.Ignore("set YAF_RESOLVE_COUNT");
        }

        using var admin = await this.CreateDataAsync();
        using var guest = this.Host.CreateBrowser();

        var root = YAF.Core.GlobalContainer.AutoFacContainer;
        long count = 0;
        var byService = new ConcurrentDictionary<string, int>();
        var byCaller = new ConcurrentDictionary<string, int>();

        static string Caller()
        {
            foreach (var frame in new StackTrace(2).GetFrames())
            {
                var method = frame.GetMethod();
                var type = method?.DeclaringType;

                if (type?.FullName is null || type.FullName.StartsWith("Autofac") || type.FullName.StartsWith("System")
                    || type.FullName.Contains("ServiceLocator") || type.FullName.Contains("ServiceProvider")
                    || type.FullName.StartsWith("Microsoft.Extensions.DependencyInjection") || type.Name.StartsWith("<"))
                {
                    continue;
                }

                return $"{type.FullName}.{method.Name}";
            }

            return "?";
        }

        void Hook(Autofac.ILifetimeScope scope)
        {
            scope.ResolveOperationBeginning += (_, e) =>
            {
                Interlocked.Increment(ref count);
                var caller = Caller();
                e.ResolveOperation.ResolveRequestBeginning += (_, r) =>
                {
                    byService.AddOrUpdate(r.RequestContext.Service.Description, 1, (_, v) => v + 1);
                    byCaller.AddOrUpdate($"{r.RequestContext.Service.Description.Split(",")[0]} <- {caller}", 1, (_, v) => v + 1);
                };
            };
            scope.ChildLifetimeScopeBeginning += (_, e) => Hook(e.LifetimeScope);
        }

        Hook(root);

        var report = new StringBuilder();

        var topicId = this.Scalar("select min(TopicID) from yaf_Topic where NumPosts >= 15");
        string topicUrl;

        topicUrl = $"/Posts/{topicId}/topic";

        for (var i = 0; i < 5; i++)
        {
            using var redirect = await admin.GetAsync(topicUrl);

            if (redirect.Headers.Location is null)
            {
                break;
            }

            topicUrl = redirect.Headers.Location.OriginalString;
        }

        foreach (var (browser, url) in new[] { (guest, "/"), (admin, topicUrl), (admin, "/Admin/Admin") })
        {
            (await browser.GetAsync(url)).Dispose();
            Interlocked.Exchange(ref count, 0);
            byService.Clear();
            byCaller.Clear();
            using var response = await browser.GetAsync(url);
            report.AppendLine($"{url} ({(int)response.StatusCode}): {Interlocked.Read(ref count)} resolve operations");

            foreach (var (c, n) in byCaller.OrderByDescending(x => x.Value).Take(40))
            {
                report.AppendLine($"   {n,5}  {c}");
            }

            report.AppendLine("  by service:");

            foreach (var (service, n) in byService.OrderByDescending(x => x.Value).Take(30))
            {
                report.AppendLine($"   {n,5}  {service}");
            }
        }

        var watch = Stopwatch.StartNew();

        for (var i = 0; i < 100_000; i++)
        {
            Autofac.ResolutionExtensions.Resolve<YAF.Core.Context.BoardContext>(root);
        }

        report.AppendLine($"BoardContext.Current: {watch.Elapsed.TotalMilliseconds * 1000 / 100_000:F2} µs");

        await File.WriteAllTextAsync(output, report.ToString());
    }

    [Test]
    public async Task Profile_Topic_Page()
    {
        var output = Environment.GetEnvironmentVariable("YAF_TOPIC_PROFILE");

        if (output is null)
        {
            Assert.Ignore("set YAF_TOPIC_PROFILE");
        }

        using var admin = await this.CreateDataAsync();
        using var guest = this.Host.CreateBrowser();
        using var member = await this.SignInAsync("Member");

        var topic = this.Scalar("select min(TopicID) from yaf_Topic where NumPosts >= 15");
        var url = $"/topic/{topic}/x";

        for (var i = 0; i < 5; i++)
        {
            using var redirect = await guest.GetAsync(url);

            if (redirect.Headers.Location is null)
            {
                break;
            }

            url = redirect.Headers.Location.IsAbsoluteUri ? redirect.Headers.Location.PathAndQuery : redirect.Headers.Location.OriginalString;
        }

        OrmLiteConfig.BeforeExecFilter = cmd => Started[cmd] = Stopwatch.GetTimestamp();
        OrmLiteConfig.AfterExecFilter = cmd =>
        {
            var ms = Started.TryRemove(cmd, out var start) ? Stopwatch.GetElapsedTime(start).TotalMilliseconds : 0;
            Statements.Enqueue((cmd.CommandText, ms));
        };

        var report = new StringBuilder($"{url}\n");

        try
        {
            foreach (var (browser, user) in new[] { (guest, "guest"), (member, "member"), (admin, "admin") })
            {
                for (var i = 0; i < 3; i++)
                {
                    (await browser.GetAsync(url)).Dispose();
                }

                var times = new List<double>();
                (string Sql, double Ms)[] statements = [];
                var size = 0;

                for (var i = 0; i < 7; i++)
                {
                    await Task.Delay(50);
                    Statements.Clear();
                    var watch = Stopwatch.StartNew();
                    using var response = await browser.GetAsync(url);
                    var html = await response.Content.ReadAsStringAsync();
                    times.Add(watch.Elapsed.TotalMilliseconds);
                    statements = Statements.ToArray();
                    size = html.Length;
                }

                times.Sort();
                report.AppendLine($"### {user} median={times[3]:F1}ms min={times[0]:F1}ms queries={statements.Length} sql={statements.Sum(x => x.Ms):F1}ms html={size}");

                foreach (var (sql, ms) in statements)
                {
                    report.AppendLine($"  {ms,6:F2}ms {Short(sql)}");
                }
            }
        }
        finally
        {
            OrmLiteConfig.BeforeExecFilter = null;
            OrmLiteConfig.AfterExecFilter = null;
        }

        await File.WriteAllTextAsync(output, report.ToString());
    }

    [Test]
    public async Task Profile_Admin_Pages()
    {
        var output = Environment.GetEnvironmentVariable("YAF_ADMIN_PROFILE");

        if (output is null)
        {
            Assert.Ignore("set YAF_ADMIN_PROFILE");
        }

        using var admin = await this.CreateDataAsync();

        OrmLiteConfig.BeforeExecFilter = cmd => Started[cmd] = Stopwatch.GetTimestamp();
        OrmLiteConfig.AfterExecFilter = cmd =>
        {
            var ms = Started.TryRemove(cmd, out var start) ? Stopwatch.GetElapsedTime(start).TotalMilliseconds : 0;
            Statements.Enqueue((cmd.CommandText, ms));
        };

        var report = new StringBuilder();
        var times = new List<(string Url, double Ms, int Queries)>();

        try
        {
            string[] skipped =
            [
                "/Admin/RestartApp", "/Admin/TestData", "/Admin/RunSql", "/Admin/Restore", "/Admin/ReIndex",
                "/Admin/Prune", "/Delete", "handler=", "/Admin/Backup?", "Logout"
            ];

            var queue = new Queue<string>(["/Admin/Admin"]);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "/Admin/Admin" };
            var kinds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            while (queue.Count > 0 && seen.Count < 300)
            {
                var url = queue.Dequeue();

                await MeasureAsync(admin, url);

                // warm: the median of 5
                var runs = new List<(double Ms, int Queries, string Summary, string Html)>();

                for (var i = 0; i < 5; i++)
                {
                    var watch = Stopwatch.StartNew();
                    var (summary, html) = await MeasureAsync(admin, url);
                    runs.Add((watch.Elapsed.TotalMilliseconds, Statements.Count, summary, html));
                }

                var median = runs.OrderBy(r => r.Ms).ElementAt(2);
                times.Add((url, median.Ms, median.Queries));
                report.AppendLine($"### admin {url} | {median.Summary}");

                if (median.Html is null)
                {
                    continue;
                }

                foreach (Match match in Regex.Matches(median.Html, "href=\"(/Admin/[^\"#]*)\""))
                {
                    var link = System.Net.WebUtility.HtmlDecode(match.Groups[1].Value);

                    if (skipped.Any(p => link.Contains(p, StringComparison.OrdinalIgnoreCase))
                        || Path.HasExtension(link.Split('?')[0]))
                    {
                        continue;
                    }

                    var kind = Regex.Replace(link, @"\d+", "#");

                    if (kinds.GetValueOrDefault(kind) >= 1 || !seen.Add(link))
                    {
                        continue;
                    }

                    kinds[kind] = 1;
                    queue.Enqueue(link);
                }
            }
        }
        finally
        {
            OrmLiteConfig.BeforeExecFilter = null;
            OrmLiteConfig.AfterExecFilter = null;
        }

        var top = string.Join(
            "\n",
            times.OrderByDescending(t => t.Ms).Select(t => $"{t.Ms,8:F1} ms {t.Queries,4} q  {t.Url}"));

        await File.WriteAllTextAsync(output, $"{top}\n\n{report}");
    }

    private async Task<HttpClient> CreateDataAsync()
    {
        await this.RegisterAsync("Member");

        // creating the test data takes minutes
        var admin = this.Host.CreateBrowser();
        admin.Timeout = TimeSpan.FromMinutes(30);
        (await admin.PostAsync($"/host/login?name={HostApplication.AdminName}", null)).EnsureSuccessStatusCode();
        var dataWatch = Stopwatch.StartNew();

        var (page, _) = await HtmlForms.GetAsync(admin, "/Admin/TestData");
        page.StatusCode.Should().Be(HttpStatusCode.OK);

        var (created, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/TestData",
            "CreateTestData",
            new Dictionary<string, string>
            {
                ["Input.UsersNumber"] = "30",
                ["Input.UsersBoardsList"] = "1",
                ["Input.CategoriesNumber"] = "3",
                ["Input.CategoriesBoardsList"] = "1",
                ["Input.CategoriesForumsNumber"] = "4",
                ["Input.CategoriesTopicsNumber"] = "10",
                ["Input.CategoriesMessagesNumber"] = "15",
                ["Input.PMessagesNumber"] = "20",
                ["Input.PMessagesBoardsList"] = "1",
                ["Input.PMessageText"] = "A [b]private[/b] message",
                ["Input.From"] = HostApplication.AdminName,
                ["Input.To"] = HostApplication.AdminName
            });

        created.StatusCode.Should().Be(HttpStatusCode.OK, body);
        TestContext.Out.WriteLine($"test data {dataWatch.Elapsed.TotalSeconds:F0}s, posts: {this.Scalar("select count(*) from yaf_Message")}");

        return admin;
    }

    private static async Task CrawlAsync(HttpClient browser, string user, StringBuilder report)
    {
        var queue = new Queue<string>(["/"]);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "/" };
        var kinds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        while (queue.Count > 0 && seen.Count < 400)
        {
            var url = queue.Dequeue();

            // cold, then warm
            var (_, html) = await MeasureAsync(browser, url);
            var (warm, _) = await MeasureAsync(browser, url);

            report.AppendLine($"### {user} {url} | {warm}");

            if (html is null)
            {
                continue;
            }

            foreach (Match match in Regex.Matches(html, "href=\"(/[^\"#]*)\""))
            {
                var link = System.Net.WebUtility.HtmlDecode(match.Groups[1].Value);

                if (SkippedPaths.Any(p => link.Contains(p, StringComparison.OrdinalIgnoreCase))
                    || Path.HasExtension(link.Split('?')[0]))
                {
                    continue;
                }

                var kind = Regex.Replace(link, @"\d+", "#");
                kind = Regex.Replace(kind, @"/[^/?]+-[^/?]+$", "/slug");

                if (kinds.GetValueOrDefault(kind) >= 2 || !seen.Add(link))
                {
                    continue;
                }

                kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
                queue.Enqueue(link);
            }
        }
    }

    private static async Task<(string Summary, string Html)> MeasureAsync(HttpClient browser, string url)
    {
        // background tasks may still write
        await Task.Delay(20);
        Statements.Clear();

        var watch = Stopwatch.StartNew();

        using var response = await browser.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();

        watch.Stop();

        var statements = Statements.ToArray();

        var repeated = statements.GroupBy(s => Regex.Replace(s.Sql, @"\s+", " "))
            .Where(g => g.Count() > 1)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => $"{g.Count()}x {g.Sum(s => s.Ms):F1}ms {Short(g.Key)}");

        var slowest = statements.OrderByDescending(s => s.Ms).Take(3)
            .Select(s => $"{s.Ms:F1}ms {Short(s.Sql)}");

        var summary =
            $"{(int)response.StatusCode} queries={statements.Length} sql={statements.Sum(s => s.Ms):F1}ms total={watch.Elapsed.TotalMilliseconds:F0}ms\n"
            + string.Join("\n", repeated.Select(r => "  R " + r)) + "\n"
            + string.Join("\n", slowest.Select(r => "  S " + r));

        return (summary,
            response.Content.Headers.ContentType?.MediaType == "text/html" ? html : null);
    }

    private static string Short(string sql)
    {
        sql = Regex.Replace(sql, @"\s+", " ");
        return sql.Length > 400 ? sql[..400] : sql;
    }
}
