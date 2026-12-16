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
/// A conversation in a topic: a reply to a reply shows "In reply to" and the link of the conversation, the conversation
/// page shows the posts that reply to each other as a tree, without the first post.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Replies_To_Replies_Are_A_Conversation()
    {
        await this.RegisterAsync("Talker1");
        await this.RegisterAsync("Talker2");

        var first = await this.PostTopicAsync(HostApplication.AdminName, "A topic with a conversation", "What do you think?");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {first}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        // Talker1 replies to the first post, Talker2 replies to the reply of Talker1
        var replies = new List<long>();

        foreach (var (talker, quoted) in new[] { ("Talker1", (long)first), ("Talker2", 0L) })
        {
            using var browser = await this.SignInAsync(talker);

            var q = quoted > 0 ? quoted : replies[^1];

            var (postResponse, postBody) = await HtmlForms.SubmitAsync(
                browser,
                $"/PostMessage?t={topicId}&f={forumId}&q={q}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = $"Reply of {talker}" });

            OkPage(postResponse, postBody);

            replies.Add(this.Scalar($"select max(MessageID) from yaf_Message where TopicID = {topicId}"));
        }

        this.Scalar($"select ReplyTo from yaf_Message where MessageID = {replies[1]}").Should().Be(replies[0]);

        using var reader = await this.SignInAsync(HostApplication.AdminName);

        // the topic: the reply shows whom it answers, both replies link the conversation, the first post does not
        var (response, body) = await HtmlForms.GetAsync(reader, $"/topic/{topicId}/a-topic-with-a-conversation");

        OkPage(response, body);
        body.Should().Contain($"data-reply-to=\"{replies[0]}\"");
        body.Should().Contain($"/Conversation/{topicId}/{replies[0]}").And.Contain($"/Conversation/{topicId}/{replies[1]}");
        body.Should().NotContain($"/Conversation/{topicId}/{first}");

        // the conversation: the two replies as a tree, the reply map
        (response, body) = await HtmlForms.GetAsync(reader, $"/Conversation/{topicId}/{replies[1]}");

        OkPage(response, body);
        body.Should().Contain("id=\"ReplyMap\"").And.Contain($"id=\"post{replies[0]}\"").And.Contain($"id=\"post{replies[1]}\"")
            .And.Contain($"data-message=\"{replies[1]}\" data-depth=\"1\"").And.Contain("id=\"ShowAllPosts\"");
        body.Should().NotContain($"id=\"post{first}\"", "the first post is not part of the conversation");

        // the first post has no conversation: its post in the topic
        (response, _) = await HtmlForms.GetAsync(reader, $"/Conversation/{topicId}/{first}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWith("/Conversation");
    }
}
