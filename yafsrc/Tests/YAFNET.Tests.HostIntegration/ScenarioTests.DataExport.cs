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

using System.IO.Compression;
using System.Text.Json;

using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A member downloads the own data: a ZIP file with data.json (account, topics, posts) and nothing of other members.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Downloads_The_Own_Data()
    {
        await this.RegisterAsync("ExportWriter");
        await this.RegisterAsync("ExportOther");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using (var writer = await this.SignInAsync("ExportWriter"))
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                writer,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = "Export subject",
                    ["Input.Editor"] = "The text of the export post"
                });

            OkPage(response, body);

            var data = await ExportAsync(writer);

            data.GetProperty("account").GetProperty("name").GetString().Should().Be("ExportWriter");
            data.GetProperty("topics").EnumerateArray().Select(t => t.GetProperty("subject").GetString())
                .Should().Contain("Export subject");
            data.GetProperty("posts").EnumerateArray().Select(p => p.GetProperty("text").GetString())
                .Should().Contain("The text of the export post");
        }

        using (var other = await this.SignInAsync("ExportOther"))
        {
            var data = await ExportAsync(other);

            data.GetProperty("account").GetProperty("name").GetString().Should().Be("ExportOther");
            data.GetProperty("posts").GetArrayLength().Should().Be(0);
            data.GetRawText().Should().NotContain("The text of the export post");
        }
    }

    /// <summary>
    /// Clicks "Download my data" and returns data.json of the ZIP file.
    /// </summary>
    private async static Task<JsonElement> ExportAsync(HttpClient browser)
    {
        var (_, html) = await HtmlForms.GetAsync(browser, "/Profile/EditSettings");
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var form = (IHtmlFormElement)document.QuerySelector("#DataExport form")!;
        var button = HtmlForms.SubmitButtons(form).First();

        using var content = HtmlForms.Content(form, button, null);
        using var response = await browser.PostAsync(HtmlForms.Action(form, button, "/Profile/EditSettings"), content);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/zip");

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        await using var json = await zip.GetEntry("data.json")!.OpenAsync();

        return (await JsonDocument.ParseAsync(json)).RootElement.Clone();
    }
}
