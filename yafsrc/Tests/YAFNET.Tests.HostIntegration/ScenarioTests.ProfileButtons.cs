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
/// The profile of a user: the buttons of a friend, of a user who blocks messages, emails and friend requests (an admin
/// still sees the message and email buttons), a blog address without https, the checks of the notes and users that
/// do not exist.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Profile_Buttons_And_Checks()
    {
        var visitorId = await this.RegisterAsync("ProfileVisitor");
        var friendId = await this.RegisterAsync("ProfileFriend");
        var blockerId = await this.RegisterAsync("ProfileBlocker");

        // the friend of the visitor; the blocker blocks messages, friend requests and emails and has a blog
        this.Scalar(
            $"""
             insert into yaf_Buddy (FromUserID, ToUserID, Approved, Requested) values ({visitorId}, {friendId}, 1, '2026-12-01 10:00:00');
             insert into yaf_Buddy (FromUserID, ToUserID, Approved, Requested) values ({friendId}, {visitorId}, 1, '2026-12-01 10:00:00');
             update yaf_User set BlockFlags = 7 where UserID = {blockerId};
             update yaf_AspNetUsers set Profile_Blog = 'example.com/blocker-blog' where UserName = 'ProfileBlocker';
             select 1
             """);

        using var visitor = await this.SignInAsync("ProfileVisitor");

        var (response, friendPage) = await HtmlForms.GetAsync(visitor, $"/UserProfile/{friendId}/ProfileFriend");

        OkPage(response, friendPage);
        friendPage.Should().Contain("fa-user-minus", "the friend can be removed")
            .And.NotContain("fa-user-plus")
            .And.Contain("fa-envelope-open-text", "a message can be sent")
            .And.Contain("fa-at", "an email can be sent");

        var (_, blockerPage) = await HtmlForms.GetAsync(visitor, $"/UserProfile/{blockerId}/ProfileBlocker");

        blockerPage.Should().NotContain("fa-user-plus", "the user blocks friend requests")
            .And.NotContain("fa-user-minus")
            .And.NotContain("fa-envelope-open-text", "the user blocks messages")
            .And.NotContain("fa-at\"", "the user blocks emails");
        blockerPage.Should().Contain("href=\"https://example.com/blocker-blog\"", "the blog address gets https");

        // an admin can still send a message and an email
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (_, adminPage) = await HtmlForms.GetAsync(admin, $"/UserProfile/{blockerId}/ProfileBlocker");

        adminPage.Should().Contain("fa-envelope-open-text").And.Contain("fa-at");

        // the notes (the handlers are at the address of the forms, /user): a member is denied, a user that does not exist, a note that does not exist
        var values = await AntiforgeryAsync(visitor, $"/UserProfile/{blockerId}/ProfileBlocker");

        async Task<string> PostAsync(HttpClient browser, Dictionary<string, string> form, string url)
        {
            using var posted = await browser.PostAsync(url, new FormUrlEncodedContent(form));

            return posted.Headers.Location?.OriginalString ?? $"{(int)posted.StatusCode} {url}";
        }

        (await PostAsync(visitor, new Dictionary<string, string>(values) { ["NewNote"] = "Not allowed" }, $"/user/{blockerId}/ProfileBlocker/AddNote"))
            .Should().StartWith("/Info", "a member can't add a note");
        (await PostAsync(visitor, new Dictionary<string, string>(values), $"/user/{blockerId}/ProfileBlocker/DeleteNote?noteId=1"))
            .Should().StartWith("/Info", "a member can't delete a note");

        var adminValues = await AntiforgeryAsync(admin, $"/UserProfile/{blockerId}/ProfileBlocker");

        (await PostAsync(admin, new Dictionary<string, string>(adminValues) { ["NewNote"] = "Nobody" }, "/user/987654/nobody/AddNote"))
            .Should().StartWith("/Info", "the user does not exist");
        (await PostAsync(admin, new Dictionary<string, string>(adminValues), $"/user/{blockerId}/ProfileBlocker/DeleteNote?noteId=987654"))
            .Should().StartWith("/Info", "the note does not exist");

        this.Scalar("select count(*) from yaf_UserNote where Note in ('Not allowed', 'Nobody')").Should().Be(0);

        // users that do not exist
        foreach (var url in new[] { "/UserProfile/0/nobody", "/UserProfile/987654/nobody" })
        {
            (response, _) = await HtmlForms.GetAsync(visitor, url);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", url);
        }
    }
}
