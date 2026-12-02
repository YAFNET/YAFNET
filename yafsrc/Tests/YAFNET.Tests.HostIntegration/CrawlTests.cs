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

namespace YAF.Tests.HostIntegration;

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Follows every link of the forum (with test data) as a guest, a member and the admin: no page may fail
/// with a server error or write an error into the event log.
/// </summary>
[TestFixture]
[NonParallelizable]
public partial class CrawlTests : ForumHostTests
{
    /// <summary>
    /// The pages of one kind (the same path with other ids) that are opened.
    /// </summary>
    private const int PagesPerKind = 2;

    /// <summary>
    /// The pages one user opens at most.
    /// </summary>
    private const int MaxPages = 600;

    /// <summary>
    /// Links with side effects or without a page of the forum.
    /// </summary>
    private static readonly string[] SkippedPaths =
    [
        "/Account/Logout", "/Admin/RestartApp", "/api/", "/resource", "/serviceworker", "/manifest", "/Sitemap.xml",
        "/lib/", "/css/", "/js/", "/images/", "/uploads/", "/Content/", "/hubs/", "/host/"
    ];

    private static readonly string[] SkippedExtensions =
        [".css", ".js", ".png", ".jpg", ".jpeg", ".gif", ".svg", ".ico", ".webp", ".json", ".xml", ".woff", ".woff2", ".map"];

    [OneTimeSetUp]
    public async Task CreateTestData()
    {
        await this.RegisterAsync("Member");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await CreateTestDataAsync(admin);

        // the albums are turned off in a new forum
        var (response, _) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/HostSettings",
            "Save",
            new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

#if DEBUG
        // the test data page is only there in debug builds
        this.Scalar("select count(*) from yaf_Topic").Should().BeGreaterThanOrEqualTo(6, "the test data has topics");
        this.Scalar("select count(*) from yaf_PrivateMessage").Should().BeGreaterThanOrEqualTo(3, "the test data has private messages");
#endif
    }

    [Test]
    public async Task Guest_Opens_Every_Linked_Page()
    {
        using var browser = this.Host.CreateBrowser();

        await this.CrawlAsync(browser, "guest");
    }

    [Test]
    [DependsOnTest(nameof(Guest_Opens_Every_Linked_Page), AllowFailure = true)]
    public async Task Member_Opens_Every_Linked_Page()
    {
        using var browser = await this.SignInAsync("Member");

        await this.CrawlAsync(browser, "member");
    }

    [Test]
    [DependsOnTest(nameof(Member_Opens_Every_Linked_Page), AllowFailure = true)]
    public async Task Admin_Opens_Every_Linked_Page()
    {
        using var browser = await this.SignInAsync(HostApplication.AdminName);

        await this.CrawlAsync(browser, "admin");
    }

    [Test]
    [DependsOnTest(nameof(Admin_Opens_Every_Linked_Page), AllowFailure = true)]
    public async Task Member_Submits_Every_Form()
    {
        using var browser = await this.SignInAsync("Member");

        await this.SubmitFormsAsync(browser, "member");
    }

    [Test]
    [DependsOnTest(nameof(Member_Submits_Every_Form), AllowFailure = true)]
    public async Task Admin_Submits_Every_Form()
    {
        using var browser = await this.SignInAsync(HostApplication.AdminName);

        await this.SubmitFormsAsync(browser, "admin");
    }

