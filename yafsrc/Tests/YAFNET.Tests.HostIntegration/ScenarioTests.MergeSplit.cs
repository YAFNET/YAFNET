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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A moderator splits posts from a topic into a new topic and merges the topics again.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Splits_Posts_Into_A_New_Topic_And_Merges_It_Back()
    {
        await this.RegisterAsync("SplitOpener");
        await this.RegisterAsync("SplitReplierOne");
        await this.RegisterAsync("SplitReplierTwo");

        var firstId = await this.PostTopicAsync("SplitOpener", "A topic to split", "The question");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {firstId}");

        var secondId = await this.ReplyAsync("SplitReplierOne", topicId, "An off-topic reply");
        var thirdId = await this.ReplyAsync("SplitReplierTwo", topicId, "Another off-topic reply");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the topic offers the pages, "split from here" selects the post and the following posts
        var (response, body) = await HtmlForms.GetAsync(admin, $"/topic/{topicId}/split");

        OkPage(response, body);
        body.Should().Contain($"/MergeTopic/{topicId}").And.Contain($"/SplitTopic/{topicId}?m={secondId}");

        (response, body) = await HtmlForms.GetAsync(admin, $"/SplitTopic/{topicId}?m={secondId}");

        OkPage(response, body);
        body.Should().MatchRegex($"value=\"{secondId}\"[^>]*checked").And.MatchRegex($"value=\"{thirdId}\"[^>]*checked");
        body.Should().MatchRegex($"value=\"{firstId}\"[^>]*disabled", "the first post stays");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/SplitTopic/{topicId}?m={secondId}",
            "New",
            new Dictionary<string, string> { ["Input.TopicSubject"] = "The split off topic" });

        OkPage(response, body);
        body.Should().Contain("2 posts were moved").And.Contain("An off-topic reply");

        var newTopicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'The split off topic'");

        this.Scalar($"select count(*) from yaf_Message where TopicID = {newTopicId}").Should().Be(2);
        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}").Should().Be(1);
        this.Scalar($"select NumPosts from yaf_Topic where TopicID = {topicId}").Should().Be(1);

        // merged back: the posts are sorted by their dates again, a link leads to the topic
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/MergeTopic/{newTopicId}",
            "Merge",
            new Dictionary<string, string> { ["Input.TopicListSelected"] = topicId.ToString() });

        OkPage(response, body);
        body.Should().Contain("The topic was merged").And.Contain("The question").And.Contain("Another off-topic reply");

        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}").Should().Be(3);
        this.Scalar($"select Position from yaf_Message where MessageID = {thirdId}").Should().Be(2);
        this.Scalar($"select NumPosts from yaf_Topic where TopicID = {topicId}").Should().Be(3);
        this.Scalar($"select TopicMovedID from yaf_Topic where TopicID = {newTopicId}").Should().Be(topicId, "the merged topic is a link");

        (response, body) = await HtmlForms.GetAsync(admin, $"/topic/{newTopicId}/link");

        OkPage(response, body);
        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith($"/topic/{topicId}/");
    }

    [Test]
    public async Task Members_Cannot_Merge_Or_Split_Topics()
    {
        await this.RegisterAsync("NoModerator");

        var messageId = await this.PostTopicAsync("NoModerator", "A topic of a member", "The text");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using var browser = await this.SignInAsync("NoModerator");

        foreach (var page in new[] { $"/MergeTopic/{topicId}", $"/SplitTopic/{topicId}" })
        {
            using var response = await browser.GetAsync(page);

            response.Headers.Location?.OriginalString.Should().Contain("/Info/", $"{page} is denied");
        }

        var (_, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/member");

        body.Should().NotContain("/MergeTopic/").And.NotContain("/SplitTopic/");
    }

    /// <summary>
    /// Posts a reply to the topic (a user waits between two posts, so every reply has its own user).
    /// </summary>
    private async Task<long> ReplyAsync(string user, long topicId, string message)
    {
        using var browser = await this.SignInAsync(user);

        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            $"/PostMessage?t={topicId}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = message });

        OkPage(response, body);

        return this.Scalar($"select max(MessageID) from yaf_Message where TopicID = {topicId}");
    }
}
