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

using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

/// <summary>
/// Submits every form of the pages with the values the page shows (empty text fields get a text), like a user
/// who saves a page without changes: no form may fail with a server error or write an error into the event log.
/// </summary>
public partial class CrawlTests
{
    /// <summary>
    /// Forms and buttons with side effects that end the test session or remove its data.
    /// </summary>
    [GeneratedRegex(
        "delete|remove|erase|logout|restart|kill|prune|ban|install|password|changepass|suspend|unsubscribe|lock|runsql|backup|restore|reset|login|register|leave",
        RegexOptions.IgnoreCase)]
    private static partial Regex SkippedFormRegex();

    [GeneratedRegex(@"^/Admin/EditUser/Users\w+\?userId=(?<id>\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex EditUserTabUrlRegex();

    [GeneratedRegex("handler=[^&]*", RegexOptions.IgnoreCase)]
    private static partial Regex HandlerRegex();

    private int textNumber;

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
                var buttons = form.QuerySelectorAll("button[type=submit], input[type=submit]").ToList();

                // without a submit button Enter submits a form with a single text field, other forms are sent by script
                var textFields = form.QuerySelectorAll("input:not([type]), input[type=text], input[type=search], input[type=email], input[type=number]");

                IEnumerable<IElement> submits = buttons.Count > 0 ? buttons : textFields.Length == 1 ? [null] : [];

                foreach (var button in submits)
                {
                    var action = Normalize(
                        button?.GetAttribute("formaction") ?? form.GetAttribute("action") ?? url,
                        url);

                    var description = $"{action} {button?.GetAttribute("name")} {button?.GetAttribute("value")}";

                    if (action is null || SkippedFormRegex().IsMatch(description) || SkippedFormRegex().IsMatch(form.ClassName ?? string.Empty)
                        || !submitted.Add($"{Kind(action)} {HandlerRegex().Match(action).Value} {button?.GetAttribute("name")}"))
                    {
                        continue;
                    }

                    TestContext.Out.WriteLine($"POST {description}");

                    using var content = this.FormContent(form, button);

                    using var response = await browser.PostAsync(action, content);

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
            this.mails.Sent.Should().NotBeEmpty("the forms send mails");
        }
    }

    /// <summary>
    /// The values a browser sends for the form and the button.
    /// </summary>
    private MultipartFormDataContent FormContent(IHtmlFormElement form, IElement button)
    {
        var content = new MultipartFormDataContent();

        void Add(string name, string value) => content.Add(new StringContent(value ?? string.Empty), name);

        foreach (var element in form.Elements)
        {
            var name = element.GetAttribute("name");

            if (string.IsNullOrEmpty(name) || element.HasAttribute("disabled"))
            {
                continue;
            }

            switch (element)
            {
                case IHtmlInputElement input:
                    switch (input.Type.ToLowerInvariant())
                    {
                        case "checkbox" or "radio":
                            if (input.IsChecked)
                            {
                                Add(name, input.GetAttribute("value") ?? "on");
                            }

                            break;
                        case "submit" or "button" or "image" or "reset" or "file":
                            break;
                        default:
                            Add(name, input.Value.Length > 0 ? input.Value : this.TextFor(input.Type, name));
                            break;
                    }

                    break;
                case IHtmlTextAreaElement textArea:
                    Add(name, textArea.Value.Length > 0 ? textArea.Value : this.TextFor("text", name));
                    break;
                case IHtmlSelectElement select:
                    var selected = select.Options.Where(o => o.IsSelected).ToList();

                    if (selected.Count == 0 && !select.IsMultiple && select.Options.Length > 0)
                    {
                        selected.Add(select.Options[0]);
                    }

                    selected.ForEach(o => Add(name, o.Value));
                    break;
            }
        }

        var buttonName = button?.GetAttribute("name");

        if (!string.IsNullOrEmpty(buttonName))
        {
            Add(buttonName, button.GetAttribute("value"));
        }

        return content;
    }

    /// <summary>
    /// The forum frames of the stack trace of the developer exception page.
    /// </summary>
    private static string StackOf(string body)
    {
        var frames = StackFrameRegex().Matches(WebUtility.HtmlDecode(body)).Select(m => m.Value).Distinct().Take(4);

        return string.Join(" < ", frames);
    }

    [GeneratedRegex(@"YAF\.[\w.`<>]+\([^)]*\)[^
<]*?(?:line \d+)?|[\w/]+\.cshtml(?:\.cs)?:? ?(?:line )?\d*")]
    private static partial Regex StackFrameRegex();

    /// <summary>
    /// A value for an empty field.
    /// </summary>
    private string TextFor(string type, string name)
    {
        var number = ++this.textNumber;

        return type.ToLowerInvariant() switch
        {
            "email" => $"crawl{number}@example.com",
            "url" => "https://www.example.com/",
            "number" or "range" => "1",
            "date" => "2026-01-01",
            "hidden" => string.Empty,
            _ when name.Contains("mail", StringComparison.OrdinalIgnoreCase) => $"crawl{number}@example.com",
            _ => $"Crawl text {number}"
        };
    }

    /// <summary>
    /// The local path and query of a form action, relative to the page.
    /// </summary>
    private static string Normalize(string action, string page)
    {
        if (!Uri.TryCreate(new Uri(new Uri("https://localhost/"), page), action, out var uri) || uri.Host != "localhost")
        {
            return null;
        }

        return uri.PathAndQuery;
    }
}
