/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Tests.HostIntegration;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A poll is not changed by its owner after the first vote.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Poll_With_Votes_Is_Not_Changed_By_Its_Owner()
    {
        var ownerId = await this.RegisterAsync("PollRuleOwner");
        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        var messageId = await this.PostTopicAsync("PollRuleOwner", "A poll with votes", "Vote");
        var topicId = this.TopicOf(messageId);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        this.Scalar(
            $"""
             insert into yaf_Poll (Question, UserID, Flags) values ('Tea or coffee?', {ownerId}, 0);
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'Tea', 0);
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'Coffee', 0);
             update yaf_Topic set PollID = (select max(PollID) from yaf_Poll) where TopicID = {topicId};
             update yaf_AccessMask set Flags = Flags | 16 where Name = 'Member Access';
             delete from yaf_ActiveAccess where UserID = {ownerId};
             select 1
             """);

        try
        {
            var pollId = this.Scalar($"select PollID from yaf_Topic where TopicID = {topicId}");
            var editor = $"/PollEdit?pollId={pollId}&t={topicId}&f={forumId}";

            using var owner = await this.SignInAsync("PollRuleOwner");

            var (response, body) = await HtmlForms.GetAsync(owner, editor);

            OkPage(response, body);
            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/PollEdit", "nobody voted yet");

            var token = await AntiforgeryAsync(owner, editor);

            // the first vote
            this.Scalar(
                $"""
                 insert into yaf_PollVote (PollID, UserID, ChoiceID) values ({pollId}, {adminId}, (select min(ChoiceID) from yaf_Choice where PollID = {pollId}));
                 update yaf_Choice set Votes = 1 where ChoiceID = (select min(ChoiceID) from yaf_Choice where PollID = {pollId});
                 select 1
                 """);

            (response, _) = await HtmlForms.GetAsync(owner, editor);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/Info", "the poll has a vote, the button is not shown either");

            // the form that was opened before the vote
            var choiceId = this.Scalar($"select min(ChoiceID) from yaf_Choice where PollID = {pollId}");

            token["Input.Question"] = "Do you like rain?";
            token["Input.Choices[0].ID"] = choiceId.ToString();
            token["Input.Choices[0].ChoiceName"] = "Yes";
            token["Input.Choices[1].ID"] = (choiceId + 1).ToString();
            token["Input.Choices[1].ChoiceName"] = "No";

            using (await owner.PostAsync($"/PollEdit/SavePoll?pollId={pollId}&t={topicId}&f={forumId}", new FormUrlEncodedContent(token)))
            {
                this.Value($"select Question from yaf_Poll where PollID = {pollId}").Should().Be("Tea or coffee?");
            }

            // a moderator still can
            using var admin = await this.SignInAsync(HostApplication.AdminName);

            (response, body) = await HtmlForms.GetAsync(admin, editor);

            OkPage(response, body);
            body.Should().Contain("Tea or coffee?");
        }
        finally
        {
            this.Scalar("update yaf_AccessMask set Flags = Flags & ~16 where Name = 'Member Access'; delete from yaf_ActiveAccess; select 1");
        }
    }
}
