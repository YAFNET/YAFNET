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

using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The drafts of new topics and replies: saved by the script of the post pages, shown again on the pages, deleted when
/// the text is posted or discarded.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Saves_A_Draft_Of_A_New_Topic_And_Posts_It_Later()
    {
        var userId = await this.RegisterAsync("Drafter");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var browser = await this.SignInAsync("Drafter");

        var (response, body) = await HtmlForms.GetAsync(browser, $"/PostTopic/{forumId}");

        OkPage(response, body);
        body.Should().Contain($"data-draft-save-url=\"/api/Draft/Save?f={forumId}\"", "the page saves the draft");

        using (var save = await SaveDraftAsync(browser, body, $"/api/Draft/Save?f={forumId}", "My draft subject", "The text of the draft"))
        {
            save.StatusCode.Should().Be(HttpStatusCode.OK, await save.Content.ReadAsStringAsync());
            (await save.Content.ReadAsStringAsync()).Should().Contain("Draft saved");
        }

        this.Scalar($"select count(*) from yaf_Draft where UserID = {userId} and ForumID = {forumId} and TopicID is null")
            .Should().Be(1);

        // the page shows the draft again, the list of the drafts has it
        (response, body) = await HtmlForms.GetAsync(browser, $"/PostTopic/{forumId}");

        OkPage(response, body);
        body.Should().Contain("value=\"My draft subject\"").And.Contain("The text of the draft").And.Contain("was restored");

        (response, body) = await HtmlForms.GetAsync(browser, "/MyDrafts");

        OkPage(response, body);
        body.Should().Contain("My draft subject").And.Contain("The text of the draft");

        // posting the topic (the fields have the values of the draft) deletes the draft
        (response, body) = await HtmlForms.SubmitAsync(browser, $"/PostTopic/{forumId}", "PostReply");

        OkPage(response, body);

        this.Scalar("select count(*) from yaf_Topic where Topic = 'My draft subject'").Should().Be(1, Shorten(body));
        this.Scalar($"select count(*) from yaf_Draft where UserID = {userId}").Should().Be(0, "the posted draft is deleted");
    }

    [Test]
    public async Task Member_Saves_A_Reply_Draft_That_The_Quick_Reply_Shows_And_Discards_It()
    {
        var userId = await this.RegisterAsync("ReplyDrafter");
        var messageId = await this.PostTopicAsync("ReplyDrafter", "A topic with a reply draft", "The first post");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var browser = await this.SignInAsync("ReplyDrafter");

        var (response, body) = await HtmlForms.GetAsync(browser, $"/PostMessage?t={topicId}&f={forumId}");

        OkPage(response, body);

        using (var save = await SaveDraftAsync(browser, body, $"/api/Draft/Save?f={forumId}&t={topicId}", null, "My unfinished reply"))
        {
            save.StatusCode.Should().Be(HttpStatusCode.OK, await save.Content.ReadAsStringAsync());
        }

        this.Scalar($"select count(*) from yaf_Draft where UserID = {userId} and TopicID = {topicId} and ForumID is null")
            .Should().Be(1, "a reply draft belongs to the topic");

        // the quick reply below the posts shows the draft
        (response, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/reply-draft");

        OkPage(response, body);
        body.Should().Contain("My unfinished reply").And.Contain("was restored");

        // discarded
        using (var discard = await PostJsonAsync(browser, body, $"/api/Draft/Delete?f={forumId}&t={topicId}", null))
        {
            discard.StatusCode.Should().Be(HttpStatusCode.OK, await discard.Content.ReadAsStringAsync());
        }

        this.Scalar($"select count(*) from yaf_Draft where UserID = {userId}").Should().Be(0);

        (response, body) = await HtmlForms.GetAsync(browser, "/MyDrafts");

        OkPage(response, body);
        body.Should().NotContain("My unfinished reply");
        body.Should().Contain("id=\"NoDrafts\"").And.Contain("No drafts").And.Contain("You have no drafts");
    }

    [Test]
    public async Task Drafts_Are_Not_Saved_By_Guests_Or_In_Locked_Topics()
    {
        var userId = await this.RegisterAsync("LockedDrafter");
        var messageId = await this.PostTopicAsync("LockedDrafter", "A locked topic for drafts", "The first post");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var browser = await this.SignInAsync("LockedDrafter");

        var (response, body) = await HtmlForms.GetAsync(browser, $"/PostMessage?t={topicId}&f={forumId}");

        OkPage(response, body);

        // the topic is locked after the page was opened
        this.Scalar($"update yaf_Topic set Flags = Flags | 1 where TopicID = {topicId}");

        using (var save = await SaveDraftAsync(browser, body, $"/api/Draft/Save?f={forumId}&t={topicId}", null, "Too late"))
        {
            save.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // a guest has no drafts (the page has no draft script)
        using var guest = this.Host.CreateBrowser();

        (response, body) = await HtmlForms.GetAsync(guest, $"/PostTopic/{forumId}");

        body.Should().NotContain("data-draft-save-url=\"/");

        using (var save = await SaveDraftAsync(guest, body, $"/api/Draft/Save?f={forumId}", "Guest", "Guest text"))
        {
            save.StatusCode.Should().NotBe(HttpStatusCode.OK);
        }

        this.Scalar($"select count(*) from yaf_Draft where UserID = {userId}").Should().Be(0);
        this.Scalar("select count(*) from yaf_Draft where Message = 'Guest text'").Should().Be(0);
    }

    [Test]
    public async Task Topic_Drafts_Are_Discarded_And_Checked()
    {
        var userId = await this.RegisterAsync("TopicDrafter");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var browser = await this.SignInAsync("TopicDrafter");

        var (response, body) = await HtmlForms.GetAsync(browser, $"/PostTopic/{forumId}");

        OkPage(response, body);

        // the subject is cut to the length of a topic
        using (var save = await SaveDraftAsync(browser, body, $"/api/Draft/Save?f={forumId}", new string('D', 120), "A topic draft"))
        {
            save.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        this.Value($"select Subject from yaf_Draft where UserID = {userId}").Should().Be(new string('D', 100));

        using (var discard = await PostJsonAsync(browser, body, $"/api/Draft/Delete?f={forumId}", null))
        {
            discard.StatusCode.Should().Be(HttpStatusCode.OK);
            (await discard.Content.ReadAsStringAsync()).Should().Contain("The draft was discarded.");
        }

        this.Scalar($"select count(*) from yaf_Draft where UserID = {userId}").Should().Be(0);

        // without a forum
        using (var save = await SaveDraftAsync(browser, body, "/api/Draft/Save", "No forum", "No forum"))
        {
            save.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        using (var discard = await PostJsonAsync(browser, body, "/api/Draft/Delete", null))
        {
            discard.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // a locked forum
        this.Scalar($"update yaf_Forum set Flags = Flags | 1 where ForumID = {forumId}; select 1");

        try
        {
            using var save = await SaveDraftAsync(browser, body, $"/api/Draft/Save?f={forumId}", "Locked", "Locked forum");

            save.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
        finally
        {
            this.Scalar($"update yaf_Forum set Flags = Flags & ~1 where ForumID = {forumId}; select 1");
        }

        this.Scalar($"select count(*) from yaf_Draft where UserID = {userId}").Should().Be(0);
    }

    /// <summary>
    /// Saves a draft like the script of the post pages.
    /// </summary>
    private static Task<HttpResponseMessage> SaveDraftAsync(
        HttpClient browser,
        string page,
        string url,
        string subject,
        string message)
    {
        return PostJsonAsync(browser, page, url, new { subject, description = (string)null, message });
    }

    /// <summary>
    /// Sends JSON with the antiforgery token of the page in the header (like the scripts).
    /// </summary>
    private static async Task<HttpResponseMessage> PostJsonAsync(HttpClient browser, string page, string url, object value)
    {
        var token = AntiForgeryToken().Match(page);

        using var request = new HttpRequestMessage(HttpMethod.Post, url);

        request.Content = new StringContent(value is null ? string.Empty : JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");
        request.Headers.Add("RequestVerificationToken", token.Success ? WebUtility.HtmlDecode(token.Groups["token"].Value) : string.Empty);

        return await browser.SendAsync(request);
    }

    [GeneratedRegex("""name="__RequestVerificationToken"[^>]*?value="(?<token>[^"]+)""")]
    private static partial Regex AntiForgeryToken();
}
