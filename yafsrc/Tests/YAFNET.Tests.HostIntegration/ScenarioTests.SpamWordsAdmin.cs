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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Spam Words: the search finds the words that contain the text, the clear button of the lists empties the
/// search, the export has the words, a word is deleted; the texts with quotes in the attributes of the spam and replace words pages.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Manages_The_Spam_Words()
    {
        this.Scalar(
            """
            insert into yaf_Spam_Words (BoardID, SpamWord) values (1, 'cheapwatches');
            insert into yaf_Spam_Words (BoardID, SpamWord) values (1, 'casinobonus');
            insert into yaf_Replace_Words (BoardID, BadWord, GoodWord) values (1, 'quotedbad', 'quotedgood');
            select 1
            """);

        var watches = this.Scalar("select ID from yaf_Spam_Words where SpamWord = 'cheapwatches'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/SpamWords";

        try
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Search",
                new Dictionary<string, string> { ["SearchInput"] = "watch" },
                button: b => !b.ClassList.Contains("visually-hidden"));

            OkPage(response, body);
            body.Should().Contain("cheapwatches").And.NotContain("casinobonus", "only the words with the text are found");

            // the text of the search field has quotes (the attribute ended at the first quote)
            var document = await new HtmlParser().ParseDocumentAsync(body);

            document.QuerySelector("#SearchInput")!.GetAttribute("placeholder").Should().Be("\"Spam\" Word (Find) Expression");
            document.QuerySelector("#SearchInput")!.GetAttribute("aria-label").Should().Be("\"Spam\" Word (Find) Expression");

            // the clear button of the lists empties the search field (it kept the search, the list showed all)
            foreach (var list in new[] { Page, "/Admin/BannedEmails", "/Admin/BannedIps", "/Admin/BannedNames", "/Admin/BannedUserAgents" })
            {
                var values = await AntiforgeryAsync(admin, list);

                values["SearchInput"] = "watch";

                using var content = new FormUrlEncodedContent(values);
                using var cleared = await admin.PostAsync($"{list}/1/Clear", content);

                cleared.StatusCode.Should().Be(HttpStatusCode.OK, list);

                var clearedDocument = await new HtmlParser().ParseDocumentAsync(await cleared.Content.ReadAsStringAsync());

                clearedDocument.QuerySelector("#SearchInput")!.GetAttribute("value").Should().BeNullOrEmpty(list);
            }

            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Export");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/xml");
            body.Should().Contain("<SpamWord>cheapwatches</SpamWord>").And.Contain("<SpamWord>casinobonus</SpamWord>");

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Delete",
                button: b => b.GetAttribute("formaction")?.Contains($"id={watches}", StringComparison.OrdinalIgnoreCase) == true);

            OkPage(response, body);
            this.Scalar("select count(*) from yaf_Spam_Words where SpamWord = 'cheapwatches'").Should().Be(0);

            // the titles of the replace words have quotes too
            (response, body) = await HtmlForms.GetAsync(admin, "/Admin/ReplaceWords");

            OkPage(response, body);

            document = await new HtmlParser().ParseDocumentAsync(body);

            document.QuerySelector("code.replace-word-bad")!.GetAttribute("title").Should().Be("\"Bad\" (Find) Expression");
        }
        finally
        {
            this.Scalar(
                """
                delete from yaf_Spam_Words where SpamWord in ('cheapwatches', 'casinobonus');
                delete from yaf_Replace_Words where BadWord = 'quotedbad';
                select 1
                """);
        }
    }
}
