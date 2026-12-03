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

using System.Collections.Generic;
using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The bookmarks of the posts: the button of a post toggles the bookmark, the My Bookmarks page lists them with a
/// note.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Bookmarks_A_Post_Adds_A_Note_And_Removes_It()
    {
        var userId = await this.RegisterAsync("BookmarkReader");
        var messageId = await this.PostTopicAsync("BookmarkReader", "A topic with a bookmarked post", "The post to read later");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using var browser = await this.SignInAsync("BookmarkReader");

        var (response, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/bookmarks");

        OkPage(response, body);
        body.Should().Contain($"data-bookmark-url=\"/api/Bookmark/Toggle/{messageId}\"").And.Contain("aria-pressed=\"false\"");

        using (var toggle = await PostJsonAsync(browser, body, $"/api/Bookmark/Toggle/{messageId}", null))
        {
            var json = await toggle.Content.ReadAsStringAsync();

            toggle.StatusCode.Should().Be(HttpStatusCode.OK, json);
            json.Should().Contain("\"bookmarked\":true").And.Contain("Remove bookmark");
        }

        this.Scalar($"select count(*) from yaf_Bookmark where UserID = {userId} and MessageID = {messageId}").Should().Be(1);

        // the post shows the bookmark, the list has it
        (response, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/bookmarks");

        OkPage(response, body);
        body.Should().Contain("post-bookmark active").And.Contain("aria-pressed=\"true\"");

        (response, body) = await HtmlForms.GetAsync(browser, "/MyBookmarks");

        OkPage(response, body);
        body.Should().Contain("A topic with a bookmarked post").And.Contain("The post to read later");

        (response, body) = await HtmlForms.SubmitAsync(
            browser,
            "/MyBookmarks",
            "Note",
            new Dictionary<string, string> { ["note"] = "Answer this tomorrow" });

        OkPage(response, body);
        body.Should().Contain("value=\"Answer this tomorrow\"");

        // removed on the page
        (response, body) = await HtmlForms.SubmitAsync(browser, "/MyBookmarks", "Delete");

        OkPage(response, body);
        body.Should().Contain("id=\"NoBookmarks\"").And.Contain("No bookmarks yet").And.Contain("You have no bookmarks");

        this.Scalar($"select count(*) from yaf_Bookmark where UserID = {userId}").Should().Be(0);
    }

    [Test]
    public async Task Bookmarks_Are_Not_Saved_By_Guests_Or_For_Deleted_Posts()
    {
        var userId = await this.RegisterAsync("BookmarkDenied");
        var messageId = await this.PostTopicAsync("BookmarkDenied", "A topic with a deleted post", "The deleted post");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using var browser = await this.SignInAsync("BookmarkDenied");

        var (response, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/bookmarks");

        OkPage(response, body);

        // the post is deleted after the page was opened
        this.Scalar($"update yaf_Message set Flags = Flags | 8 where MessageID = {messageId}");

        using (var toggle = await PostJsonAsync(browser, body, $"/api/Bookmark/Toggle/{messageId}", null))
        {
            toggle.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        this.Scalar($"update yaf_Message set Flags = Flags & ~8 where MessageID = {messageId}");

        // a guest has no bookmark buttons and can't bookmark
        using var guest = this.Host.CreateBrowser();

        (response, body) = await HtmlForms.GetAsync(guest, $"/topic/{topicId}/bookmarks");

        body.Should().NotContain("data-bookmark-url=");

        using (var toggle = await PostJsonAsync(guest, body, $"/api/Bookmark/Toggle/{messageId}", null))
        {
            toggle.StatusCode.Should().NotBe(HttpStatusCode.OK);
        }

        this.Scalar($"select count(*) from yaf_Bookmark where UserID = {userId}").Should().Be(0);
    }
}
