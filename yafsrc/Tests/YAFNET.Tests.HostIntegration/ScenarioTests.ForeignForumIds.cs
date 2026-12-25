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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The ids of the address must belong together: the access is checked for the forum of the post (m), so the topic (t) or
/// the forum (f) of the same address must not show the content of another forum (GHSA-3xm6-vr7h-vch9).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Posts_Feed_Shows_No_Topic_Of_A_Private_Forum()
    {
        await this.RegisterAsync("FeedReader");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var privateForum = await this.CreatePrivateForumAsync(admin, "Private feed forum");
        var publicForum = this.Scalar("select min(ForumID) from yaf_Forum");

        var publicPost = await this.PostTopicInForumAsync(HostApplication.AdminName, publicForum, "Public feed topic");
        var privatePost = await this.PostTopicInForumAsync(HostApplication.AdminName, privateForum, "Private feed topic");
        var publicTopic = this.TopicOf((int)publicPost);
        var privateTopic = this.TopicOf((int)privatePost);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.ShowAtomLink"] = "true", ["Input.PostsFeedAccess"] = "2" });

        try
        {
            using var member = await this.SignInAsync("FeedReader");
            using var guest = this.Host.CreateBrowser();

            var leaks = new List<string>();

            foreach (var (name, browser) in new[] { ("member", member), ("guest", guest) })
            {
                using (var feed = await browser.GetAsync($"/api/Feed/GetPostsFeed?t={publicTopic}"))
                {
                    feed.StatusCode.Should().Be(HttpStatusCode.OK, name);
                    (await feed.Content.ReadAsStringAsync()).Should().Contain("The text of Public feed topic", name);
                }

                foreach (var url in new[]
                         {
                             $"GetPostsFeed?t={privateTopic}", $"GetPostsFeed?t={privateTopic}&f={publicForum}",
                             $"GetPostsFeed?t={privateTopic}&m={publicPost}",
                             $"GetPostsFeed?t={privateTopic}&m={publicPost}&f={publicForum}",
                             $"GetTopicsFeed?f={privateForum}&m={publicPost}"
                         })
                {
                    using var feed = await browser.GetAsync($"/api/Feed/{url}");

                    if ((await feed.Content.ReadAsStringAsync()).Contains("Private feed topic")
                        || url.StartsWith("GetPostsFeed") && feed.StatusCode != HttpStatusCode.NotFound)
                    {
                        leaks.Add($"{name}: {url}");
                    }
                }
            }

            string.Join(", ", leaks).Should().BeEmpty("the topic is in a private forum");

            // with access to the forum
            using var allowed = await admin.GetAsync($"/api/Feed/GetPostsFeed?t={privateTopic}");

            (await allowed.Content.ReadAsStringAsync()).Should().Contain("The text of Private feed topic");

            // a topic in a disabled category is not found: the access is the access to the forum of the address
            this.Scalar("insert into yaf_Category (BoardID, Name, SortOrder, Flags) values (1, 'Disabled feed category', 99, 0); select 1");
            this.Scalar(
                $"""
                 update yaf_Forum set CategoryID = (select CategoryID from yaf_Category where Name = 'Disabled feed category')
                 where ForumID = {privateForum};
                 select 1
                 """);

            foreach (var url in new[]
                     {
                         $"/api/Feed/GetPostsFeed?t={privateTopic}&f={publicForum}", $"/PrintTopic/{privateTopic}?f={publicForum}"
                     })
            {
                var (_, body) = await HtmlForms.GetAsync(member, url);

                body.Should().NotContain("Private feed topic", url);
            }
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.ShowAtomLink"] = "false", ["Input.PostsFeedAccess"] = "1" });
        }
    }

    /// <summary>
    /// Creates a forum the guests and the registered users can't read.
    /// </summary>
    private async Task<long> CreatePrivateForumAsync(HttpClient admin, string name)
    {
        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");
        var noAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'No Access'").ToString();
        var closedGroups = new[]
            {
                this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Guests'").ToString(),
                this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Registered Users'").ToString()
            };

        var values = new Dictionary<string, string> { ["Input.Name"] = name, ["Input.Description"] = name };

        var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

        foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
        {
            if (closedGroups.Contains(Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value))
            {
                values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = noAccess;
            }
        }

        var (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

        OkPage(response, body);

        return this.Scalar($"select ForumID from yaf_Forum where Name = '{name}'");
    }
}
