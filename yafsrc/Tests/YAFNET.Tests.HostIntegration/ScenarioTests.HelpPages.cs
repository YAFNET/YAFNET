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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The help pages: the search marks the found words (at least 3 letters, like the message says), finds nothing or
/// is too short; an unknown help page is invalid; the host settings can hide the help from the members.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Help_Search_And_Pages()
    {
        await this.RegisterAsync("HelpReader");

        using var member = await this.SignInAsync("HelpReader");

        async Task<string> SearchAsync(string search)
        {
            var (response, body) = await HtmlForms.SubmitAsync(member, "/Help", values: new Dictionary<string, string> { ["Input.Search"] = search });

            OkPage(response, body);

            return body;
        }

        // a word of 3 letters is searched (the marks are only set around whole words)
        var bbc = await SearchAsync("bbc");

        bbc.Should().NotContain("Search Input is to short").And.NotContain("No Results found.");
        (await SearchAsync("profile")).Should().Contain("<mark>");

        // only the text is searched and marked, not the tags, attributes and entities of the help
        foreach (var word in new[] { "strong", "help", "quot" })
        {
            (await SearchAsync(word)).Should().NotMatchRegex(@"<[^<>]*<mark>", "the tags stay as they are")
                .And.NotMatchRegex("&<mark>", "the entities stay as they are");
        }

        (await SearchAsync("href")).Should().Contain("No Results found.");
        (await SearchAsync("ab")).Should().Contain("Search Input is to short, must be at least 3 letters.");
        (await SearchAsync("zzqqxxyy")).Should().Contain("No Results found.");

        // the open entry of the menu (the index) is expanded: aria-expanded has the html values (not "True")
        var (index, indexBody) = await HtmlForms.GetAsync(member, "/Help");

        OkPage(index, indexBody);
        indexBody.Should().Contain("aria-expanded=\"true\" data-bs-target=\"#index\"")
            .And.NotContain("aria-expanded=\"True\"").And.NotContain("aria-expanded=\"False\"");

        var (page, _) = await HtmlForms.GetAsync(member, "/Help/no-such-help");

        page.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "an unknown help page");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // only the admins
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowHelpTo"] = "0" });

        try
        {
            (page, _) = await HtmlForms.GetAsync(member, "/Help");

            page.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the help is hidden");

            // the help page is refused: the token of another page of the member
            var memberForm = await AntiforgeryAsync(member, "/Account/Login");

            memberForm["Input.Search"] = "profile";

            using var memberContent = new FormUrlEncodedContent(memberForm);
            using var search = await member.PostAsync("/Help", memberContent);

            search.StatusCode.Should().Be(HttpStatusCode.Found);
            search.Headers.Location!.OriginalString.Should().Contain("Info", "the search is refused too");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowHelpTo"] = "2" });
        }
    }
}
