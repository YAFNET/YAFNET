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

using System;
using System.Collections.Generic;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The experts of a forum: a member whose replies were accepted as answers gets the expert badge with the posts in
/// the forum, is listed below the topics of the forum and the profile shows the forum.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_With_Accepted_Answers_Is_An_Expert_Of_The_Forum()
    {
        await this.RegisterAsync("ExpertAsker1");
        await this.RegisterAsync("ExpertAsker2");
        var expertId = await this.RegisterAsync("ForumExpert");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // a new forum (the experts of a forum are cached)
        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{firstForum}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "Experts forum", ["Input.Description"] = "Questions" });

        OkPage(response, body);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Experts forum'");

        forumId.Should().BePositive(Shorten(body));

        // two questions (of two members: flood control), the replies of the expert are the answers
        using var expert = await this.SignInAsync("ForumExpert");

        long topicId = 0;

        foreach (var (asker, subject) in new[] { ("ExpertAsker1", "First expert question"), ("ExpertAsker2", "Second expert question") })
        {
            var question = await this.PostTopicInForumAsync(asker, forumId, subject);

            topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {question}");

            (response, body) = await HtmlForms.SubmitAsync(
                expert,
                $"/PostMessage?t={topicId}&f={forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "Try this" });

            OkPage(response, body);

            var answer = this.Scalar($"select max(MessageID) from yaf_Message where TopicID = {topicId} and UserID = {expertId}");

            answer.Should().BePositive(Shorten(body));

            // an hour ago: no flood control for the next reply
            this.Scalar($"update yaf_Message set Posted = '{DateTime.UtcNow.AddHours(-1):yyyy-MM-dd HH:mm:ss}Z' where MessageID = {answer}; select 1");

            // the starter accepts the reply as the answer (the topic page has cached the experts of the forum
            // already: accepting an answer resets them)
            using var starter = await this.SignInAsync(asker);

            (response, body) = await HtmlForms.SubmitAsync(
                                   starter,
                                   $"/topic/{topicId}/{subject.Replace(' ', '-')}",
                                   button: b => (b.GetAttribute("formaction") ?? string.Empty).Contains($"MarkAsAnswer/{answer}"));

            OkPage(response, body);
            this.Scalar($"select AnswerMessageId from yaf_Topic where TopicID = {topicId}").Should().Be(answer);
        }

        // the topic: the expert badge with the answer, not with the question
        (response, body) = await HtmlForms.GetAsync(admin, $"/topic/{topicId}/second-expert-question");

        OkPage(response, body);
        body.Split("post-badge-expert").Length.Should().Be(2, "only the post of the expert has the badge");

        // the forum lists the expert
        (response, body) = await HtmlForms.GetAsync(admin, $"/forum/{forumId}/experts-forum");

        OkPage(response, body);
        body.Should().Contain("id=\"ForumExperts\"").And.Contain($"data-expert=\"{expertId}\"").And.Contain("Accepted answers: 2");

        // the profile shows the forum
        (response, body) = await HtmlForms.GetAsync(admin, $"/UserProfile/{expertId}/ForumExpert");

        OkPage(response, body);
        body.Should().Contain("id=\"KnownFor\"").And.Contain($"data-forum=\"{forumId}\"");
    }
}
