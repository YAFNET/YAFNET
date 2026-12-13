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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Mark as unread: a member marks a topic as unread from a post on (menu of the post) or the whole topic (Tools of
/// the topic), the topic is in the unread topics again and the member gets back to the forum; when the forum was
/// marked as read later, the other topics of the forum stay read; also with the read tracking of the session; guests
/// can't.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Is_Marked_As_Unread()
    {
        var readerId = await this.RegisterAsync("MarkUnreadReader");

        var firstPost = await this.PostTopicAsync(HostApplication.AdminName, "Unread marker topic", "The first post");
        var topicId = this.TopicOf(firstPost);
        var reply = await this.ReplyAsync(HostApplication.AdminName, topicId, "The second post");
        await this.ReplyAsync(HostApplication.AdminName, topicId, "The third post");

        var otherId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Unread other topic", "Stays read"));
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var reader = await this.SignInAsync("MarkUnreadReader");

        async Task<string> UnreadTopicsAsync()
        {
            var (response, body) = await HtmlForms.GetAsync(reader, "/MyTopics?mode=4");

            OkPage(response, body);

            return body;
        }

        async Task ReadAsync(long topic)
        {
            var (response, body) = await HtmlForms.GetAsync(reader, $"/Posts/{topic}/topic");

            OkPage(response, body);
        }

        async Task<HttpResponseMessage> MarkUnreadAsync(HttpClient browser, string query)
        {
            var form = await AntiforgeryAsync(browser, $"/Posts/{topicId}/topic");

            return await browser.PostAsync($"/Posts/MarkUnread/{topicId}{query}", new FormUrlEncodedContent(form));
        }

        // the menus of the topic page have the items
        var (page, pageBody) = await HtmlForms.GetAsync(reader, $"/Posts/{topicId}/topic");

        OkPage(page, pageBody);
        pageBody.Should().Contain("Mark topic as unread").And.Contain("Mark as unread from here")
            .And.Contain($"/Posts/MarkUnread/{topicId}?m={reply}");

        await ReadAsync(otherId);

        var unread = await UnreadTopicsAsync();

        unread.Should().NotContain("Unread marker topic").And.NotContain("Unread other topic", "both topics are read");

        // the forum was marked as read later, the other topic is read only with the forum
        this.Scalar($"delete from yaf_TopicReadTracking where UserID = {readerId}; select 1");
        this.Scalar(
            $"insert into yaf_ForumReadTracking (UserID, ForumID, LastAccessDate) values ({readerId}, {forumId}, '2099-01-01 10:00:00'); select 1");

        (await UnreadTopicsAsync()).Should().NotContain("Unread marker topic").And.NotContain("Unread other topic");

        // from the second post on
        using (var marked = await MarkUnreadAsync(reader, $"?m={reply}"))
        {
            marked.StatusCode.Should().Be(HttpStatusCode.Redirect);
            marked.Headers.Location!.ToString().Should().Contain($"/{forumId}/", "the member gets back to the forum");
        }

        unread = await UnreadTopicsAsync();

        unread.Should().Contain("Unread marker topic").And.NotContain("Unread other topic", "the other topic of the forum stays read");
        unread.Should().Contain("The topic is marked as unread.");

        var readTime = this.Value($"select LastAccessDate from yaf_TopicReadTracking where UserID = {readerId} and TopicID = {topicId}");

        this.Scalar(
                $"select count(*) from yaf_Message where TopicID = {topicId} and Posted > (select LastAccessDate from yaf_TopicReadTracking where UserID = {readerId} and TopicID = {topicId})")
            .Should().Be(2, $"the second and the third post are unread ({readTime})");
        this.Scalar(
                $"select count(*) from yaf_ForumReadTracking where UserID = {readerId} and ForumID = {forumId} and LastAccessDate < '2099-01-01'")
            .Should().Be(1, "the forum is read until the time of the topic");

        // opening the topic reads it again
        await ReadAsync(topicId);

        (await UnreadTopicsAsync()).Should().NotContain("Unread marker topic");

        // the whole topic
        using (var marked = await MarkUnreadAsync(reader, string.Empty))
        {
            marked.StatusCode.Should().Be(HttpStatusCode.Redirect);
        }

        (await UnreadTopicsAsync()).Should().Contain("Unread marker topic");
        this.Scalar(
                $"select count(*) from yaf_Message where TopicID = {topicId} and Posted > (select LastAccessDate from yaf_TopicReadTracking where UserID = {readerId} and TopicID = {topicId})")
            .Should().Be(3, "all posts are unread");

        // a post of another topic is not marked
        using (var marked = await MarkUnreadAsync(reader, $"?m={firstPost + 100000}"))
        {
            marked.StatusCode.Should().Be(HttpStatusCode.Redirect);
            marked.Headers.Location!.ToString().Should().Contain($"/{topicId}/");
        }

        // guests can't
        using (var guest = this.Host.CreateBrowser())
        {
            await ReadAsync(topicId);

            using var refused = await MarkUnreadAsync(guest, string.Empty);

            refused.StatusCode.Should().NotBe(HttpStatusCode.OK);
            refused.StatusCode.Should().NotBe(HttpStatusCode.InternalServerError);
        }

        (await UnreadTopicsAsync()).Should().NotContain("Unread marker topic");

        // with the read tracking of the session
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseReadTrackingByDatabase"] = "false" });

        try
        {
            using var sessionReader = await this.SignInAsync("MarkUnreadReader");

            var (response, body) = await HtmlForms.GetAsync(sessionReader, $"/Posts/{topicId}/topic");

            OkPage(response, body);

            // the other topic is read, then the whole forum is marked as read
            (response, body) = await HtmlForms.GetAsync(sessionReader, $"/Posts/{otherId}/topic");

            OkPage(response, body);

            (response, body) = await HtmlForms.SubmitAsync(sessionReader, $"/forum/{forumId}/forum", "MarkRead");

            OkPage(response, body);

            var form = await AntiforgeryAsync(sessionReader, $"/Posts/{topicId}/topic");

            using (var marked = await sessionReader.PostAsync($"/Posts/MarkUnread/{topicId}?m={reply}", new FormUrlEncodedContent(form)))
            {
                marked.StatusCode.Should().Be(HttpStatusCode.Redirect);
            }

            (response, body) = await HtmlForms.GetAsync(sessionReader, "/MyTopics?mode=4");

            OkPage(response, body);
            body.Should().Contain("Unread marker topic", "the session keeps the read time");
            body.Should().NotContain("Unread other topic", "the other topic stays read with the forum");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseReadTrackingByDatabase"] = "true" });
        }
    }

    [Test]
    public async Task Topic_Row_Marks_The_Topic_As_Unread()
    {
        var readerId = await this.RegisterAsync("RowReader");

        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Row unread topic", "Read me in the list"));
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");
        var url = $"/api/ReadTracking/MarkUnread/{topicId}";
        var button = $"data-mark-unread-url=\"{url}\"";

        using var reader = await this.SignInAsync("RowReader");

        async Task<string> ForumAsync(HttpClient browser)
        {
            var (response, body) = await HtmlForms.GetAsync(browser, $"/forum/{forumId}/test-forum");

            OkPage(response, body);
            body.Should().Contain("Row unread topic");

            return body;
        }

        // an unread topic has no button
        (await ForumAsync(reader)).Should().NotContain(button, "the topic is unread");

        var (page, pageBody) = await HtmlForms.GetAsync(reader, $"/Posts/{topicId}/topic");

        OkPage(page, pageBody);

        var forum = await ForumAsync(reader);

        forum.Should().Contain(button, "the topic is read").And.Contain("Mark topic as unread");

        using (var marked = await PostJsonAsync(reader, forum, url, null))
        {
            marked.StatusCode.Should().Be(HttpStatusCode.OK, await marked.Content.ReadAsStringAsync());
        }

        (await ForumAsync(reader)).Should().NotContain(button, "the topic is unread again");
        this.Scalar(
                $"select count(*) from yaf_Message where TopicID = {topicId} and Posted > (select LastAccessDate from yaf_TopicReadTracking where UserID = {readerId} and TopicID = {topicId})")
            .Should().Be(1, "the post is unread");

        // unknown topic, guests
        using (var unknown = await PostJsonAsync(reader, forum, "/api/ReadTracking/MarkUnread/999999", null))
        {
            unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        using var guest = this.Host.CreateBrowser();

        var guestForum = await ForumAsync(guest);

        guestForum.Should().NotContain("data-mark-unread-url", "guests have no button");

        using (var refused = await PostJsonAsync(guest, guestForum, url, null))
        {
            refused.IsSuccessStatusCode.Should().BeFalse();
            refused.StatusCode.Should().NotBe(HttpStatusCode.InternalServerError);
        }
    }
}
