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
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The topic page: the script loads the new posts (only the ones after the last shown post), "next topic" opens
/// the next topic, the moderator deletes the topic.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Page_Loads_New_Posts_Opens_The_Next_Topic_And_Is_Deleted()
    {
        await this.RegisterAsync("LiveReader");

        var first = await this.PostTopicAsync("LiveReader", "A live topic", "The first post");
        var topicId = this.TopicOf(first);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostMessage?t={topicId}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "A live reply" });

        OkPage(response, body);

        var reply = this.Scalar($"select max(MessageID) from yaf_Message where TopicID = {topicId}");

        using var member = await this.SignInAsync("LiveReader");

        // the address the script asks for the new posts
        (response, body) = await HtmlForms.GetAsync(member, $"/topic/{topicId}/a-live-topic");

        OkPage(response, body);

        var newPostsUrl = WebUtility.HtmlDecode(Regex.Match(body, "data-new-posts-url=\"(?<url>[^\"]+)\"").Groups["url"].Value);

        newPostsUrl.Should().NotBeEmpty("the page has the address of the new posts");

        var separator = newPostsUrl.Contains('?') ? '&' : '?';

        (response, body) = await HtmlForms.GetAsync(member, $"{newPostsUrl}{separator}pageIndex=0&after={first}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("A live reply", "the post after the shown one is loaded").And.NotContain("The first post");

        using (var none = await member.GetAsync($"{newPostsUrl}{separator}pageIndex=0&after={reply}"))
        {
            none.StatusCode.Should().Be(HttpStatusCode.NoContent, "there is no newer post");
        }

        // a newer topic (of another user, a user waits between two posts): "next topic" opens it
        var next = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "The next live topic", "Newer"));

        (response, body) = await HtmlForms.SubmitAsync(member, $"/topic/{topicId}/a-live-topic", "NextTopic");

        OkPage(response, body);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith($"/topic/{next}/", "the next topic is opened");

        // the moderator deletes the topic
        (response, body) = await HtmlForms.SubmitAsync(admin, $"/topic/{topicId}/a-live-topic", "DeleteTopic");

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Topic where TopicID = {topicId} and (Flags & 8) = 0")
            .Should().Be(0, $"the topic is deleted: {Shorten(body)}");
    }
}
