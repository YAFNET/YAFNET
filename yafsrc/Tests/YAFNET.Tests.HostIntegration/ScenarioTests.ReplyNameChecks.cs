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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A reply: the name of a guest (too long, the name of a member, no name), a member watches the topic with the reply
/// and a quote without the quotes inside the quoted post.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Guest_And_Member_Reply_Checks()
    {
        await this.RegisterAsync("ReplyWatcher");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        // a forum where the guests have the access of the members
        var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

        var values = new Dictionary<string, string> { ["Input.Name"] = "Guest reply forum", ["Input.Description"] = "Guests reply" };
        var memberAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'Member Access'");
        var guestGroup = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Guests'").ToString();

        foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
        {
            if (Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value == guestGroup)
            {
                values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = memberAccess.ToString();
            }
        }

        var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

        OkPage(created, createdBody);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Guest reply forum'");

        var firstPost = await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Topic with guest replies");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {firstPost}");
        var page = $"/PostMessage?t={topicId}&f={forumId}";

        const string Replies = "select count(*) from yaf_Message where TopicID = {0}";

        using var guest = this.Host.CreateBrowser();

        Task<(HttpResponseMessage Response, string Body)> GuestReplyAsync(string from) =>
            HtmlForms.SubmitAsync(
                guest,
                page,
                "PostReply",
                new Dictionary<string, string> { ["Input.From"] = from, ["Input.Editor"] = "A reply of a guest", ["Input.TopicWatch"] = "true" });

        var (response, body) = await GuestReplyAsync(new string('g', 101));

        OkPage(response, body);
        body.Should().Contain("Guest Username cannot be more than 100 characters.");

        (response, body) = await GuestReplyAsync(HostApplication.AdminName);

        OkPage(response, body);
        body.Should().Contain("This name belongs to a registered member, please enter another name.");
        this.Scalar(string.Format(Replies, topicId)).Should().Be(1, "nothing is posted");

        // no name: the name of the guest user
        (response, body) = await GuestReplyAsync(string.Empty);

        OkPage(response, body);
        this.Scalar(string.Format(Replies, topicId)).Should().Be(2, Shorten(body));
        this.Value($"select u.Name from yaf_Message m join yaf_User u on u.UserID = m.UserID where m.TopicID = {topicId} order by m.MessageID desc limit 1")
            .Should().Be("Guest");
        this.Scalar($"select count(*) from yaf_WatchTopic where TopicID = {topicId}").Should().Be(0, "all guests are the same user, a guest watches no topic");

        // all guests are the same user: the reply is moved back, the post delay would refuse the posts of other guest tests
        this.Scalar($"update yaf_Message set Posted = '2025-12-01 10:00:00' where TopicID = {topicId} and Message = 'A reply of a guest'; select 1");

        // a member watches the topic with the reply
        using var member = await this.SignInAsync("ReplyWatcher");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            page,
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "A reply with watching", ["Input.TopicWatch"] = "true" });

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_WatchTopic where TopicID = {topicId} and UserID = {this.UserId("ReplyWatcher")}")
            .Should().Be(1, $"the member watches the topic: {Shorten(body)}");

        // the quote of a post with a quote (the nested quotes are removed)
        this.Scalar($"update yaf_Message set Message = '[quote=Someone]the inner quote[/quote]the own words' where MessageID = {firstPost}; select 1");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.RemoveNestedQuotes"] = "true" });

        try
        {
            (response, body) = await HtmlForms.GetAsync(member, $"{page}&q={firstPost}");

            OkPage(response, body);
            // the text of the editor (the page also shows the last posts of the topic)
            var document = await new HtmlParser().ParseDocumentAsync(body);
            var text = document.QuerySelector("textarea[name='Input.Editor']")!.TextContent;

            text.Should().Contain($";{firstPost}]the own words[/quote]").And.NotContain("the inner quote", "the nested quote is removed");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.RemoveNestedQuotes"] = "false" });
        }
    }
}
