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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
namespace YAF.Tests.HostIntegration;

using System.Diagnostics;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The footer of the pages: its html is complete (the debug information of a debug build closed one element more).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task The_Footer_Closes_Its_Own_Elements()
    {
        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.GetAsync(guest, "/");

        OkPage(response, body);

        var start = body.IndexOf("<footer class=\"footer\">", StringComparison.Ordinal);

        start.Should().BeGreaterThan(-1);

        var end = body.IndexOf("</footer>", start, StringComparison.Ordinal);

        end.Should().BeGreaterThan(start);

        var footer = body[start..end];

        Regex.Matches(footer, "<div[ >]").Count.Should().Be(Regex.Matches(footer, "</div>").Count, footer);
    }

    [Test]
    [Description("The page generation time of the footer measures the rendering of the page: it contains a slow menu, "
                 + "is not longer than the whole request, and the next request starts again from zero")]
    public async Task The_Footer_Shows_The_Page_Generation_Time()
    {
        var delay = TimeSpan.FromMilliseconds(400);

        // the plugin menu is rendered by the layout, after the page started the stop watch and before the footer
        this.PluginMenuItems.Items = () =>
            {
                Thread.Sleep(delay);
                return [];
            };

        using var guest = this.Host.CreateBrowser();

        double slow;
        TimeSpan request;

        try
        {
            var watch = Stopwatch.StartNew();

            var (response, body) = await HtmlForms.GetAsync(guest, "/");

            watch.Stop();
            request = watch.Elapsed;

            OkPage(response, body);

            slow = GenerationTime(body);
        }
        finally
        {
            this.PluginMenuItems.Items = null;
        }

        slow.Should().BeGreaterThanOrEqualTo(delay.TotalSeconds, "the time of the slow menu is measured");
        slow.Should().BeLessThanOrEqualTo(
            Math.Round(request.TotalSeconds, 3, MidpointRounding.AwayFromZero),
            "the page is rendered within the request");

        var (fastResponse, fastBody) = await HtmlForms.GetAsync(guest, "/");

        OkPage(fastResponse, fastBody);

        GenerationTime(fastBody).Should().BeLessThan(
            delay.TotalSeconds,
            "every request has its own stop watch, the time of the slow request is not added");
    }

    /// <summary>
    /// Returns the page generation time of the footer in seconds ("This page was generated in 0.123 seconds.").
    /// </summary>
    /// <param name="body">The html of the page.</param>
    private static double GenerationTime(string body)
    {
        var match = Regex.Match(body, @"This page was generated in ([\d.,]+)[.,](\d{3}) seconds\.");

        match.Success.Should().BeTrue("the footer shows the page generation time");

        var seconds = int.Parse(match.Groups[1].Value.Replace(",", string.Empty).Replace(".", string.Empty));

        return seconds + int.Parse(match.Groups[2].Value) / 1000.0;
    }
}
