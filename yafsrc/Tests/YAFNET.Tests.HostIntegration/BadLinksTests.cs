/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.RazorPages.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Opens every page and calls every handler of the forum with links that do not fit: without an id, with unknown, negative
/// and unreadable ids and with the id of only one of the topic, the forum, the message or the user (an old link, a deleted post, a crawler). The
/// pages can refuse them or show their list, but no one fails with a server error.
/// </summary>
[TestFixture]
[NonParallelizable]
public partial class BadLinksTests : ForumHostTests
{
    /// <summary>
    /// The pages that end the login or the application.
    /// </summary>
    private static readonly string[] SkippedPages = ["/Account/Logout", "/Admin/RestartApp", "/Profile/DeleteAccount", "/Admin/ReIndex"];

    private Dictionary<string, string>[] links;

    private int address;

    [OneTimeSetUp]
    public async Task CreateLinks()
    {
        var userId = await this.RegisterAsync("BadLinkMember");

        var topic = this.Scalar("select min(TopicID) from yaf_Topic");

        topic.Should().BePositive("the installation has a topic");

        var forum = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topic}");
        var message = this.Scalar($"select min(MessageID) from yaf_Message where TopicID = {topic}");

        this.links =
        [
            [],
            Ids("999999"),
            Ids("-1"),
            Ids("abc"),
            new() { ["t"] = $"{topic}" },
            new() { ["f"] = $"{forum}" },
            new() { ["m"] = $"{message}" },
            new() { ["u"] = $"{userId}" },
            new() { ["t"] = $"{topic}", ["m"] = "999999", ["f"] = "999999" },
            new() { ["t"] = "999999", ["m"] = $"{message}", ["f"] = $"{forum}" }
        ];
    }

    [TestCase("guest")]
    [TestCase("member")]
    [TestCase("admin")]
    public async Task No_Page_Fails(string user)
    {
        var loader = this.Host.App.Services.GetRequiredService<PageLoader>();
        var pages = this.Host.App.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<PageActionDescriptor>().DistinctBy(p => p.ViewEnginePath)
            .Where(p => !SkippedPages.Contains(p.ViewEnginePath) && !p.ViewEnginePath.StartsWith("/Install", StringComparison.Ordinal))
            .ToList();

        var failures = new List<string>();
        var calls = 0;

        foreach (var page in pages)
        {
            var compiled = await loader.LoadAsync(page, EndpointMetadataCollection.Empty);

            using var browser = await this.OpenAsync(user);

            foreach (var handler in compiled.HandlerMethods.Where(h => h.HttpMethod is "Get" or "Post"))
            {
                foreach (var link in this.links)
                {
                    var url = Url(page, handler, link);

                    if (url is null)
                    {
                        continue;
                    }

                    using var request = new HttpRequestMessage(new HttpMethod(handler.HttpMethod.ToUpperInvariant()), url);

                    if (handler.HttpMethod == "Post")
                    {
                        request.Content = new FormUrlEncodedContent(await this.FormAsync(browser));
                    }

                    using var response = await browser.SendAsync(request);

                    calls++;

                    if ((int)response.StatusCode >= 500)
                    {
                        failures.Add($"{handler.HttpMethod} {url}: {Error(await response.Content.ReadAsStringAsync())}");
                    }
                }
            }
        }

        TestContext.Out.WriteLine($"{user}: {pages.Count} pages, {calls} calls, {failures.Count} failed");

        failures.Should().BeEmpty(string.Join(Environment.NewLine, failures));
    }

    private static Dictionary<string, string> Ids(string value)
    {
        return new[] { "t", "f", "m", "u", "c", "a", "i", "b", "id", "fa", "userId" }.ToDictionary(key => key, _ => value);
    }

    /// <summary>
    /// The address of the handler with the values of the link, null if the page has no address without a value.
    /// </summary>
    private static string Url(PageActionDescriptor page, HandlerMethodDescriptor handler, Dictionary<string, string> link)
    {
        var query = new Dictionary<string, string>(link);
        var missing = false;

        var path = RouteValueRegex().Replace(
            page.AttributeRouteInfo!.Template!,
            match =>
            {
                var name = match.Groups["name"].Value;

                if (query.Remove(name, out var value))
                {
                    return value;
                }

                if (name == "name")
                {
                    return "name";
                }

                var standard = match.Groups["default"].Value;

                missing = missing || (standard.Length == 0 && !match.Value.EndsWith("?}", StringComparison.Ordinal));

                return standard;
            }).TrimEnd('/');

        if (missing)
        {
            return null;
        }

        // the handlers have a parameter for the id with another name (e.g. topicId)
        foreach (var parameter in handler.Parameters.Where(p => (Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType) == typeof(int)))
        {
            if (link.TryGetValue("id", out var id))
            {
                query.TryAdd(parameter.Name, id);
            }
        }

        if (handler.Name is not null)
        {
            query["handler"] = handler.Name;
        }

        return $"/{path}?{string.Join('&', query.Select(q => $"{q.Key}={q.Value}"))}".TrimEnd('?');
    }

    private static string Error(string body)
    {
        var frames = FrameRegex().Matches(body).Select(m => m.Groups["frame"].Value).Distinct().Take(3);

        return $"{WebUtility.HtmlDecode(TitleRegex().Match(body).Groups["title"].Value).Trim()} {string.Join(" < ", frames)}";
    }

    private async Task<HttpClient> OpenAsync(string user)
    {
        // the number of requests of an address is limited
        this.address++;

        var remote = new IPAddress([10, 1, (byte)(this.address / 250), (byte)((this.address % 250) + 1)]);

        return user switch
        {
            "guest" => this.Host.CreateBrowser(remote),
            "member" => await this.SignInAsync("BadLinkMember", remote),
            _ => await this.SignInAsync(HostApplication.AdminName, remote)
        };
    }

    private async Task<Dictionary<string, string>> FormAsync(HttpClient browser)
    {
        var token = TokenRegex().Match(await browser.GetStringAsync("/Privacy"));

        return new Dictionary<string, string> { ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups["token"].Value) };
    }

    [GeneratedRegex(@"\{(?<name>\w+)[^}=]*(=(?<default>[^}]*))?\}")]
    private static partial Regex RouteValueRegex();

    [GeneratedRegex("<title>(?<title>.*?)</title>", RegexOptions.Singleline)]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"(?<frame>\w+\.cs(html)?:line \d+|\w+\.cshtml(\.cs)? in \w+)")]
    private static partial Regex FrameRegex();

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"")]
    private static partial Regex TokenRegex();
}
