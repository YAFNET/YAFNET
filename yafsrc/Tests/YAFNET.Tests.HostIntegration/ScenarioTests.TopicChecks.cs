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
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The topic page: an unknown topic, a forum without read access (a guest is sent to the login, a member and a post
/// are refused), a reply to a closed topic or forum, no previous topic, the buttons of the moderators and of the
/// members pressed by others, a page without the unread post and the new posts of the next page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Page_Refuses_And_Warns()
    {
        await this.RegisterAsync("TopicReader");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        // a forum without access for the guests and the members, a forum with one topic
        foreach (var name in new[] { "Hidden topic forum", "Single topic forum" })
        {
            var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

            var values = new Dictionary<string, string> { ["Input.Name"] = name, ["Input.Description"] = name };

            if (name.StartsWith("Hidden", StringComparison.Ordinal))
            {
                var noAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'No Access'");
                var adminGroup = this.AdministratorsGroupId();

                foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
                {
                    var groupId = Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value;

                    if (groupId != adminGroup)
                    {
                        values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = noAccess.ToString();
                    }
                }
            }

            var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

            OkPage(created, createdBody);
        }

        var hiddenForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Hidden topic forum'");
        var singleForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Single topic forum'");

        await this.PostTopicInForumAsync(HostApplication.AdminName, hiddenForum, "Hidden checked topic");
        await this.PostTopicInForumAsync(HostApplication.AdminName, singleForum, "Single checked topic");

        var hiddenTopic = this.Scalar("select TopicID from yaf_Topic where Topic = 'Hidden checked topic'");
        var hiddenPost = $"/post/{this.Scalar($"select min(MessageID) from yaf_Message where TopicID = {hiddenTopic}")}/hidden-checked-topic";
        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'Single checked topic'");
        var topic = $"/topic/{topicId}/single-checked-topic";

        // an unknown topic
        var (response, body) = await HtmlForms.GetAsync(admin, "/topic/99999/unknown");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the topic is unknown");

        // a post with the token of the page, the redirect is followed
        async Task<(string Path, string Body)> PostAsync(HttpClient browser, string url)
        {
            using var post = await browser.PostAsync(url, new FormUrlEncodedContent(await AntiforgeryAsync(browser, topic)));

            if (post.Headers.Location is null)
            {
                return (post.RequestMessage!.RequestUri!.AbsolutePath, await post.Content.ReadAsStringAsync());
            }

            var (target, targetBody) = await HtmlForms.GetAsync(browser, post.Headers.Location.ToString());

            return (target.RequestMessage!.RequestUri!.AbsolutePath, targetBody);
        }

        // no read access: the guest logs in, the member is refused, also a post
        using (var guest = this.Host.CreateBrowser())
        {
            (response, _) = await HtmlForms.GetAsync(guest, $"/topic/{hiddenTopic}/hidden-checked-topic");

            response.RequestMessage!.RequestUri!.PathAndQuery.Should().StartWith("/Account/Login", "the guest can log in");

            (response, _) = await HtmlForms.GetAsync(guest, hiddenPost);

            response.RequestMessage!.RequestUri!.PathAndQuery.Should().StartWith("/Account/Login", "the post too");

            // the share menu and the watch button are not shown to guests
            (await PostAsync(guest, $"{topic}/EmailTopic")).Body.Should().Contain("You must be registered to send emails.");
            (await PostAsync(guest, $"{topic}/TrackTopic")).Path.Should().StartWith("/Info", "a guest can't watch a topic");

            this.Scalar($"select count(*) from yaf_WatchTopic where TopicID = {topicId}").Should().Be(0);
        }

        using var member = await this.SignInAsync("TopicReader");

        (response, _) = await HtmlForms.GetAsync(member, $"/topic/{hiddenTopic}/hidden-checked-topic");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the member has no read access");

        (await PostAsync(member, $"/topic/{hiddenTopic}/hidden-checked-topic/TrackTopic")).Path.Should().StartWith("/Info", "a post needs the read access too");
        (await PostAsync(member, "/topic/99999/unknown/TrackTopic")).Path.Should().StartWith("/Info", "a post to an unknown topic");

        // the page of a single post: no read access, unknown (also as form posts, the page has no handlers)
        (response, _) = await HtmlForms.GetAsync(member, hiddenPost);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the member has no read access to the post");

        (response, _) = await HtmlForms.GetAsync(member, "/post/99999/unknown");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the post is unknown");

        (await PostAsync(member, hiddenPost)).Path.Should().StartWith("/Info", "a form post needs the read access");
        (await PostAsync(member, "/post/99999/unknown")).Path.Should().StartWith("/Info", "a form post to an unknown post");

        // the buttons of the moderators
        foreach (var handler in new[] { "LockTopic", "UnlockTopic", "DeleteTopic" })
        {
            (await PostAsync(member, $"{topic}/{handler}")).Path.Should().StartWith("/Info", $"{handler} is for the moderators");
        }

        this.Scalar($"select count(*) from yaf_Topic where TopicID = {topicId} and (Flags & 8) = 0").Should().Be(1, "the topic is not deleted");

        // a closed topic, a closed forum
        this.Scalar($"update yaf_Topic set Flags = Flags | 1 where TopicID = {topicId}; select 1");

        (await PostAsync(member, $"{topic}/ReplyLink")).Body.Should().Contain("The topic is closed.");

        this.Scalar($"update yaf_Topic set Flags = Flags & ~1 where TopicID = {topicId}; update yaf_Forum set Flags = Flags | 1 where ForumID = {singleForum}; select 1");

        try
        {
            (await PostAsync(member, $"{topic}/ReplyLink")).Body.Should().Contain("The forum is closed.");
        }
        finally
        {
            this.Scalar($"update yaf_Forum set Flags = Flags & ~1 where ForumID = {singleForum}; select 1");
        }

        // no previous topic
        (response, body) = await HtmlForms.SubmitAsync(member, topic, "PrevTopic");

        body.Should().Contain("No more topics in this forum.");

        // a page without the unread post (it is shown from its first post)
        (response, body) = await HtmlForms.GetAsync(member, $"{topic}?p=1");

        OkPage(response, body);
        body.Should().Contain("The text of Single checked topic");

        // the new posts of the next page, of an unknown topic
        await this.ReplyAsync(HostApplication.AdminName, topicId, "The second post");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.PostsPerPage"] = "1" });

        try
        {
            using var newPosts = await member.GetAsync($"{topic}/NewPosts?pageIndex=0&after=0");

            newPosts.StatusCode.Should().Be(HttpStatusCode.OK);
            newPosts.Headers.Contains("X-Topic-More-Pages").Should().BeTrue("the topic has a next page");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.PostsPerPage"] = "20" });
        }

        using var unknown = await member.GetAsync("/topic/99999/unknown/NewPosts?pageIndex=0&after=0");

        unknown.Headers.Contains("X-Topic-More-Pages").Should().BeFalse();
        (unknown.StatusCode == HttpStatusCode.NotFound || unknown.RequestMessage!.RequestUri!.AbsolutePath != "/topic/99999/unknown/NewPosts")
            .Should().BeTrue("the topic is unknown");
    }
}
