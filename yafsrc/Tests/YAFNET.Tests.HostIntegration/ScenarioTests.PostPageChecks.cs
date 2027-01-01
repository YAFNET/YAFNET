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

/// <summary>
/// The page of one post (/Post/{id}): a forum the guests can't read, a topic whose posts wait for the approval
/// (the poster and another member), a topic whose posts are all deleted (also on the page of the topic), and the multi
/// quote of another topic (also on the page of a topic).
/// </summary>
public partial class ScenarioTests
{
    /// <summary>
    /// The poster of a reply gets to the page of the post (/post/{id}): it needs the real-time updates like the page of
    /// the topic, otherwise the poster does not see the next replies of the other members.
    /// </summary>
    [Test]
    public async Task Topic_And_Post_Page_Have_The_Real_Time_Updates()
    {
        var messageId = await this.PostTopicInForumAsync(
            HostApplication.AdminName,
            this.Scalar("select min(ForumID) from yaf_Forum"),
            "Live updates topic");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using var guest = this.Host.CreateBrowser();

        foreach (var url in new[] { $"/topic/{topicId}/live-updates-topic", $"/post/{messageId}/live-updates-topic" })
        {
            var (page, body) = await HtmlForms.GetAsync(guest, url);

            OkPage(page, body);

            var info = Regex.Match(body, "<div id=\"live-posts\"[^>]*>").Value;

            info.Should().Contain($"data-topic-id=\"{topicId}\"", url);
            info.Should().Contain("data-last-page=\"true\"", url);
            info.Should().Contain($"data-last-message-id=\"{messageId}\"", url);

            var newPostsUrl = WebUtility.HtmlDecode(Regex.Match(info, "data-new-posts-url=\"([^\"]+)\"").Groups[1].Value);

            using var newPosts = await guest.GetAsync($"{newPostsUrl}{(newPostsUrl.Contains('?') ? '&' : '?')}pageIndex=0&after=0");

            (await newPosts.Content.ReadAsStringAsync()).Should().Contain($"id=\"post{messageId}\"", url);
        }
    }

    [Test]
    public async Task Post_Page_Of_A_Forum_Closed_To_Guests_Asks_The_Guest_To_Sign_In()
    {
        await this.RegisterAsync("PostPageReader");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");
        var noAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'No Access'").ToString();
        var guests = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Guests'").ToString();

        var values = new Dictionary<string, string> { ["Input.Name"] = "Members post forum", ["Input.Description"] = "Members only" };

        var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

        foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
        {
            if (Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value == guests)
            {
                values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = noAccess;
            }
        }

        var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

        OkPage(created, createdBody);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Members post forum'");

        var messageId = await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Members post topic");

        using var guest = this.Host.CreateBrowser();

        using (var response = await guest.GetAsync($"/post/{messageId}/members-post-topic"))
        {
            response.Headers.Location!.OriginalString.Should().Contain("Login", "a guest is asked to sign in");
        }

        using var member = await this.SignInAsync("PostPageReader");

        var (page, body) = await HtmlForms.GetAsync(member, $"/post/{messageId}/members-post-topic");

        OkPage(page, body);
        body.Should().Contain("The text of Members post topic", "a member can read the forum");
    }

