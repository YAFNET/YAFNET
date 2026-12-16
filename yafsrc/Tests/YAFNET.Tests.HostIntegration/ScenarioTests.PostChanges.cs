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
/// Changes after the reader saw a post: a post edited since the last visit of the topic shows a note with the link to
/// the changes since the visit, a reply that quotes a post edited after the quote shows a note for the quote.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Post_Changed_Since_Visit_And_Changed_Quote()
    {
        await this.RegisterAsync("ChangeAuthor");
        await this.RegisterAsync("ChangeReader");

        var messageId = await this.PostTopicAsync("ChangeAuthor", "A topic that changes", "The answer is 41");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        // the post was written yesterday, the reader opened the topic an hour ago
        this.Scalar($"update yaf_Message set Posted = '{DateTime.UtcNow.AddDays(-1):yyyy-MM-dd HH:mm:ss}Z' where MessageID = {messageId}; select 1");

        using var reader = await this.SignInAsync("ChangeReader");

        var (response, body) = await HtmlForms.GetAsync(reader, $"/topic/{topicId}/a-topic-that-changes");

        OkPage(response, body);
        body.Should().NotContain("class=\"post-changed\"", "the first visit shows no changes");

        var readerId = this.Scalar("select UserID from yaf_User where Name = 'ChangeReader'");

        this.Scalar(
            $"update yaf_TopicReadTracking set LastAccessDate = '{DateTime.UtcNow.AddHours(-1):yyyy-MM-dd HH:mm:ss}Z' where UserID = {readerId} and TopicID = {topicId}; select 1");

        // the reader quotes the post (the quote is older than the edit)
        (response, body) = await HtmlForms.SubmitAsync(
            reader,
            $"/PostMessage?t={topicId}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = $"[quote=ChangeAuthor;{messageId}]The answer is 41[/quote]I agree" });

        OkPage(response, body);

        var replyId = this.Scalar($"select max(MessageID) from yaf_Message where TopicID = {topicId}");

        this.Scalar($"update yaf_Message set Posted = '{DateTime.UtcNow.AddMinutes(-30):yyyy-MM-dd HH:mm:ss}Z' where MessageID = {replyId}; select 1");
        this.Scalar(
            $"update yaf_TopicReadTracking set LastAccessDate = '{DateTime.UtcNow.AddMinutes(-20):yyyy-MM-dd HH:mm:ss}Z' where UserID = {readerId} and TopicID = {topicId}; select 1");

        // the author changes the post
        using var author = await this.SignInAsync("ChangeAuthor");

        (response, body) = await HtmlForms.SubmitAsync(
            author,
            $"/EditMessage/{messageId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "The answer is 42", ["Input.ReasonEditor"] = "wrong number" });

        OkPage(response, body);

        // the reader sees the note at the post and at the quote
        (response, body) = await HtmlForms.GetAsync(reader, $"/topic/{topicId}/a-topic-that-changes");

        OkPage(response, body);
        body.Should().Contain("class=\"post-changed\"").And.Contain("Changed since your last visit to this topic");
        body.Should().Contain("post-changed post-changed-quote").And.Contain("The post of ChangeAuthor quoted here was changed after this reply");

        var link = $"/MessageHistory?m={messageId}&amp;since=";

        body.Should().Contain(link);

        var since = body[(body.IndexOf(link, StringComparison.Ordinal) + link.Length)..].Split('"')[0];

        // the changes since the visit
        (response, body) = await HtmlForms.GetAsync(reader, $"/MessageHistory?m={messageId}&since={since}");

        OkPage(response, body);
        body.Should().Contain("id=\"ChangesSince\"").And.Contain("id=\"diffContent\"");
        body.Should().Contain("bg-danger text-light\">1</p>").And.Contain("bg-success text-light\">2</p>");

        // the next visit shows no note for the post (the quote stays changed)
        (response, body) = await HtmlForms.GetAsync(reader, $"/topic/{topicId}/a-topic-that-changes");

        OkPage(response, body);
        body.Should().NotContain("class=\"post-changed\"").And.Contain("post-changed-quote");

        // the author sees no note for the own edit
        (response, body) = await HtmlForms.GetAsync(author, $"/topic/{topicId}/a-topic-that-changes");

        OkPage(response, body);
        body.Should().NotContain("class=\"post-changed\"");

        // an unknown time shows the history without changes
        (response, body) = await HtmlForms.GetAsync(reader, $"/MessageHistory?m={messageId}&since=-5");

        OkPage(response, body);
        body.Should().NotContain("id=\"ChangesSince\"");
    }
}
