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

using System.Collections.Generic;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The rules of a forum: entered by the admin, shown above the topics and when a topic or reply is written.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Forum_Rules_Are_Shown_In_The_Forum()
    {
        await this.RegisterAsync("RuleReader");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var topicId = this.Scalar($"select min(TopicID) from yaf_Topic where ForumID = {forumId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("RuleReader");

        string[] pages = [$"/forum/{forumId}/x", $"/PostTopic/{forumId}", $"/PostMessage?t={topicId}&f={forumId}"];

        try
        {
            // no rules, nothing is shown
            foreach (var page in pages)
            {
                var (pageResponse, pageBody) = await HtmlForms.GetAsync(member, page);

                OkPage(pageResponse, pageBody);
                pageBody.Should().NotContain("id=\"ForumRules\"", page);
            }

            const string rules = "[b]Be nice[/b] to <i>everyone</i>";

            await this.SaveForumRulesAsync(admin, forumId, $" {rules} ");

            this.Value($"select Rules from yaf_Forum where ForumID = {forumId}").Should().Be(rules);

            // the BB codes are formatted, html is encoded
            foreach (var page in pages)
            {
                var (pageResponse, pageBody) = await HtmlForms.GetAsync(member, page);

                OkPage(pageResponse, pageBody);
                pageBody.Should().Contain("id=\"ForumRules\"", page)
                    .And.Contain("<strong>Be nice</strong>", page)
                    .And.NotContain("<i>everyone</i>", page);
            }

            // the edit page shows the text again
            var (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/false/{forumId}");

            OkPage(response, body);
            body.Should().Contain("[b]Be nice[/b]");

            // an empty text deletes the rules
            await this.SaveForumRulesAsync(admin, forumId, " ");

            this.Scalar($"select count(*) from yaf_Forum where ForumID = {forumId} and Rules is null").Should().Be(1);

            (response, body) = await HtmlForms.GetAsync(member, pages[0]);

            OkPage(response, body);
            body.Should().NotContain("id=\"ForumRules\"");
        }
        finally
        {
            // the other tests use the forum without rules
            await this.SaveForumRulesAsync(admin, forumId, "");
        }
    }

    private async Task SaveForumRulesAsync(HttpClient admin, long forumId, string rules)
    {
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/false/{forumId}",
            "Save",
            new Dictionary<string, string> { ["Input.Rules"] = rules });

        OkPage(response, body);
    }
}
