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

using System.Globalization;
using System.Text;
using System.Xml.Linq;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The site map (/SiteMap and /Sitemap.xml) follows the sitemaps.org protocol: a urlset in its namespace, at most
/// 50,000 urls and 50 MB, every url has a unique, absolute and encoded loc of at most 2048 characters, lastmod is a
/// W3C date, changefreq one of its keywords and priority between 0 and 1.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("/SiteMap")]
    [TestCase("/Sitemap.xml")]
    public async Task Site_Map_Follows_The_Sitemap_Protocol(string path)
    {
        // a topic with a name that needs encoding
        await this.PostTopicAsync(HostApplication.AdminName, "Site map topic with spaces & Ümlauts", "Listed in the site map");

        using var guest = this.Host.CreateBrowser();
        using var response = await guest.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var xml = await response.Content.ReadAsStringAsync();

        Encoding.UTF8.GetByteCount(xml).Should().BeLessThanOrEqualTo(50 * 1024 * 1024, "a site map has at most 50 MB");

        var document = XDocument.Parse(xml, LoadOptions.PreserveWhitespace);

        document.Declaration?.Encoding?.Should().BeEquivalentTo("UTF-8");

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        document.Root!.Name.Should().Be(ns + "urlset", "the root is the urlset of the sitemaps.org namespace");

        var urls = document.Root.Elements(ns + "url").ToList();

        urls.Should().NotBeEmpty().And.HaveCountLessThanOrEqualTo(50_000);
        urls.Should().OnlyContain(u => u.Element(ns + "loc") != null, "every url has a loc");

        var locations = urls.Select(u => u.Element(ns + "loc")!.Value.Trim()).ToList();

        locations.Should().OnlyContain(
            loc => Uri.IsWellFormedUriString(loc, UriKind.Absolute)
                   && (loc.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                       || loc.StartsWith("https://", StringComparison.OrdinalIgnoreCase)),
            "the locations are absolute addresses");
        locations.Should().OnlyContain(loc => loc.Length <= 2048 && !loc.Contains(' '), "the locations are short and encoded");
        locations.Should().OnlyHaveUniqueItems(loc => loc.ToLowerInvariant(), "every location is listed once");
        locations.Should().Contain(loc => loc.Contains("/forum/"), "the forums are listed");

        string[] dateFormats =
        [
            "yyyy-MM-dd", "yyyy-MM-ddTHH:mm:sszzz", "yyyy-MM-ddTHH:mm:ss.fffzzz", "yyyy-MM-ddTHH:mm:ssZ",
            "yyyy-MM-ddTHH:mm:ss.fffZ"
        ];

        string[] frequencies = ["always", "hourly", "daily", "weekly", "monthly", "yearly", "never"];

        foreach (var url in urls)
        {
            var location = url.Element(ns + "loc")!.Value;

            if (url.Element(ns + "lastmod")?.Value.Trim() is { } lastModified)
            {
                DateTime.TryParseExact(lastModified, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                    .Should().BeTrue($"the lastmod {lastModified} of {location} is a W3C date");
            }

            if (url.Element(ns + "changefreq")?.Value.Trim() is { } frequency)
            {
                frequencies.Should().Contain(frequency, $"the changefreq of {location} is a keyword");
            }

            if (url.Element(ns + "priority")?.Value.Trim() is { } priority)
            {
                (double.TryParse(priority, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value is >= 0 and <= 1)
                    .Should().BeTrue($"the priority {priority} of {location} is between 0 and 1");
            }
        }
    }
}
