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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;

/// <summary>
/// The rules of polls and of the moderation that only one of several places checked: the results of a closed poll for its voters, the title of a topic made from a moved post and the
/// moderation log of a restored version.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Closed_Poll_Shows_Its_Results_To_The_Voters()
    {
        var voterId = await this.RegisterAsync("PollResultVoter");
        await this.RegisterAsync("PollResultReader");

        var messageId = await this.PostTopicAsync(HostApplication.AdminName, "A closed poll with votes", "Too late");
        var topicId = this.TopicOf(messageId);

        this.Scalar(
            $"""
             insert into yaf_Poll (Question, UserID, Flags, Closes) values ('Which season?', 1, 4, '{SqlDate(DateTime.UtcNow.AddDays(-2))}');
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'Springtime', 1);
             insert into yaf_Choice (PollID, Choice, Votes) values ((select max(PollID) from yaf_Poll), 'Autumn', 0);
             insert into yaf_PollVote (PollID, UserID, ChoiceID) values ((select max(PollID) from yaf_Poll), {voterId},
                 (select max(ChoiceID) from yaf_Choice where Choice = 'Springtime'));
             update yaf_Topic set PollID = (select max(PollID) from yaf_Poll) where TopicID = {topicId};
             select 1
             """);

        foreach (var name in new[] { "PollResultReader", "PollResultVoter" })
        {
            using var browser = await this.SignInAsync(name);

            var (response, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/a-closed-poll-with-votes");

            OkPage(response, body);
            body.Should().Contain("Which season?");
            body.Should().Contain("Springtime", $"{name} sees the results of the closed poll").And.Contain("aria-valuenow=\"100\"");
            body.Should().NotContain("id=\"VoteButton", "the poll is closed");
        }
    }

    [Test]
    public async Task Topic_Of_A_Moved_Post_Gets_A_Checked_Title()
    {
        await this.RegisterAsync("MoveTitleAuthor");

        var messageId = await this.PostTopicAsync(HostApplication.AdminName, "Move title source", "The source");
        var topicId = this.TopicOf(messageId);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        var reply = await this.ReplyAsync("MoveTitleAuthor", topicId, "A reply for a new topic");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // longer than the column (the field of the page has a limit, the form can be changed)
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/MoveMessage/{reply}",
            "CreateAndMove",
            new Dictionary<string, string>
            {
                ["Input.ForumListSelected"] = forumId.ToString(), ["Input.TopicSubject"] = $"  Moved title {new string('x', 200)}"
            },
            button: b => b.ClassList.Contains("visually-hidden") == false);

        OkPage(response, body);

        var title = (string)this.Value($"select t.Topic from yaf_Topic t join yaf_Message m on m.TopicID = t.TopicID where m.MessageID = {reply}");

        title.Should().StartWith("Moved title").And.HaveLength(100, "like the title of a split topic");
    }

    [Test]
    public async Task Restored_Version_Is_In_The_Moderation_Log()
    {
        await this.RegisterAsync("RestoreLogAuthor");

        var messageId = await this.PostTopicAsync("RestoreLogAuthor", "A restored version", "The first text");

        using (var author = await this.SignInAsync("RestoreLogAuthor"))
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                author,
                $"/EditMessage/{messageId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "The second text" });

            OkPage(response, body);
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (_, page) = await HtmlForms.GetAsync(admin, $"/MessageHistory?m={messageId}");

        var restore = WebUtility.HtmlDecode(Regex.Match(page, @"formaction=""([^""]*Restore[^""]*)""").Groups[1].Value);

        restore.Should().NotBeEmpty(Shorten(page));

        var token = await AntiforgeryAsync(admin, $"/MessageHistory?m={messageId}");

        using (await admin.PostAsync(restore, new FormUrlEncodedContent(token)))
        {
            this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("The first text");
        }

        this.Scalar($"select count(*) from yaf_ModerationAction where MessageID = {messageId} and Action = {(int)ModerationActionType.EditPost}")
            .Should().Be(1, "a moderator changed the post, like an edit");
    }
}