    [Test]
    public async Task Post_Page_Of_A_Topic_Without_Visible_Posts_Shows_An_Info()
    {
        await this.RegisterAsync("PostPagePoster");
        await this.RegisterAsync("PostPageOther");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        var waiting = await this.PostTopicInForumAsync("PostPagePoster", forumId, "Post page waiting topic");
        var deleted = await this.PostTopicInForumAsync("PostPageOther", forumId, "Post page deleted topic");

        // the post waits for the approval of a moderator, the other post is deleted (the topic is not)
        this.Scalar($"update yaf_Message set Flags = Flags & ~16 where MessageID = {waiting}; select 1");
        this.Scalar($"update yaf_Message set Flags = Flags | 8 where MessageID = {deleted}; select 1");

        using var poster = await this.SignInAsync("PostPagePoster");
        using var other = await this.SignInAsync("PostPageOther");

        async Task<string> InfoAsync(HttpClient browser, long messageId, string slug)
        {
            using var response = await browser.GetAsync($"/post/{messageId}/{slug}");

            response.StatusCode.Should().Be(HttpStatusCode.Redirect);

            return response.Headers.Location!.OriginalString;
        }

        (await InfoAsync(poster, waiting, "post-page-waiting-topic")).Should().EndWith("/Info/1", "the poster is told that the post is moderated");
        (await InfoAsync(other, waiting, "post-page-waiting-topic")).Should().EndWith("/Info/6", "the post is not shown to another member");

        (await InfoAsync(poster, deleted, "post-page-deleted-topic")).Should().EndWith("/Info/6", "the deleted posts are not shown");

        // the same on the page of the topic
        using (var topicPage = await poster.GetAsync($"/topic/{this.TopicOf((int)deleted)}/post-page-deleted-topic"))
        {
            topicPage.Headers.Location!.OriginalString.Should().EndWith("/Info/6", "the topic has no posts to show");
        }

        // the missing posts are logged by each page with its own name
        foreach (var source in new[] { "YAF.Pages.PostModel", "YAF.Pages.PostsModel" })
        {
            this.Scalar($"select count(*) from yaf_EventLog where Source = '{source}' and Description like '%No posts were found for topic%'")
                .Should().Be(1, source);
        }

        // the logged error is expected
        this.errorsBefore = this.EventLogErrors();
    }

    [Test]
    public async Task Post_Page_Clears_The_Multi_Quote_Of_Another_Topic()
    {
        await this.RegisterAsync("PostPageQuoter");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        var first = await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Post page quote topic");
        var other = await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Post page other topic");

        using var member = await this.SignInAsync("PostPageQuoter");

        var (_, page) = await HtmlForms.GetAsync(member, $"/Post/{first}/topic");

        using (var add = await PostJsonAsync(
                   member,
                   page,
                   "/api/MultiQuote/HandleMultiQuote",
                   new { ButtonId = $"button{first}", IsMultiQuoteButton = true, MessageId = first, TopicId = this.TopicOf((int)first) }))
        {
            add.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        string Checkbox(string html) => Regex.Match(html, $@"<input[^>]*id=""multiQuote{first}""[^>]*>").Value;

        (_, page) = await HtmlForms.GetAsync(member, $"/Post/{first}/topic");

        Checkbox(page).Should().Contain("checked", "the post is selected for the multi quote");

        // the post of another topic: the selection of the first topic is cleared
        var (response, body) = await HtmlForms.GetAsync(member, $"/Post/{other}/topic");

        OkPage(response, body);

        (_, page) = await HtmlForms.GetAsync(member, $"/Post/{first}/topic");

        Checkbox(page).Should().NotBeEmpty().And.NotContain("checked", "the multi quote of the other topic was cleared");

        // the same on the page of a topic
        using (var add = await PostJsonAsync(
                   member,
                   page,
                   "/api/MultiQuote/HandleMultiQuote",
                   new { ButtonId = $"button{first}", IsMultiQuoteButton = true, MessageId = first, TopicId = this.TopicOf((int)first) }))
        {
            add.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        (response, body) = await HtmlForms.GetAsync(member, $"/Posts/{this.TopicOf((int)other)}/topic");

        OkPage(response, body);

        (_, page) = await HtmlForms.GetAsync(member, $"/Posts/{this.TopicOf((int)first)}/topic");

        Checkbox(page).Should().NotBeEmpty().And.NotContain("checked", "the topic page cleared the multi quote of the other topic");
    }

    [Test]
    public async Task Post_Page_Shows_The_Change_Since_The_Last_Visit()
    {
        await this.RegisterAsync("PostPageVisitor");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var post = await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Post page changed topic");

        this.Scalar($"update yaf_Message set Posted = '{SqlDate(DateTime.UtcNow.AddDays(-2))}' where MessageID = {post}");

        using var member = await this.SignInAsync("PostPageVisitor");

        var (_, page) = await HtmlForms.GetAsync(member, $"/Post/{post}/topic");

        page.Should().NotContain("class=\"post-changed\"", "the post was not changed");

        // the edit is newer than the first visit
        this.Scalar($"update yaf_Message set Edited = '{SqlDate(DateTime.UtcNow.AddMinutes(5))}', EditedBy = UserID where MessageID = {post}");

        (_, page) = await HtmlForms.GetAsync(member, $"/Post/{post}/topic");

        page.Should().Contain("class=\"post-changed\"", "the page of a post shows the change like the page of the topic");
    }
}
