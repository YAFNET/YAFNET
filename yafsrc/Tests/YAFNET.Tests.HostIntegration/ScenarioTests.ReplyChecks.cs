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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A reply of a member: a post, a selected text and the multi quote are quoted (a post of another topic is not), the
/// saved draft is restored, the watched topic is no longer watched, an unknown and a locked topic are refused; the
/// moderation of the forums (new topics only, a number of posts) and of the member.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Replies_With_Quotes_Drafts_And_Watch()
    {
        var userId = await this.RegisterAsync("QuoteReplier");

        var first = await this.PostTopicAsync(HostApplication.AdminName, "A topic to quote", "The first post to quote");
        var topicId = this.TopicOf(first);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");
        var second = await this.ReplyAsync(HostApplication.AdminName, topicId, "The second post to quote");
        var other = await this.PostTopicAsync(HostApplication.AdminName, "Another topic", "A post of another topic");

        var page = $"/PostMessage?t={topicId}&f={forumId}";

        using var member = await this.SignInAsync("QuoteReplier");

        // a post and a selected text
        var (response, body) = await HtmlForms.GetAsync(member, $"{page}&q={first}");

        OkPage(response, body);

        body.Should().Contain($"[quote={HostApplication.AdminName};{first}]The first post to quote[/quote]");

        (response, body) = await HtmlForms.GetAsync(member, $"{page}&q={first}&text=only%20this%20part");

        body.Should().Contain($"[quote={HostApplication.AdminName};{first}]only this part[/quote]", "the selected text is quoted");

        // a post of another topic
        (response, _) = await HtmlForms.GetAsync(member, $"{page}&q={other}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWith("/PostMessage", "a post of another topic is not quoted");

        // the multi quote (the post of another topic is left out)
        var (_, topicPage) = await HtmlForms.GetAsync(member, $"/Posts/{topicId}/topic");

        foreach (var (message, topic) in new[] { (second, topicId), (other, this.TopicOf(other)) })
        {
            using var add = await PostJsonAsync(
                member,
                topicPage,
                "/api/MultiQuote/HandleMultiQuote",
                new { ButtonId = $"button{message}", IsMultiQuoteButton = true, MessageId = message, TopicId = topic });

            add.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        (response, body) = await HtmlForms.GetAsync(member, $"{page}&q={first}");

        body.Should().Contain($"[quote={HostApplication.AdminName};{first}]").And.Contain($"[quote={HostApplication.AdminName};{second}]")
            .And.NotContain($";{other}]", "only posts of the topic are quoted");

        // the saved draft is restored
        this.Scalar(
            $"insert into yaf_Draft (UserID, ForumID, TopicID, Message, Updated) values ({userId}, {forumId}, {topicId}, 'My saved draft', '2026-12-01 10:00:00'); select 1");

        (response, body) = await HtmlForms.GetAsync(member, page);

        body.Should().Contain("My saved draft", "the draft is restored");

        // the watched topic is no longer watched
        this.Scalar($"insert into yaf_WatchTopic (UserID, TopicID, Created) values ({userId}, {topicId}, '2026-12-01 10:00:00'); select 1");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            page,
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "My reply", ["Input.TopicWatch"] = "false" });

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId} and UserID = {userId}").Should().Be(1, Shorten(body));
        this.Scalar($"select count(*) from yaf_WatchTopic where UserID = {userId} and TopicID = {topicId}")
            .Should().Be(0, "the topic is no longer watched");

        // an unknown topic, a locked topic
        (response, _) = await HtmlForms.GetAsync(member, $"/PostMessage?t=99999&f={forumId}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the unknown topic is refused");

        this.Scalar($"update yaf_Topic set Flags = Flags | 1 where TopicID = {topicId}; select 1");

        (response, _) = await HtmlForms.GetAsync(member, page);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWith("/PostMessage", "the locked topic is refused");
    }

    [Test]
    public async Task Replies_In_Moderated_Forums_And_Of_A_Moderated_Member()
    {
        var userId = await this.RegisterAsync("ModeratedReplier");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        async Task<long> ForumAsync(string name, Dictionary<string, string> moderation)
        {
            var values = new Dictionary<string, string>(moderation)
            {
                ["Input.Name"] = name, ["Input.Description"] = name, ["Input.Moderated"] = "true"
            };

            var (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

            OkPage(response, body);

            return this.Scalar($"select ForumID from yaf_Forum where Name = '{name}'");
        }

        var newTopicsOnly = await ForumAsync(
            "Moderated new topics",
            new Dictionary<string, string> { ["Input.ModerateAllPosts"] = "false", ["Input.ModeratedPostCount"] = "0", ["Input.ModerateNewTopicOnly"] = "true" });

        var fewPosts = await ForumAsync(
            "Moderated few posts",
            new Dictionary<string, string> { ["Input.ModerateAllPosts"] = "false", ["Input.ModeratedPostCount"] = "5" });

        using var member = await this.SignInAsync("ModeratedReplier");

        async Task<long> ReplyInAsync(long forumId, string text)
        {
            var topicId = this.TopicOf((int)await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, $"Topic for {text}"));

            // the time between two posts has passed
            this.Scalar($"update yaf_Message set Posted = '2026-01-01 10:00:00' where UserID = {userId}; select 1");

            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                $"/PostMessage?t={topicId}&f={forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = text });

            OkPage(response, body);

            return this.Scalar($"select Flags & 16 from yaf_Message where TopicID = {topicId} and UserID = {userId}");
        }

        (await ReplyInAsync(newTopicsOnly, "a reply in a forum that moderates new topics")).Should().Be(16, "the reply is approved");
        (await ReplyInAsync(fewPosts, "a reply of a member with few posts")).Should().Be(0, "the reply waits for the approval");

        // a moderated member
        this.Scalar($"update yaf_User set Flags = Flags | 128 where UserID = {userId}; select 1");

        (await ReplyInAsync(firstForum, "a reply of a moderated member")).Should().Be(0, "the reply of the moderated member waits");
    }
}
