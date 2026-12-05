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

namespace YAF.Tests.Services;

using System.IO;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Html;

using YAF.Core.Extensions;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Models;
using YAF.Web.HtmlHelpers;

/// <summary>
/// The location of an active user (Active Users, admin dashboard): the text of the page and the links to the
/// forum, the topic, the album and the profile.
/// </summary>
[TestFixture]
public class ActiveLocationTests
{
    private TestBoardContext board;

    private int ownerId;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.ownerId = this.board.Database.AddUser("AlbumOwner", u => u.DisplayName = "Album Owner");
    }

    [TearDown]
    public void TearDown()
    {
        this.board.Dispose();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("TaskManager")]
    [Description("No page or a page that no longer exists is shown as the board index")]
    public void Unknown_Page_Is_The_Board_Index_Test(string page)
    {
        Location(page).Should().Be("[ACTIVELOCATION.MAINPAGE]");
    }

    [Test]
    [Description("A page without its own location shows the text of the page")]
    public void Page_Text_Test()
    {
        Location("Members").Should().Be("[ACTIVELOCATION.MEMBERS]");
        Location("Profile_EditProfile").Should().Be("[ACTIVELOCATION.EDIT_PROFILE]");
    }

    [Test]
    [Description("The forum page links the forum when the user can see the forum")]
    public void Forum_Test()
    {
        var html = Location("Topics", forumId: 7, forumName: "News");

        html.Should().StartWith("[ACTIVELOCATION.FORUM]").And.Contain("href=\"/forum/7\"").And.Contain(">News</a>");

        Location("Topics", hasAccess: false, forumId: 7, forumName: "Hidden").Should().Be("[ACTIVELOCATION.FORUM]");
    }

    [Test]
    [Description("A new topic links its forum when the user can see the forum")]
    public void Post_Topic_Test()
    {
        Location("PostTopic", forumId: 7, forumName: "News").Should().Contain(">News</a>");
        Location("PostTopic", forumId: 0).Should().Be("[ACTIVELOCATION.POSTTOPIC]");
        Location("PostTopic", hasAccess: false, forumId: 7, forumName: "Hidden").Should().Be("[ACTIVELOCATION.POSTTOPIC]");
    }

    [TestCase("Posts", "[ACTIVELOCATION.POSTS]")]
    [TestCase("Post", "[ACTIVELOCATION.POSTS]")]
    [TestCase("PostMessage", "[ACTIVELOCATION.POSTMESSAGE_FULL]")]
    [TestCase("ReportPost", "[ACTIVELOCATION.REPORTPOST]. [ACTIVELOCATION.TOPICS]")]
    [TestCase("MessageHistory", "[ACTIVELOCATION.MESSAGEHISTORY]. [ACTIVELOCATION.TOPICS]")]
    [TestCase("EditMessage", "[ACTIVELOCATION.POSTS]")]
    [Description("A page of a topic links the topic and its forum")]
    public void Topic_Pages_Test(string page, string text)
    {
        var html = Location(page, forumId: 7, forumName: "News", topicId: 9, topicName: "Hello");

        html.Should().StartWith(text).And.Contain(">Hello</a>").And.Contain("[ACTIVELOCATION.TOPICINFORUM]").And.Contain(">News</a>");

        // only the topic
        Location(page, forumId: 7, forumName: "News", topicId: 9, topicName: "Hello", lastLinkOnly: true)
            .Should().Contain(">Hello</a>").And.NotContain("News");

        // a forum the user can't see: no links
        Location(page, hasAccess: false, forumId: 7, forumName: "News", topicId: 9, topicName: "Hello").Should().Be(text);
    }

    [Test]
    [Description("Only admins see that a user moderates, the others see \"moderating\"")]
    public void Moderate_Test()
    {
        Location("Moderate_Forums").Should().Be("[ACTIVELOCATION.MODERATE]");

        // a forum admin
        this.board.LoginAs(this.board.Database.AddUser("ForumAdmin"));
        this.board.PageLoad.IsAdmin = true;

        Location("Moderate_Forums").Should().Be("[ACTIVELOCATION.MODERATE]");
        Location("Moderate_ReportedPosts").Should().Be("[ACTIVELOCATION.MODERATE_REPORTEDPOSTS]");
    }

    [Test]
    [Description("Only host admins see which admin page a user opened, the others see \"admin task\"")]
    public void Admin_Pages_Test()
    {
        Location("Admin_MailQueue").Should().Be("[ACTIVELOCATION.ADMINTASK]");

        var hostAdmin = this.board.Database.AddUser("Host", u => u.Flags |= (int)UserFlags.Flags.IsHostAdmin);
        this.board.LoginAs(hostAdmin);

        Location("Admin_MailQueue").Should().Be("[ACTIVELOCATION.ADMIN_MAILQUEUE]");

        // the tabs of the host settings have no texts of their own, also a host admin sees "admin task"
        Location("Host_Setup").Should().Be("[ACTIVELOCATION.ADMINTASK]");
    }

    [Test]
    [Description("The albums of another user link the profile, the own albums are \"own albums\"")]
    public void Albums_Test()
    {
        Location("Albums", path: $"/albums/{this.ownerId}").Should().StartWith("[ACTIVELOCATION.ALBUMS_OFUSER]")
            .And.Contain(">AlbumOwner</a>");

        Location("Albums", path: $"/albums/{this.ownerId}", userId: this.ownerId).Should().Be("[ACTIVELOCATION.ALBUMS_OWN]");

        // a script call, an unknown user and a path without user
        Location("Albums", path: "/api/Album/GetAlbumImagePreview").Should().Be("[ACTIVELOCATION.ALBUMS]");
        Location("Albums", path: "/albums/999999").Should().Be("[ACTIVELOCATION.ALBUMS]");
        Location("Albums", path: "/albums").Should().Be("[ACTIVELOCATION.ALBUMS]");
    }

    [Test]
    [Description("An album of another user links the album and the profile, an own album only the album")]
    public void Album_Test()
    {
        var album = new UserAlbum { UserID = this.ownerId, Title = "Summer &amp; Sun", Updated = DateTime.UtcNow };
        album.ID = this.board.Current.GetRepository<UserAlbum>().Insert(album);

        var path = $"/album/{this.ownerId}/{album.ID}";

        Location("Album", path: path).Should().StartWith("[ACTIVELOCATION.ALBUM] ")
            .And.Contain(">Summer &amp; Sun</a>", "the title is stored encoded and shown once encoded")
            .And.Contain("[ACTIVELOCATION.ALBUM_OFUSER]").And.Contain(">AlbumOwner</a>");

        Location("Album", path: path, userId: this.ownerId).Should().StartWith("[ACTIVELOCATION.ALBUM_OWN]")
            .And.Contain(">Summer &amp; Sun</a>").And.NotContain(">AlbumOwner<");

        // an album without title is shown with its id
        var untitled = new UserAlbum { UserID = this.ownerId, Updated = DateTime.UtcNow };
        untitled.ID = this.board.Current.GetRepository<UserAlbum>().Insert(untitled);

        Location("Album", path: $"/album/{this.ownerId}/{untitled.ID}", userId: this.ownerId).Should().Contain($">{untitled.ID}</a>");

        // a script call and a deleted album
        Location("Album", path: "/api/Album/ChangeAlbumTitle").Should().Be("[ACTIVELOCATION.ALBUM]");
        Location("Album", path: $"/album/{this.ownerId}/999999").Should().Be("[ACTIVELOCATION.ALBUM]");
    }

    [Test]
    [Description("The profile of another user links the profile, the own profile is \"own profile\"")]
    public void Profile_Test()
    {
        Location("UserProfile", path: $"/user/{this.ownerId}/AlbumOwner").Should().StartWith("[ACTIVELOCATION.PROFILE_OFUSER]")
            .And.Contain(">AlbumOwner</a>");

        Location("UserProfile", path: $"/user/{this.ownerId}/AlbumOwner", userId: this.ownerId)
            .Should().Be("[ACTIVELOCATION.PROFILE_OWN]");

        Location("UserProfile", path: "/user/999999/nobody").Should().Be("[ACTIVELOCATION.PROFILE_OFUSER]");
    }

    private static string Location(
        string page,
        bool hasAccess = true,
        string path = "/",
        int userId = 0,
        int forumId = 0,
        string forumName = null,
        int topicId = 0,
        string topicName = null,
        bool lastLinkOnly = false)
    {
        var content = ActiveLocationHtmlHelper.ActiveLocation(
            null,
            userId,
            hasAccess,
            page,
            path,
            forumId,
            forumName,
            topicId,
            topicName,
            lastLinkOnly);

        return Render(content);
    }

    private static string Render(IHtmlContent content)
    {
        using var writer = new StringWriter();

        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }
}
