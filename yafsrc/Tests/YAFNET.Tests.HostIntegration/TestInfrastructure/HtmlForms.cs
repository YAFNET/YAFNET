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

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using System.Text.RegularExpressions;

using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

/// <summary>
/// Submits the forms of the forum pages like a browser: with the values the page shows, the antiforgery token
/// and the name of the clicked button.
/// </summary>
public static partial class HtmlForms
{
    private static int textNumber;

    /// <summary>
    /// Opens a page and clicks the submit button of the handler.
    /// </summary>
    /// <param name="browser">The browser.</param>
    /// <param name="page">The page with the form.</param>
    /// <param name="handler">
    /// The page handler of the button (<c>?handler=Save</c> or the route segment <c>/Save</c>), or null for the form
    /// with a single text field (sent with Enter) or the first submit button.
    /// </param>
    /// <param name="values">The values the user enters, they replace the values of the page.</param>
    /// <param name="button">Selects one of the buttons of the handler (e.g. the one of a row).</param>
    /// <param name="form">A CSS selector of the form, for a form that the script sends (it has no submit button).</param>
    /// <param name="files">The files the user chooses, by the name of the file field.</param>
    /// <returns>The answer (redirects are followed) and its body.</returns>
    public async static Task<(HttpResponseMessage Response, string Body)> SubmitAsync(
        HttpClient browser,
        string page,
        string handler = null,
        IDictionary<string, string> values = null,
        Func<IElement, bool> button = null,
        string form = null,
        IDictionary<string, FormFile> files = null)
    {
        using var pageResponse = await FollowRedirectsAsync(browser, await browser.GetAsync(page));

        var html = await pageResponse.Content.ReadAsStringAsync();

        pageResponse.StatusCode.Should().Be(HttpStatusCode.OK, $"{page} is shown: {PageMessages(html)}");

        // the address of the page after the redirects (e.g. with the name of the album)
        page = pageResponse.RequestMessage!.RequestUri!.PathAndQuery;

        var document = await new HtmlParser().ParseDocumentAsync(html);

        var candidates = form is null
            ? document.Forms
                .Where(f => f.Method.Equals("post", StringComparison.OrdinalIgnoreCase))
                .SelectMany(
                    f => SubmitButtons(f).DefaultIfEmpty().Select(b => (Form: f, Button: b)))
                .ToList()
            : document.QuerySelectorAll(form).OfType<IHtmlFormElement>()
                .Select(f => (Form: f, Button: SubmitButtons(f).FirstOrDefault()))
                .ToList();

        // (a form without a submit button is sent by its script, e.g. when a select changes)
        // the form with the fields the user enters
        var fieldNames = values?.Keys.ToList() ?? [];

        var match = candidates
            .Where(
                c => (handler is null || IsHandler(Action(c.Form, c.Button, page), handler))
                     && (button is null || c.Button is not null && button(c.Button)))
            .OrderByDescending(c => fieldNames.Count(n => c.Form.Elements.Any(e => e.GetAttribute("name") == n)))
            .FirstOrDefault();

        match.Form.Should().NotBeNull(
            $"{page} has a form for the handler {handler}, its buttons are: {string.Join(", ", candidates.Select(c => Action(c.Form, c.Button, page)))}");

        using var content = Content(match.Form, match.Button, values);

        foreach (var (name, file) in files ?? new Dictionary<string, FormFile>())
        {
            var fileContent = new ByteArrayContent(file.Data);

            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);

            content.Add(fileContent, name, file.FileName);
        }

        if (Environment.GetEnvironmentVariable("YAF_FORMS_LOG") is not null)
        {
            TestContext.Out.WriteLine(
                $"POST {Action(match.Form, match.Button, page)} of {page}, the buttons are: {string.Join(", ", candidates.Select(c => Action(c.Form, c.Button, page)))}");
        }

        var response = await browser.PostAsync(Action(match.Form, match.Button, page), content);

        response = await FollowRedirectsAsync(browser, response);