    /// <summary>
    /// Creates users, a category with forums, topics with posts and private messages with the test data page
    /// of the admin (only in debug builds).
    /// </summary>
    private static async Task CreateTestDataAsync(HttpClient admin)
    {
        using var page = await admin.GetAsync("/Admin/TestData");

        var html = await page.Content.ReadAsStringAsync();

        var token = TokenRegex().Match(html);

        if (page.StatusCode != HttpStatusCode.OK || !token.Success)
        {
            // a release build: the forum of the installation only
            return;
        }

        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups["token"].Value),
            ["Input.UsersNumber"] = "3",
            ["Input.UsersBoardsList"] = "1",
            ["Input.Password"] = "TestUser1234?",
            ["Input.Password2"] = "TestUser1234?",
            ["Input.CategoriesNumber"] = "1",
            ["Input.CategoriesBoardsList"] = "1",
            ["Input.CategoriesForumsNumber"] = "2",
            ["Input.CategoriesTopicsNumber"] = "3",
            ["Input.CategoriesMessagesNumber"] = "4",
            ["Input.PMessagesNumber"] = "3",
            ["Input.PMessagesBoardsList"] = "1",
            ["Input.PMessageText"] = "A [b]private[/b] message",
            ["Input.From"] = HostApplication.AdminName,
            ["Input.To"] = HostApplication.AdminName
        };

        using var content = new FormUrlEncodedContent(form);

        using var response = await admin.PostAsync("/Admin/TestData?handler=CreateTestData", content);

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// Opens the board index and every page linked from the opened pages.
    /// </summary>
    private async Task<Dictionary<string, string>> CrawlAsync(HttpClient browser, string user)
    {
        var pages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var errorsBefore = this.EventLogErrors();

        var queue = new Queue<string>(["/"]);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "/" };
        var kinds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var failures = new List<string>();
        var opened = 0;

        while (queue.Count > 0 && opened < MaxPages)
        {
            var url = queue.Dequeue();

            opened++;

            if (Environment.GetEnvironmentVariable("YAF_CRAWL_LOG") is not null)
            {
                TestContext.Out.WriteLine($"{user} GET {url}");
            }

            using var response = await browser.GetAsync(url);

            if ((int)response.StatusCode >= 500)
            {
                var body = await response.Content.ReadAsStringAsync();

                failures.Add($"{url}: {(int)response.StatusCode} {ErrorTitle(body)}");

                continue;
            }

            if (response.StatusCode != HttpStatusCode.OK
                || response.Content.Headers.ContentType?.MediaType != "text/html")
            {
                continue;
            }

            var html = await response.Content.ReadAsStringAsync();

            pages[url] = html;

            foreach (var href in Links(url, html))
            {
                var link = Normalize(href);

                if (link is null || !seen.Add(link))
                {
                    continue;
                }

                var kind = Kind(link);

                kinds.TryGetValue(kind, out var count);

                if (count >= PagesPerKind)
                {
                    continue;
                }

                kinds[kind] = count + 1;

                queue.Enqueue(link);
            }
        }

        var newErrors = this.EventLogErrors().Except(errorsBefore).ToList();

        TestContext.Out.WriteLine($"{user}: {opened} pages opened, {queue.Count} left");

        failures.Should().BeEmpty($"the {user} gets no server error:{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
        newErrors.Should().BeEmpty($"the pages of the {user} log no error:{Environment.NewLine}{string.Join(Environment.NewLine, newErrors)}");
        opened.Should().BeGreaterThan(10, $"the {user} finds links on the board index");

        return pages;
    }

    /// <summary>
    /// The links of a page, and the parts of the page its script loads (the dialogs of the buttons, the tabs of
    /// Admin > Edit user).
    /// </summary>
    private static IEnumerable<string> Links(string url, string html)
    {
        foreach (Match match in LinkRegex().Matches(html))
        {
            yield return WebUtility.HtmlDecode(match.Groups["href"].Value);
        }

        foreach (Match match in DataUrlRegex().Matches(html))
        {
            yield return WebUtility.HtmlDecode(match.Groups["url"].Value);
        }

        var editUser = EditUserRegex().Match(url);

        if (!editUser.Success)
        {
            yield break;
        }

        foreach (Match match in EditUserTabRegex().Matches(html))
        {
            yield return match.Groups["path"].Value + editUser.Groups["id"].Value;
        }
    }

    /// <summary>
    /// Returns the local path and query of a link of the forum, or null when the link is not opened.
    /// </summary>
    private static string Normalize(string href)
    {
        if (string.IsNullOrWhiteSpace(href) || href.StartsWith('#') || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
            || href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!Uri.TryCreate(new Uri("https://localhost/"), href, out var uri) || uri.Host != "localhost")
        {
            return null;
        }

        var path = uri.AbsolutePath;

        if (SkippedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase))
            || (SkippedExtensions.Any(e => path.EndsWith(e, StringComparison.OrdinalIgnoreCase))
                && !path.StartsWith("/Admin/EditLanguage/", StringComparison.OrdinalIgnoreCase))
            || uri.Query.Contains("handler=", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return path + uri.Query;
    }

    /// <summary>
    /// The kind of a page: the path and the query names, without the ids and names.
    /// </summary>
    private static string Kind(string link)
    {
        var parts = link.Split('?', 2);

        var path = string.Join(
            '/',
            parts[0].Split('/').Select(segment => segment.Length > 0 && char.IsDigit(segment[0]) ? "#" : segment));

        // a user or topic name after an id
        path = NameAfterIdRegex().Replace(path, "/#/*");

        var query = parts.Length > 1
            ? string.Join('&', parts[1].Split('&').Select(p => p.Split('=')[0]).Order())
            : string.Empty;

        return $"{path}?{query}";
    }

    private static string ErrorTitle(string body)
    {
        var title = TitleRegex().Match(body);

        return title.Success ? WebUtility.HtmlDecode(title.Groups["title"].Value).Trim() : body[..Math.Min(body.Length, 300)];
    }

    [GeneratedRegex("""<a\b[^>]*?\bhref="(?<href>[^"]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();

    [GeneratedRegex("""\bdata-url="(?<url>[^"]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex DataUrlRegex();

    [GeneratedRegex("""^/Admin/EditUser/(?<id>\d+)""", RegexOptions.IgnoreCase)]
    private static partial Regex EditUserRegex();

    [GeneratedRegex("""fetch\(\s*"(?<path>[^"]+\?userId=)"\s*\+\s*editUserId""")]
    private static partial Regex EditUserTabRegex();

    [GeneratedRegex("""name="__RequestVerificationToken"[^>]*?value="(?<token>[^"]+)""")]
    private static partial Regex TokenRegex();

    [GeneratedRegex("<title>(?<title>[^<]*)</title>", RegexOptions.IgnoreCase)]
    private static partial Regex TitleRegex();

    [GeneratedRegex("/#/[^/#][^/]*")]
    private static partial Regex NameAfterIdRegex();
}
