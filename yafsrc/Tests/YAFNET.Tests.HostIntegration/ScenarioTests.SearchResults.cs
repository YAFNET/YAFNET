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

using System.IO;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

using YAF.Core.Extensions;
using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The search of the forum (the index of the posts): a new post is found with the link to the profile of the author,
/// a post of a forum without access is only found by the users that can read the forum, the results are grouped by
/// topics, forums are found by their name, an empty search finds nothing.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Search_Finds_New_Posts_Only_In_Readable_Forums()
    {
        const string Word = "Quokkasearchword";

        await this.RegisterAsync("SearchReader");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        // a forum without access for the members
        var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

        var values = new Dictionary<string, string> { ["Input.Name"] = "Hidden search forum", ["Input.Description"] = "Hidden" };
        var noAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'No Access'");
        var adminGroup = this.AdministratorsGroupId();

        foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
        {
            if (Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value != adminGroup)
            {
                values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = noAccess.ToString();
            }
        }

        var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

        OkPage(created, createdBody);

        var hiddenForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Hidden search forum'");

        await this.PostTopicInForumAsync(HostApplication.AdminName, firstForum, $"Visible {Word}");
        await this.PostTopicInForumAsync(HostApplication.AdminName, hiddenForum, $"Hidden {Word}");

        // the posts are written to the search index in the background, after their request
        YAF.Core.Services.Search.WaitForPendingWrites(TimeSpan.FromSeconds(10)).Should().BeTrue();

        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        async Task<JsonElement> SearchAsync(HttpClient browser, string term, int type = 0)
        {
            var (_, page) = await HtmlForms.GetAsync(browser, "/Search");

            using var response = await PostJsonAsync(
                browser,
                page,
                "/api/Search/GetSearchResults",
                new { forumId = 0, searchTerm = term, page = 0, pageSize = 20, searchType = type });

            var json = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, json);

            return JsonDocument.Parse(json).RootElement;
        }

        static List<string> Topics(JsonElement result) =>
            result.GetProperty("searchResults").EnumerateArray().Select(r => Regex.Replace(r.GetProperty("topic").GetString() ?? string.Empty, "</?mark>", string.Empty)).ToList();

        // the admin finds both, with the link to the profile
        var all = await SearchAsync(admin, Word);

        Topics(all).Should().Contain($"Visible {Word}").And.Contain($"Hidden {Word}");
        all.GetProperty("searchResults").EnumerateArray().First().GetProperty("userUrl").GetString()
            .Should().Contain($"/{adminId}/", "the author is a member");

        // a typo is corrected when nothing is found, the result tells the corrected word
        var corrected = await SearchAsync(admin, "Quokkasearchwrod");

        Topics(corrected).Should().Contain($"Visible {Word}");
        corrected.GetProperty("corrections").GetProperty(Word.ToLowerInvariant().Replace("word", "wrod")).GetString()
            .Should().Be(Word.ToLowerInvariant());

        // the index is not in the web root
        Directory.Exists(Path.Combine(this.Host.App.Environment.ContentRootPath, "App_Data", "Search_Data")).Should().BeTrue();
        Directory.Exists(Path.Combine(this.Host.App.Environment.WebRootPath, "Search_Data")).Should().BeFalse();

        // the order of the results and the default options of the page
        var (_, searchPage) = await HtmlForms.GetAsync(admin, "/Search");

        searchPage.Should().MatchRegex("id=\"SortOrder1\"[^>]*checked").And.MatchRegex("id=\"SearchWhat0\"[^>]*checked")
            .And.Contain("data-corrected=");

        // grouped by topics
        Topics(await SearchAsync(admin, Word, 1)).Should().HaveCount(2, "one result for each topic");

        // the member does not find the post of the hidden forum
        using var member = await this.SignInAsync("SearchReader");

        Topics(await SearchAsync(member, Word)).Should().Contain($"Visible {Word}").And.NotContain($"Hidden {Word}");

        // forums by their name, nothing for an empty search
        var forums = await SearchAsync(admin, "Hidden search", 2);

        forums.GetProperty("searchResults").EnumerateArray().Select(r => r.GetProperty("forumName").GetString())
            .Should().Contain("Hidden search forum");

        (await SearchAsync(member, "Hidden search", 2)).GetProperty("searchResults").EnumerateArray()
            .Select(r => r.GetProperty("forumName").GetString()).Should().NotContain("Hidden search forum");

        (await SearchAsync(member, string.Empty)).GetProperty("totalRecords").GetInt32().Should().Be(0);

        // an erased topic is removed from the search index, the event log has the topic and its post
        var visibleTopic = this.Scalar($"select TopicID from yaf_Topic where Topic = 'Visible {Word}'");
        var visiblePost = this.Scalar($"select MessageID from yaf_Message where TopicID = {visibleTopic}");

        using (var content = new FormUrlEncodedContent(await AntiforgeryAsync(admin, "/Admin/Restore")))
        using (var erased = await admin.PostAsync($"/Admin/Restore/1/1/DeleteTopic?topicId={visibleTopic}&forumId={firstForum}", content))
        {
            erased.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        YAF.Core.Services.Search.WaitForPendingWrites(TimeSpan.FromSeconds(10)).Should().BeTrue();

        Topics(await SearchAsync(admin, Word)).Should().NotContain($"Visible {Word}").And.Contain($"Hidden {Word}");

        this.Host.App.Services.FlushEventLog(TimeSpan.FromSeconds(10));

        this.Scalar($"select count(*) from yaf_EventLog where Description like '%Topic with ID: {visibleTopic} Deleted%'").Should().BeGreaterThan(0);
        this.Scalar($"select count(*) from yaf_EventLog where Description like '%Message with ID: {visiblePost} Deleted%'").Should().Be(1);
    }
}