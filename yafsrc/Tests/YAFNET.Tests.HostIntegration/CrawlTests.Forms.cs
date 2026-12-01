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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Submits every form of the pages with the values the page shows (empty text fields get a text), like a user
/// who saves a page without changes: no form may fail with a server error or write an error into the event log.
/// </summary>
public partial class CrawlTests
{
    /// <summary>
    /// Forms and buttons with side effects that end the test session or remove its data
    /// (<see cref="ScenarioTests"/> runs them), and the language editor (it writes the language files of the web root).
    /// </summary>
    [GeneratedRegex(
        "delete|remove|erase|logout|restart|kill|prune|ban|install|password|changepass|suspend|unsubscribe|lock|runsql|backup|restore|reset|login|register|leave|editlanguage",
        RegexOptions.IgnoreCase)]
    private static partial Regex SkippedFormRegex();

    [GeneratedRegex(@"^/Admin/EditUser/Users\w+\?userId=(?<id>\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex EditUserTabUrlRegex();

    [GeneratedRegex("handler=[^&]*", RegexOptions.IgnoreCase)]
    private static partial Regex HandlerRegex();

    /// <summary>
    /// Opens the pages of the user and submits each form (with each of its submit buttons) once.
    /// </summary>
    private async Task SubmitFormsAsync(HttpClient browser, string user)
    {
        var pages = await this.CrawlAsync(browser, user);

        var errorsBefore = this.EventLogErrors();

        var parser = new HtmlParser();
        var submitted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var failures = new List<string>();

        foreach (var (url, html) in pages)
        {
            var document = await parser.ParseDocumentAsync(html);

            // a tab of Admin > Edit user is part of the edit user page, which an admin has open (the page decides
            // which user the tabs edit, earlier forms can have cleared that)
            var tab = EditUserTabUrlRegex().Match(url);

            if (tab.Success)
            {
                using var editUser = await browser.GetAsync($"/Admin/EditUser/{tab.Groups["id"].Value}");
            }

            foreach (var form in document.Forms.Where(f => f.Method.Equals("post", StringComparison.OrdinalIgnoreCase)))
            {
                var buttons = HtmlForms.SubmitButtons(form).ToList();

                // a form of a dialog is sent by its script (the save button is outside of the form)
                if (buttons.Count == 0 && HtmlForms.Action(form, null, url)?.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) == true)
                {
                    buttons.Add(null);
                }

                foreach (var button in buttons)
                {
                    var action = HtmlForms.Action(form, button, url);

                    var description = $"{action} {button?.GetAttribute("name")} {button?.GetAttribute("value")}";

                    if (action is null || SkippedFormRegex().IsMatch(description)
                                       || SkippedFormRegex().IsMatch(form.ClassName ?? string.Empty)
                                       || !submitted.Add($"{Kind(action)} {HandlerRegex().Match(action).Value} {button?.GetAttribute("name")}"))
                    {
                        continue;
                    }

                    // a dialog without a file field sends its fields as JSON
                    var dialog = action.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
                                 && form.QuerySelector("input[type=file]") is null;

                    using var content = HtmlForms.Content(form, button, fillEmpty: true);

                    using var request = dialog
                        ? HtmlForms.JsonRequest(form, url, fillEmpty: true)
                        : new HttpRequestMessage(HttpMethod.Post, action) { Content = content };

                    using var response = await browser.SendAsync(request);

                    if ((int)response.StatusCode >= 500)
                    {
                        var body = await response.Content.ReadAsStringAsync();

                        failures.Add($"{url} -> {description}: {(int)response.StatusCode} {ErrorTitle(body)}{Environment.NewLine}    {StackOf(body)}");
                    }
                }
            }
        }

        var newErrors = this.EventLogErrors().Except(errorsBefore).ToList();

        TestContext.Out.WriteLine($"{user}: {submitted.Count} forms submitted");

        failures.Should().BeEmpty($"the forms of the {user} answer without a server error:{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
        newErrors.Should().BeEmpty($"the forms of the {user} log no error:{Environment.NewLine}{string.Join(Environment.NewLine, newErrors)}");
        submitted.Should().NotBeEmpty();

        if (user == "admin")
        {
            // Admin > Mail, the report of a post and the e-mail to a user
            this.Mails.Sent.Should().NotBeEmpty("the forms send mails");
        }
    }

    /// <summary>
    /// The forum frames of the stack trace of the developer exception page.
    /// </summary>
    private static string StackOf(string body)
    {
        var frames = StackFrameRegex().Matches(WebUtility.HtmlDecode(body)).Select(m => m.Value).Distinct().Take(4);

        return string.Join(" < ", frames);
    }

    [GeneratedRegex(@"YAF\.[\w.`<>]+\([^)]*\)[^\r\n<]*?(?:line \d+)?|[\w/]+\.cshtml(?:\.cs)?:? ?(?:line )?\d*")]
    private static partial Regex StackFrameRegex();
}
