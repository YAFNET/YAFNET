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
/// A poll in a topic: the notes for a guest (no choices), a poll with many choices that shows its voters, a member
/// that voted, an expired poll.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Polls_Show_Notes_And_Voters()
    {
        var voterId = await this.RegisterAsync("PollVoterOne");
        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        var messageId = await this.PostTopicAsync(HostApplication.AdminName, "Topic with poll notes", "Vote");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        var expiredMessage = await this.PostTopicAsync(HostApplication.AdminName, "Topic with expired poll", "Too late");
        var expiredTopicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {expiredMessage}");

        // many choices (8) and the voters are shown (16)
        this.Scalar(
            $"""
             insert into yaf_Poll (Question, UserID, Flags) values ('Which fruits?', {adminId}, 24);
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'Apple', 1);
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'Pear', 0);
             insert into yaf_PollVote (PollID, UserID, ChoiceID) values ((select max(PollID) from yaf_Poll), {voterId},
                 (select ChoiceID from yaf_Choice where Choice = 'Apple' and PollID = (select max(PollID) from yaf_Poll)));
             update yaf_Topic set PollID = (select max(PollID) from yaf_Poll) where TopicID = {topicId};
             insert into yaf_Poll (Question, UserID, Flags, Closes) values ('Closed question?', {adminId}, 0, '{DateTime.UtcNow.AddDays(-2):yyyy-MM-dd HH:mm:ss}');
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'Yes', 0);
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'No', 0);
             update yaf_Topic set PollID = (select max(PollID) from yaf_Poll) where TopicID = {expiredTopicId};
             select 1
             """);

        using var member = await this.SignInAsync("PollVoterOne");
        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.GetAsync(member, $"/topic/{topicId}/topic-with-poll-notes");

        OkPage(response, body);
        body.Should().Contain("Which fruits?");
        body.Should().Contain("You can vote for many choices.");
        body.Should().Contain("You already voted.");
        body.Should().Contain("(PollVoterOne)", "the voters of the choice are shown");

        (response, body) = await HtmlForms.GetAsync(guest, $"/topic/{topicId}/topic-with-poll-notes");

        OkPage(response, body);
        body.Should().Contain("Guests can't see poll choices and poll results.");

        (response, body) = await HtmlForms.GetAsync(member, $"/topic/{expiredTopicId}/topic-with-expired-poll");

        OkPage(response, body);
        body.Should().Contain("The poll has expired.");
        body.Should().NotContain("You can vote for many choices.");
    }
}
