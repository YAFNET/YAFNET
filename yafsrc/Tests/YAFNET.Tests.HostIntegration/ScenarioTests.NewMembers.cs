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
/// The limits of new members: no links, a number of posts a day and no uploads; the admin is never new.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task New_Member_Is_Limited()
    {
        await this.RegisterAsync("LimitedNewcomer");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the time between two posts is off for the test (it would refuse the second post first)
        var floodDelay = this.Scalar(
            "select coalesce(max(cast(Value as int)), 30) from yaf_Registry where lower(Name) = 'postflooddelay' and BoardID is null");

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.PostFloodDelay"] = "0",
                ["Input.NewMemberPosts"] = "5",
                ["Input.NewMemberPostsPerDay"] = "2",
                ["Input.NewMemberNoLinks"] = "true",
                ["Input.NewMemberNoUploads"] = "true"
            });

        try
        {
            using var member = await this.SignInAsync("LimitedNewcomer");

            // a link is refused (also without the protocol)
            var (response, body) = await PostTopicAsync(member, forumId, "Newcomer links", "Visit www.example.com now");

            OkPage(response, body);
            body.Should().Contain("you can not post links or images from other sites yet");
            this.Scalar("select count(*) from yaf_Topic where Topic = 'Newcomer links'").Should().Be(0);

            // two posts a day, the third is refused
            (response, body) = await PostTopicAsync(member, forumId, "Newcomer one", "The first post");
            OkPage(response, body);
            (response, body) = await PostTopicAsync(member, forumId, "Newcomer two", "The second post");
            OkPage(response, body);
            (response, body) = await PostTopicAsync(member, forumId, "Newcomer three", "The third post");
            OkPage(response, body);

            body.Should().Contain("you can write 2 posts in 24 hours", HtmlForms.PageMessages(body));
            this.Scalar("select count(*) from yaf_Topic where Topic like 'Newcomer %'").Should().Be(2);

            // no uploads in the editor, the admin has the upload dialog
            var (_, page) = await HtmlForms.GetAsync(member, $"/PostTopic/{forumId}");

            page.Should().NotContain("id=\"UploadDialog\"");

            (_, page) = await HtmlForms.GetAsync(admin, $"/PostTopic/{forumId}");

            page.Should().Contain("id=\"UploadDialog\"");

            // the admin is never new
            (response, body) = await PostTopicAsync(admin, forumId, "Admin links", "See https://www.example.com");
            OkPage(response, body);
            this.Scalar("select count(*) from yaf_Topic where Topic = 'Admin links'").Should().Be(1);
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.PostFloodDelay"] = floodDelay.ToString(),
                    ["Input.NewMemberPosts"] = "0",
                    ["Input.NewMemberPostsPerDay"] = "0",
                    ["Input.NewMemberNoLinks"] = "false",
                    ["Input.NewMemberNoUploads"] = "false"
                });
        }
    }

    [Test]
    public async Task New_Member_Sees_The_Limits_Notice()
    {
        await this.RegisterAsync("NoticeNewcomer");

        var userId = this.Scalar("select UserID from yaf_User where Name = 'NoticeNewcomer'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.NewMemberPosts"] = "3",
                ["Input.NewMemberPostsPerDay"] = "2",
                ["Input.NewMemberNoLinks"] = "true"
            });

        try
        {
            using var member = await this.SignInAsync("NoticeNewcomer");

            // the notice names the limits that are on and when they end
            var (_, page) = await HtmlForms.GetAsync(member, "/");

            page.Should().Contain("id=\"NewMemberNotice\"");
            page.Should().Contain("Welcome, NoticeNewcomer! A few limits apply while you are new");
            page.Should().Contain("data-limit=\"links\"");
            page.Should().Contain("data-limit=\"posts\"");
            page.Should().Contain("Right now 2 are left.");
            page.Should().NotContain("data-limit=\"pm\"");
            page.Should().NotContain("data-limit=\"uploads\"");
            page.Should().Contain("The limits end when you have 3 posts (you have 0).");

            // the admin is never new
            (_, page) = await HtmlForms.GetAsync(admin, "/");

            page.Should().NotContain("id=\"NewMemberNotice\"");

            // closed by the member: hidden until the browser is closed, the cookie of another user does not hide it
            page = await GetWithCookieAsync(member, $"YAF-NewMemberNotice={userId}");

            page.Should().NotContain("id=\"NewMemberNotice\"");

            page = await GetWithCookieAsync(member, $"YAF-NewMemberNotice={userId + 1000}");

            page.Should().Contain("id=\"NewMemberNotice\"");

            // the host setting switches it off
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberShowNotice"] = "false" });

            (_, page) = await HtmlForms.GetAsync(member, "/");

            page.Should().NotContain("id=\"NewMemberNotice\"");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.NewMemberPosts"] = "0",
                    ["Input.NewMemberPostsPerDay"] = "0",
                    ["Input.NewMemberNoLinks"] = "false",
                    ["Input.NewMemberShowNotice"] = "true"
                });
        }
    }

    private static async Task<string> GetWithCookieAsync(HttpClient browser, string cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");

        request.Headers.Add("Cookie", cookie);

        using var response = await browser.SendAsync(request);

        return await response.Content.ReadAsStringAsync();
    }

    private static Task<(HttpResponseMessage Response, string Body)> PostTopicAsync(
        HttpClient browser,
        long forumId,
        string subject,
        string text)
    {
        return HtmlForms.SubmitAsync(
            browser,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.TopicSubject"] = subject, ["Input.Editor"] = text });
    }
}