        return (response, await response.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// Follows the redirects like a browser (the handler of the test server does not).
    /// </summary>
    private async static Task<HttpResponseMessage> FollowRedirectsAsync(HttpClient browser, HttpResponseMessage response)
    {
        for (var redirects = 0; redirects < 5 && (int)response.StatusCode is >= 300 and < 400 && response.Headers.Location != null; redirects++)
        {
            var location = new Uri(response.RequestMessage!.RequestUri!, response.Headers.Location);

            response.Dispose();

            response = await browser.GetAsync(location);
        }

        return response;
    }

    /// <summary>
    /// Opens a page and follows its redirects like a browser.
    /// </summary>
    public async static Task<(HttpResponseMessage Response, string Body)> GetAsync(HttpClient browser, string page)
    {
        var response = await browser.GetAsync(page);

        response = await FollowRedirectsAsync(browser, response);

        return (response, await response.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// The submit buttons of a form, or a null button when the form is sent with Enter in its single text field.
    /// </summary>
    public static IEnumerable<IElement> SubmitButtons(IHtmlFormElement form)
    {
        var buttons = form.QuerySelectorAll("button:not([type]), button[type=submit], input[type=submit]").ToList();

        if (buttons.Count > 0)
        {
            return buttons;
        }

        // without a submit button Enter submits a form with a single text field, other forms are sent by script
        var textFields = form.QuerySelectorAll(
            "input:not([type]), input[type=text], input[type=search], input[type=email], input[type=number]");

        return textFields.Length == 1 ? [null] : [];
    }

    /// <summary>
    /// The address the button sends the form to.
    /// </summary>
    public static string Action(IHtmlFormElement form, IElement button, string page)
    {
        var action = button?.GetAttribute("formaction") ?? form.GetAttribute("action") ?? page;

        if (!Uri.TryCreate(new Uri(new Uri("https://localhost/"), page), action, out var uri) || uri.Host != "localhost")
        {
            return null;
        }

        return uri.PathAndQuery;
    }

    /// <summary>
    /// The values a browser sends for the form and the button.
    /// </summary>
    /// <param name="form">The form.</param>
    /// <param name="button">The clicked button.</param>
    /// <param name="values">The values the user enters.</param>
    /// <param name="fillEmpty">Fill the empty text fields (the crawler: a required field would refuse the form).</param>
    public static MultipartFormDataContent Content(
        IHtmlFormElement form,
        IElement button,
        IDictionary<string, string> values = null,
        bool fillEmpty = false)
    {
        var content = new MultipartFormDataContent();

        Fields(form, button, values, fillEmpty).ForEach(f => content.Add(new StringContent(f.Value ?? string.Empty), f.Key));

        return content;
    }

    /// <summary>
    /// The request the script of a dialog sends for its form: the fields as JSON and the antiforgery token in
    /// a header (modals.ts, the save button of an edit dialog).
    /// </summary>
    public static HttpRequestMessage JsonRequest(
        IHtmlFormElement form,
        string page,
        IDictionary<string, string> values = null,
        bool fillEmpty = false)
    {
        var fields = Fields(form, null, values, fillEmpty);

        var json = new System.Text.Json.Nodes.JsonObject();

        // like formSerialize.ts: a check box is a boolean (its hidden "false" field is ignored), empty values
        // are left out, a multiple select and several fields with the same name are a list
        var checkBoxes = form.Elements.OfType<IHtmlInputElement>()
            .Where(e => e.Type.Equals("checkbox", StringComparison.OrdinalIgnoreCase) && !e.HasAttribute("disabled")
                                                                                       && !string.IsNullOrEmpty(e.Name))
            .GroupBy(e => e.Name)
            .ToDictionary(g => g.Key, g => g.Select(e => e.GetAttribute("value") ?? "on").ToList());

        var lists = form.Elements.OfType<IHtmlSelectElement>().Where(e => e.IsMultiple).Select(e => e.Name).ToHashSet();

        foreach (var group in fields.Where(f => f.Key != "__RequestVerificationToken").GroupBy(f => f.Key))
        {
            var groupValues = group.Select(f => f.Value).ToList();

            if (checkBoxes.TryGetValue(group.Key, out var boxValues))
            {
                var checkedValues = boxValues.Where(groupValues.Contains).ToList();

                json[group.Key] = boxValues.Count == 1
                    ? checkedValues.Count > 0
                    : new System.Text.Json.Nodes.JsonArray(
                        [.. checkedValues.Select(v => (System.Text.Json.Nodes.JsonNode)System.Text.Json.Nodes.JsonValue.Create(v))]);

                continue;
            }

            groupValues.RemoveAll(string.IsNullOrEmpty);

            if (groupValues.Count == 0)
            {
                continue;
            }

            json[group.Key] = groupValues.Count == 1 && !lists.Contains(group.Key)
                ? System.Text.Json.Nodes.JsonValue.Create(groupValues[0])
                : new System.Text.Json.Nodes.JsonArray(
                    [.. groupValues.Select(v => (System.Text.Json.Nodes.JsonNode)System.Text.Json.Nodes.JsonValue.Create(v))]);
        }

        // an unchecked check box without a hidden field is false too
        foreach (var (name, boxValues) in checkBoxes.Where(c => !json.ContainsKey(c.Key)))
        {
            json[name] = boxValues.Count == 1 ? false : new System.Text.Json.Nodes.JsonArray();
        }

        var request = new HttpRequestMessage(HttpMethod.Post, Action(form, null, page))
        {
            Content = new StringContent(json.ToJsonString(), System.Text.Encoding.UTF8, "application/json")
        };

        request.Headers.Add(
            "RequestVerificationToken",
            fields.FirstOrDefault(f => f.Key == "__RequestVerificationToken").Value ?? string.Empty);

        return request;
    }

    /// <summary>
    /// Opens a page and sends its dialog form like the script of the dialog.
    /// </summary>
    public async static Task<(HttpResponseMessage Response, string Body)> SubmitDialogAsync(
        HttpClient browser,
        string page,
        IDictionary<string, string> values = null)
    {
        var (pageResponse, html) = await GetAsync(browser, page);

        pageResponse.StatusCode.Should().Be(HttpStatusCode.OK, $"{page} is shown: {PageMessages(html)}");

        var document = await new HtmlParser().ParseDocumentAsync(html);

        var form = document.Forms.FirstOrDefault();

        form.Should().NotBeNull($"{page} has a form");

        using var request = JsonRequest(form!, page, values);

        var response = await browser.SendAsync(request);

        return (response, await response.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// The fields a browser sends for the form and the button (the values of the user replace those of the page).
    /// </summary>
    private static List<KeyValuePair<string, string>> Fields(
        IHtmlFormElement form,
        IElement button,
        IDictionary<string, string> values,
        bool fillEmpty)
    {
        var fields = new List<KeyValuePair<string, string>>();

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
                                fields.Add(new(name, input.GetAttribute("value") ?? "on"));
                            }

                            break;
                        case "submit" or "button" or "image" or "reset" or "file":
                            break;
                        default:
                            fields.Add(new(name, input.Value.Length > 0 || !fillEmpty ? input.Value : TextFor(input.Type, name)));
                            break;
                    }

                    break;
                case IHtmlTextAreaElement textArea:
                    fields.Add(new(name, textArea.Value.Length > 0 || !fillEmpty ? textArea.Value : TextFor("text", name)));
                    break;
                case IHtmlSelectElement select:
                    var selected = select.Options.Where(o => o.IsSelected).ToList();

                    if (selected.Count == 0 && !select.IsMultiple && select.Options.Length > 0)
                    {
                        selected.Add(select.Options[0]);
                    }

                    selected.ForEach(o => fields.Add(new(name, o.Value)));
                    break;
            }
        }

        var buttonName = button?.GetAttribute("name");

        if (!string.IsNullOrEmpty(buttonName))
        {
            fields.Add(new(buttonName, button.GetAttribute("value")));
        }

        if (values != null)
        {
            // the values of the user replace those of the page (a checkbox without value is unchecked)
            fields.RemoveAll(f => values.ContainsKey(f.Key));
            fields.AddRange(values.Where(v => v.Value != null));
        }

        return fields;
    }

    /// <summary>
    /// True when the address calls the page handler (<c>?handler=Save</c> or the route segment <c>/Save</c>).
    /// </summary>
    private static bool IsHandler(string action, string handler)
    {
        if (action is null)
        {
            return false;
        }

        var path = action.Split('?')[0];

        return HandlerRegex().Match(action).Groups["handler"].Value.Equals(handler, StringComparison.OrdinalIgnoreCase)
               || path.EndsWith($"/{handler}", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A value for an empty field.
    /// </summary>
    private static string TextFor(string type, string name)
    {
        var number = Interlocked.Increment(ref textNumber);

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
    /// The title of a page, its notifications (toasts) and its validation errors.
    /// </summary>
    public static string PageMessages(string body)
    {
        var title = TitleRegex().Match(body).Groups["title"].Value.Trim();

        var messages = NotifyRegex().Matches(body).Select(m => m.Groups["message"].Value)
            .Concat(ValidationRegex().Matches(body).Select(m => m.Groups["error"].Value))
            .Where(m => m.Length > 0)
            .Select(WebUtility.HtmlDecode);

        return $"[{WebUtility.HtmlDecode(title)}] {string.Join(" | ", messages)}";
    }

    [GeneratedRegex("<title>(?<title>[^<]*)</title>", RegexOptions.IgnoreCase)]
    private static partial Regex TitleRegex();

    [GeneratedRegex("""message:\s*"(?<message>(?:[^"\\]|\\.)*)""")]
    private static partial Regex NotifyRegex();

    [GeneratedRegex("""class="[^"]*field-validation-error[^"]*"[^>]*>(?<error>[^<]*)<""")]
    private static partial Regex ValidationRegex();

    /// <summary>
    /// A file chosen in a file field.
    /// </summary>
    public record FormFile(string FileName, byte[] Data, string ContentType);

    [GeneratedRegex("[?&]handler=(?<handler>[^&]*)", RegexOptions.IgnoreCase)]
    private static partial Regex HandlerRegex();
}
