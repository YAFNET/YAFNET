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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// What a post shows besides its text: the signature of the author, the note of a later edit (by a moderator),
/// the note of a deleted post with its reason and the link to the answer of a question.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Shows_Signature_Edit_Delete_And_Answer_Notes()
    {
        var signerId = await this.RegisterAsync("Signer");

        this.Scalar($"update yaf_User set Signature = 'Greetings from [b]the signer[/b]' where UserID = {signerId}; select 1");

        var firstId = await this.PostTopicAsync("Signer", "A topic with notes", "The question");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {firstId}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var replies = new List<long>();

        foreach (var text in new[] { "A reply that is deleted", "The answer" })
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/PostMessage?t={topicId}&f={forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = text });

            OkPage(response, body);

            replies.Add(this.Scalar($"select max(MessageID) from yaf_Message where TopicID = {topicId}"));
        }

        // a moderator changed the question a day later, the first reply is deleted, the second is the answer
        this.Scalar(
            $"""
             update yaf_Message set Posted = '2026-12-01 10:00:00Z', Edited = '2026-12-02 10:00:00Z',
                 EditReason = 'clearer question', IsModeratorChanged = 1 where MessageID = {firstId};
             update yaf_Message set Flags = Flags | 8, DeleteReason = 'off topic' where MessageID = {replies[0]};
             update yaf_Topic set AnswerMessageId = {replies[1]} where TopicID = {topicId};
             select 1
             """);

        var (page, html) = await HtmlForms.GetAsync(admin, $"/topic/{topicId}/a-topic-with-notes");

        OkPage(page, html);

        html.Should().Contain("post-signature", "the author has a signature").And.Contain("<strong>the signer</strong>");
        html.Should().Contain("clearer question", "the edit reason is shown");
        html.Should().Contain("post-deleted-note", "the deleted reply is shown as deleted").And.Contain("off topic");
        html.Should().NotContain("A reply that is deleted", "the text of a deleted reply is not shown");
        html.Should().Contain("post-answer-link", "the question links its answer");
    }
}
