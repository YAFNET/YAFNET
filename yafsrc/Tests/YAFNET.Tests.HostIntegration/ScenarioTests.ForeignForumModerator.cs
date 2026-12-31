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
/// A moderator of one forum: topics and posts can not be moved, merged or split into a forum the user does not moderate,
/// the users of the forum are only managed by an admin; a member can not move a topic at all.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Cannot_Use_The_Topics_Of_A_Foreign_Forum()
    {
        var userId = await this.RegisterAsync("LocalModerator");
        await this.RegisterAsync("NoMover");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var ownForum = await this.CreatePrivateForumAsync(admin, "Moderated by one");
        var otherForum = await this.CreatePrivateForumAsync(admin, "Moderated by others");
        var moderatorMask = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'Moderator Access'");
        var memberMask = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'Member Access'");

        // the user reads both forums and moderates one of them
        this.Scalar(
            $"""
             insert into yaf_UserForum (UserID, ForumID, AccessMaskID, Invited, Accepted) values ({userId}, {ownForum}, {moderatorMask}, '2026-01-01', 1);
             insert into yaf_UserForum (UserID, ForumID, AccessMaskID, Invited, Accepted) values ({userId}, {otherForum}, {memberMask}, '2026-01-01', 1);
             delete from yaf_ActiveAccess where UserID = {userId};
             select 1
             """);

        await this.PostTopicInForumAsync(HostApplication.AdminName, ownForum, "Own forum topic");
        await this.PostTopicInForumAsync(HostApplication.AdminName, otherForum, "Foreign forum topic");

        var topic = this.Scalar("select TopicID from yaf_Topic where Topic = 'Own forum topic'");
        var foreign = this.Scalar("select TopicID from yaf_Topic where Topic = 'Foreign forum topic'");
        var reply = await this.ReplyAsync(HostApplication.AdminName, topic, "A reply that stays");

        using var moderator = await this.SignInAsync("LocalModerator");

        var toTopic = new Dictionary<string, string> { ["Input.TopicListSelected"] = foreign.ToString() };
        var toForum = new Dictionary<string, string> { ["Input.ForumListSelected"] = otherForum.ToString(), ["Input.TopicSubject"] = "Moved away" };

        foreach (var (page, handler, values) in new[]
                 {
                     ($"/MergeTopic/{topic}", "Merge", toTopic),
                     ($"/SplitTopic/{topic}?m={reply}", "Existing", toTopic),
                     ($"/SplitTopic/{topic}?m={reply}", "New", toForum),
                     ($"/MoveMessage/{reply}", "Move", toTopic),
                     ($"/MoveMessage/{reply}", "CreateAndMove", toForum)
                 })
        {
            var (response, body) = await HtmlForms.SubmitAsync(moderator, page, handler, values);

            OkPage(response, body);
            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", $"{page} {handler}: {Shorten(body)}");
        }

        // the topics of the forum
        var moderate = $"/Moderate/Forums/{ownForum}";
        var move = await this.SelectTopicAsync(moderator, moderate, "Own forum topic");

        move["forumList"] = otherForum.ToString();
        move["Input.ForumListSelected"] = otherForum.ToString();

        var (moved, movedBody) = await HtmlForms.SubmitAsync(moderator, moderate, "Move", move);

        OkPage(moved, movedBody);
        moved.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", Shorten(movedBody));

        // the dialogs with the users of the forum are for admins
        foreach (var dialog in new[] { "AddUser", $"EditUser?userId={userId}" })
        {
            var (denied, deniedBody) = await HtmlForms.GetAsync(moderator, $"{moderate}/{dialog}");

            denied.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", $"{dialog}: {Shorten(deniedBody)}");
        }

        this.Scalar($"select ForumID from yaf_Topic where TopicID = {topic}").Should().Be(ownForum);
        this.Scalar($"select TopicMovedID is null from yaf_Topic where TopicID = {topic}").Should().Be(1);
        this.Scalar($"select TopicID from yaf_Message where MessageID = {reply}").Should().Be(topic);
        this.Scalar("select count(*) from yaf_Topic where Topic = 'Moved away'").Should().Be(0);

        // a member can not call the api of the dialog
        using var member = await this.SignInAsync("NoMover");
        var publicForum = this.Scalar("select min(ForumID) from yaf_Forum");
        var (_, index) = await HtmlForms.GetAsync(member, "/");

        using var forbidden = await PostJsonAsync(
                                  member,
                                  index,
                                  $"/api/PostsModal/MoveTopic?t={topic}&f={publicForum}",
                                  new { ForumListSelected = publicForum });

        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
