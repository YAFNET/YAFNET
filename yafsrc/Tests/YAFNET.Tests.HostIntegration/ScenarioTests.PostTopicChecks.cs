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
/// A new topic of a member: the checks of the text and the subject, the preview and the cancel, the tags, the watched
/// topic and the poll that follows; a post with a spam word with each handling of the host settings (logged, not
/// approved, rejected, the member deleted).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Posts_A_Topic_With_Checks_Tags_Watch_And_Poll()
    {
        var userId = await this.RegisterAsync("TopicChecker");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var page = $"/PostTopic/{forumId}";

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("TopicChecker");

        async Task<(HttpResponseMessage Response, string Body)> PostAsync(
            Dictionary<string, string> values,
            string handler = "PostReply")
        {
            var (response, body) = await HtmlForms.SubmitAsync(member, page, handler, values);

            OkPage(response, body);

            return (response, body);
        }

        static Dictionary<string, string> Topic(string subject, string text = "The text of the topic") =>
            new() { ["Input.TopicSubject"] = subject, ["Input.Editor"] = text };

        var topics = $"select count(*) from yaf_Topic where UserID = {userId}";

        // the checks
        (await PostAsync(Topic("An empty topic", " "))).Body.Should().Contain("Message body cannot be empty.");
        (await PostAsync(Topic(" "))).Body.Should().Contain("Please enter a subject for the topic.");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.MaxPostSize"] = "50" });

        try
        {
            (await PostAsync(Topic("A long topic", new string('x', 60)))).Body
                .Should().Contain("You have exceeded the maximum number of characters.");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.MaxPostSize"] = "32767" });
        }

        await this.PostTopicAsync(HostApplication.AdminName, "A subject that exists", "The first topic");

        (await PostAsync(Topic("A subject that exists"))).Body.Should().Contain("A topic with this subject already exists.");

        this.Scalar(topics).Should().Be(0, "no topic is posted");

        // the preview and the cancel
        (await PostAsync(Topic("Previewed", "A [b]bold[/b] preview"), "Preview")).Body.Should().Contain("<strong>bold</strong>");

        var (cancel, _) = await PostAsync(Topic("Canceled"), "Cancel");

        cancel.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/forum/", "the cancel goes back to the forum");
        this.Scalar(topics).Should().Be(0);

        // the tags and the watched topic
        var tagged = Topic("A tagged topic");

        tagged["Input.TagsValue"] = "checktag,secondtag";
        tagged["Input.TopicWatch"] = "true";

        await PostAsync(tagged);

        var topicId = this.Scalar($"select TopicID from yaf_Topic where Topic = 'A tagged topic'");

        this.Scalar($"select count(*) from yaf_TopicTag tt join yaf_Tag t on t.TagID = tt.TagID where tt.TopicID = {topicId} and t.TagName in ('checktag', 'secondtag')")
            .Should().Be(2, "the tags are added");
        this.Scalar($"select count(*) from yaf_WatchTopic where TopicID = {topicId} and UserID = {userId}")
            .Should().Be(1, "the topic is watched");

        // the poll (members have no poll access: the admin)
        var poll = Topic("A topic with a poll");

        poll["Input.AddPoll"] = "true";

        var (pollResponse, pollBody) = await HtmlForms.SubmitAsync(admin, page, "PostReply", poll);

        pollResponse.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/PollEdit", $"the poll is edited next: {Shorten(pollBody)}");
    }

    [TestCase(0, "logged")]
    [TestCase(1, "unapproved")]
    [TestCase(2, "rejected")]
    [TestCase(3, "deleted")]
    public async Task Topic_With_A_Spam_Word_Is_Handled(int handling, string outcome)
    {
        var name = $"SpamPoster{handling}";
        var subject = $"Spam topic {handling}";

        await this.RegisterAsync(name);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SpamMessageHandling"] = handling.ToString() });

        try
        {
            using var spammer = await this.SignInAsync(name);

            var before = this.Scalar("select count(*) from yaf_EventLog where Description like '%Spam Check detected possible SPAM%'");

            var (response, body) = await HtmlForms.SubmitAsync(
                spammer,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = subject, ["Input.Editor"] = "Visit sportschoenenoutletonlinenl today"
                });

            response.StatusCode.Should().Be(HttpStatusCode.OK, Shorten(body));

            this.Scalar("select count(*) from yaf_EventLog where Description like '%Spam Check detected possible SPAM%'")
                .Should().Be(before + 1, $"the spam is logged: {Shorten(body)}");

            var topics = this.Scalar($"select count(*) from yaf_Topic where Topic = '{subject}'");
            var approved = this.Scalar(
                $"select count(*) from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = '{subject}' and (m.Flags & 16) = 16");

            switch (outcome)
            {
                case "logged":
                    approved.Should().Be(1, "the topic is posted");
                    break;
                case "unapproved":
                    topics.Should().Be(1, "the topic is posted");
                    approved.Should().Be(0, "the topic waits for the approval");
                    break;
                case "rejected":
                    topics.Should().Be(0, "the topic is rejected");
                    body.Should().Contain("detected as SPAM");
                    break;
                default:
                    topics.Should().Be(0, "nothing is posted");
                    this.Scalar($"select count(*) from yaf_User where Name = '{name}'").Should().Be(0, "the member is deleted");
                    break;
            }

            this.Scalar("select count(*) from yaf_EventLog where Description like '%SSpam Check%'")
                .Should().Be(0, "the log entry starts with the text");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SpamMessageHandling"] = "0" });
        }
    }
}
