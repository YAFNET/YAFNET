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
/// The board index: forums with an image (locked or not), a style and a link to another website, the parts the
/// script loads (more forums, the refreshed list, the active discussions) and the buttons "mark all as read" and
/// "watch all forums".
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Uses_The_Board_Index()
    {
        await this.RegisterAsync("IndexReader");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        foreach (var (name, values) in new[]
                 {
                     ("Locked image forum", new Dictionary<string, string> { ["Input.ImageURL"] = "forum.png", ["Input.Locked"] = "true" }),
                     ("Image forum", new Dictionary<string, string> { ["Input.ImageURL"] = "/images/forum.png", ["Input.Styles"] = "color: green" }),
                     ("Link forum", new Dictionary<string, string> { ["Input.RemoteURL"] = "https://example.com/elsewhere" }),
                     ("Locked icon forum", new Dictionary<string, string> { ["Input.Locked"] = "true" })
                 })
        {
            values["Input.Name"] = name;
            values["Input.Description"] = $"The {name}";

            var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

            OkPage(created, createdBody);

            this.Scalar($"select count(*) from yaf_Forum where Name = '{name}'").Should().Be(1, Shorten(createdBody));
        }

        // a new post in the image forum
        var imageForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Image forum'");

        var (posted, postedBody) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostTopic/{imageForum}",
            "PostReply",
            new Dictionary<string, string> { ["Input.TopicSubject"] = "New in the image forum", ["Input.Editor"] = "Something new" });

        OkPage(posted, postedBody);

        using var member = await this.SignInAsync("IndexReader");

        var (response, body) = await HtmlForms.GetAsync(member, "/");

        OkPage(response, body);

        // the index shows a part of the forums, the script loads the next parts (other tests add forums)
        var forums = body;

        for (var index = 1; index <= 5; index++)
        {
            var (more, moreBody) = await HtmlForms.GetAsync(member, $"/ShowMore?index={index}");

            OkPage(more, moreBody);

            forums += moreBody;
        }

        forums.Should().Contain("forum_customimage_locked", "the locked forum shows its image as locked");
        forums.Should().Contain("forum_customimage_newposts", "the image forum shows its new post");
        forums.Should().MatchRegex(
            @"fa-lock fa-stack-1x text-warning""></i></span></a>[\s\S]{0,600}?>Locked icon forum</a>",
            "the locked forum without image shows the locked icon");
        forums.Should().Contain("https://example.com/elsewhere").And.Contain("fa-external-link-alt", "the link forum opens the other website");

        // the parts the script of the page loads
        foreach (var part in new[] { "/ShowMore?index=1", "/RefreshCategories", "/ActiveDiscussions" })
        {
            (response, body) = await HtmlForms.GetAsync(member, part);

            OkPage(response, body);
        }

        // the script requests of an index open in another tab don't change the page the member looks at
        // (the member stays in "users browsing this topic")
        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'New in the image forum'");
        var readerId = this.UserId("IndexReader");

        (response, body) = await HtmlForms.GetAsync(member, $"/topic/{topicId}/new-in-the-image-forum");

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Active where UserID = {readerId} and TopicID = {topicId}").Should().Be(1, "the member reads the topic");

        // the hover card of a user name on the topic page (a request of the script with the token of the page)
        var token = System.Text.RegularExpressions.Regex
            .Match(body, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        using (var hoverCard = new HttpRequestMessage(HttpMethod.Get, $"/api/UserInfo/GetUserInfo?userId={readerId}"))
        {
            hoverCard.Headers.Add("RequestVerificationToken", WebUtility.HtmlDecode(token));

            using var hoverCardResponse = await member.SendAsync(hoverCard);

            hoverCardResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        this.Scalar($"select count(*) from yaf_Active where UserID = {readerId} and TopicID = {topicId}")
            .Should().Be(1, "the hover card is a request of the open topic, not a visit");

        foreach (var part in new[] { "/RefreshCategories", "/ShowMore?index=1", "/ActiveDiscussions" })
        {
            (response, body) = await HtmlForms.GetAsync(member, part);

            OkPage(response, body);

            this.Scalar($"select count(*) from yaf_Active where UserID = {readerId} and TopicID = {topicId}")
                .Should().Be(1, $"{part} is a request of the open index, not a visit");
        }

        // a handler the page does not have
        using (var unknown = await member.GetAsync("/NoSuchHandler"))
        {
            unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        (response, body) = await HtmlForms.SubmitAsync(member, "/", "MarkAll");

        OkPage(response, body);

        var memberId = this.UserId("IndexReader");

        (response, body) = await HtmlForms.SubmitAsync(member, "/", "WatchAll");

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_WatchForum where UserID = {memberId}")
            .Should().BeGreaterThan(0, $"the member watches the forums: {Shorten(body)}");
    }
}
