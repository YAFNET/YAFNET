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

 * http://www.apache.org/licenses/LICENSE-2.0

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
/// A topic with a poll, a moderated forum and the users that wait for their approval on the admin dashboard.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Creates_A_Poll_And_A_Member_Votes()
    {
        var voterId = await this.RegisterAsync("Voter");

        // the access of the members has no polls
        using var author = await this.SignInAsync(HostApplication.AdminName);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        // a topic with a poll goes on to the poll editor
        var (response, body) = await HtmlForms.SubmitAsync(
            author,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.TopicSubject"] = "Which color?", ["Input.Editor"] = "Vote please", ["Input.AddPoll"] = "true"
            });

        OkPage(response, body);

        var pollEditor = response.RequestMessage!.RequestUri!.PathAndQuery;

        pollEditor.Should().StartWith("/PollEdit", Shorten(body));

        (response, body) = await HtmlForms.SubmitAsync(
            author,
            pollEditor,
            "SavePoll",
            new Dictionary<string, string>
            {
                ["Input.Question"] = "Which color is the best?",
                ["Input.Choices[0].ChoiceName"] = "Red",
                ["Input.Choices[1].ChoiceName"] = "Blue"
            });

        OkPage(response, body);

        var pollId = this.Scalar("select PollID from yaf_Poll where Question = 'Which color is the best?'");

        pollId.Should().BeGreaterThan(0, Shorten(body));
        this.Scalar($"select count(*) from yaf_Choice where PollID = {pollId}").Should().Be(2);

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'Which color?'");

        // the vote buttons are on the topic page
        using var voter = await this.SignInAsync("Voter");

        (response, body) = await HtmlForms.SubmitAsync(
            voter,
            $"/topic/{topicId}/which-color",
            button: b => b.GetAttribute("formaction")?.Contains("/Poll/Vote/", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_PollVote where PollID = {pollId} and UserID = {voterId}")
            .Should().Be(1, $"the vote is counted: {Shorten(body)}");

        // the admin removes the poll
        (response, body) = await HtmlForms.SubmitAsync(
            author,
            $"/topic/{topicId}/which-color",
            button: b => b.GetAttribute("formaction")?.Contains("/Poll/RemovePoll/", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Poll where PollID = {pollId}").Should().Be(0, $"the poll is removed: {Shorten(body)}");
    }

    [Test]
    public async Task Posts_In_A_Moderated_Forum_Wait_For_The_Approval()
    {
        await this.RegisterAsync("Newbie1");
        await this.RegisterAsync("Newbie2");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        // a copy of the first forum where every post is moderated
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{firstForum}",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Moderated forum",
                ["Input.Description"] = "Every post is approved",
                ["Input.Moderated"] = "true",
                ["Input.ModerateAllPosts"] = "true"
            });

        OkPage(response, body);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Moderated forum'");

        forumId.Should().BeGreaterThan(0, Shorten(body));

        const string Approved = "select Flags & 16 from yaf_Message where MessageID = ";

        var approve = await this.PostTopicInForumAsync("Newbie1", forumId, "Please approve me");
        var delete = await this.PostTopicInForumAsync("Newbie2", forumId, "Please delete me");

        this.Scalar($"{Approved}{approve}").Should().Be(0, "the post waits for the approval");

        // the topic of the waiting post: the poster is told that the post is moderated, the others get the invalid
        // request (the topic has no shown posts), no error is logged
        var waitingTopic = this.Scalar($"select TopicID from yaf_Message where MessageID = {approve}");

        const string NoPostsLogged = "select count(*) from yaf_EventLog where Description like '%No posts were found for topic%'";

        var noPostsLogged = this.Scalar(NoPostsLogged);

        using (var poster = await this.SignInAsync("Newbie1"))
        {
            var (posterResponse, posterBody) = await HtmlForms.GetAsync(poster, $"/topic/{waitingTopic}/please-approve-me");

            OkPage(posterResponse, posterBody);
            posterResponse.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
            posterBody.Should().Contain("a forum moderator must approve your post");
        }

        using (var other = await this.SignInAsync("Newbie2"))
        {
            var (otherResponse, otherBody) = await HtmlForms.GetAsync(other, $"/topic/{waitingTopic}/please-approve-me");

            OkPage(otherResponse, otherBody);
            otherResponse.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
            otherBody.Should().NotContain("a forum moderator must approve your post");
        }

        this.Scalar(NoPostsLogged).Should().Be(noPostsLogged, "a topic with only waiting posts is no error");

        // the moderator sees the waiting posts
        var (moderate, moderateBody) = await HtmlForms.GetAsync(admin, "/Moderate/Moderate");

        OkPage(moderate, moderateBody);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Moderate/UnapprovedPosts/{forumId}",
            "Approve",
            button: b => b.GetAttribute("formaction")?.Contains($"messageId={approve}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"{Approved}{approve}").Should().Be(16, $"the post is approved: {Shorten(body)}");

        // the page redirects after the post: the notice is shown at once
        body.Should().Contain("Post approved.");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Moderate/UnapprovedPosts/{forumId}",
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"messageId={delete}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Message where MessageID = {delete} and (Flags & 8) = 0")
            .Should().Be(0, $"the post is deleted: {Shorten(body)}");

        body.Should().Contain("Post deleted.");
    }

    [Test]
    public async Task Admin_Handles_The_Users_That_Wait_For_The_Approval()
    {
        using var guest = this.Host.CreateBrowser();

        // registered users wait for the approval of their e-mail address
        foreach (var name in new[] { "Waiting1", "Waiting2", "Waiting3", "Waiting4", "Waiting5" })
        {
            var (registered, registeredBody) = await HtmlForms.SubmitAsync(
                guest,
                "/Account/Register",
                values: new Dictionary<string, string>
                {
                    ["Input.UserName"] = name,
                    ["Input.DisplayName"] = name,
                    ["Input.Email"] = $"{name.ToLowerInvariant()}@example.com",
                    ["Input.Password"] = HostApplication.Password,
                    ["Input.ConfirmPassword"] = HostApplication.Password
                });

            OkPage(registered, registeredBody);

            this.UserId(name).Should().BeGreaterThan(0, Shorten(registeredBody));
        }

        string Approved(string name) => $"select Flags & 2 from yaf_User where Name = '{name}'";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task ClickAsync(string handler, string name)
        {
            var id = this.UserId(name);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Admin",
                handler,
                button: b => b.GetAttribute("formaction")?.Contains($"id={id}", StringComparison.OrdinalIgnoreCase) == true);

            OkPage(response, body);
        }

        var mails = this.Mails.Sent.Count;

        await ClickAsync("ResendEmail", "Waiting1");

        this.Mails.Sent.Count.Should().BeGreaterThan(mails, "the verification mail is sent again");

        await ClickAsync("Approve", "Waiting1");

        this.Scalar(Approved("Waiting1")).Should().Be(2, "the user is approved");

        await ClickAsync("Delete", "Waiting2");

        this.UserId("Waiting2").Should().Be(0, "the user is deleted");

        var (all, allBody) = await HtmlForms.SubmitAsync(admin, "/Admin/Admin", "ApproveAll");

        OkPage(all, allBody);

        this.Scalar(Approved("Waiting3")).Should().Be(2, $"all users are approved: {Shorten(allBody)}");
    }

    /// <summary>
    /// The user posts a topic in the forum and returns the id of its post.
    /// </summary>
    private async Task<long> PostTopicInForumAsync(string user, long forumId, string subject)
    {
        using var browser = await this.SignInAsync(user);

        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.TopicSubject"] = subject, ["Input.Editor"] = $"The text of {subject}" });

        OkPage(response, body);

        var messageId = this.Scalar(
            $"select max(m.MessageID) from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = '{subject}'");

        messageId.Should().BeGreaterThan(0, $"the topic is posted: {Shorten(body)}");

        return messageId;
    }
}
