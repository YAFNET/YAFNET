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

namespace YAF.Tests.HostIntegration;

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The forum in an area of a site (BoardConfiguration:Area, the package YAFNET.RazorPages): its pages are at
/// /Forums/..., there are no forum pages in the root.
/// </summary>
[TestFixture]
[NonParallelizable]
public partial class AreaTests : ForumHostTests
{
    /// <summary>
    /// The pages one user opens at most.
    /// </summary>
    private const int MaxPages = 600;

    protected override string Area => "Forums";

    [OneTimeSetUp]
    public Task RegisterMember() => this.RegisterAsync("Member");

    /// <summary>
    /// Every link, picture, script and dialog of the opened pages is there: a link without the area is not found.
    /// </summary>
    [TestCase(null)]
    [TestCase("Member")]
    [TestCase(HostApplication.AdminName)]
    public async Task Every_Link_Is_Found(string user)
    {
        using var browser = user is null ? this.Host.CreateBrowser() : await this.SignInAsync(user);

        var queue = new Queue<(string Url, string From)>([("/Forums", string.Empty)]);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "/Forums" };
        var failures = new List<string>();
        var opened = 0;

        while (queue.Count > 0 && opened < MaxPages)
        {
            var (url, from) = queue.Dequeue();

            opened++;

            using var response = await browser.GetAsync(url);

            if (response.StatusCode == HttpStatusCode.NotFound || (int)response.StatusCode >= 500)
            {
                failures.Add($"{(int)response.StatusCode} {url} (on {from})");
            }

            if (response.Content.Headers.ContentType?.MediaType != "text/html")
            {
                continue;
            }

            foreach (var link in Links(url, await response.Content.ReadAsStringAsync()))
            {
                // one page of each kind
                if (seen.Add(NumberRegex().Replace(link, "0")))
                {
                    queue.Enqueue((link, url));
                }
            }
        }

        TestContext.Out.WriteLine($"{user ?? "guest"}: {opened} opened, {queue.Count} left");

        failures.Should().BeEmpty();
        opened.Should().BeGreaterThan(50);
        this.EventLogErrors().Should().BeEmpty();
    }

    [TestCase("/Forums/NoSuchPage")]
    [TestCase("/NoSuchPage")]
    public async Task Unknown_Page_Shows_The_Error_Page(string url)
    {
        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        HtmlForms.PageMessages(await response.Content.ReadAsStringAsync()).Should().Contain("404");
    }

    [Test]
    public async Task Guest_Is_Sent_To_The_Login_Of_The_Forum()
    {
        using var browser = this.Host.CreateBrowser();

        // a page of the forum, and an action (e.g. of a member whose login has expired)
        using var page = await browser.GetAsync("/Forums/MyAccount");
        using var action = await browser.PostAsync("/Posts/MarkUnread/1", null);

        page.Headers.Location?.ToString().Should().StartWith("/Forums/Account/Login");

        action.StatusCode.Should().Be(HttpStatusCode.Redirect);
        action.Headers.Location!.PathAndQuery.Should().StartWith("/Forums/Account/Login?ReturnUrl=");

        using var login = await browser.GetAsync(action.Headers.Location);

        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static IEnumerable<string> Links(string page, string html)
    {
        foreach (Match match in LinkRegex().Matches(html))
        {
            var href = WebUtility.HtmlDecode(match.Groups["url"].Value);

            if (href.Length == 0 || href[0] == '#'
                || !Uri.TryCreate(new Uri(new Uri("https://localhost/"), page), href, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps || uri.Host != "localhost"
                || uri.AbsolutePath.Contains("Logout") || uri.AbsolutePath.Contains("RestartApp")
                || uri.Query.Contains("handler="))
            {
                continue;
            }

            yield return uri.PathAndQuery;
        }
    }

    [GeneratedRegex("""\b(href|src|data-url)="(?<url>[^"]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberRegex();
}
