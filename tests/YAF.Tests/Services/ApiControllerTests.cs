/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

namespace YAF.Tests.Services;

using System.Web.Http;
using System.Web.Http.Results;

using Autofac;

using Newtonsoft.Json.Linq;

using NSubstitute;

using YAF.Core.Controllers;
using YAF.Orm;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
/// The api controllers that fill the lists of the pages (forums, topics, tags, users, search, attachments, notifications):
/// who gets data, the limits of the paging, and the property names the scripts read.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ApiControllerTests
{
    private readonly ISearch search = Substitute.For<ISearch>();

    private readonly IPermissions permissions = Substitute.For<IPermissions>();

    private readonly IAspNetUsersHelper users = Substitute.For<IAspNetUsersHelper>();

    private readonly IUserDisplayName names = Substitute.For<IUserDisplayName>();

    private TestBoardContext board;

    private int alice;

    private int bob;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(this.search).As<ISearch>();
                b.RegisterInstance(this.permissions).As<IPermissions>();
                b.RegisterInstance(this.users).As<IAspNetUsersHelper>();
                b.RegisterInstance(this.names).As<IUserDisplayName>();
            },
            useDatabase: true);

        this.alice = this.board.Database.AddUser("Alice");
        this.bob = this.board.Database.AddUser("Bob");

        this.board.LoginAs(this.alice);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The forum list has only the forums with read access, grouped by category")]
    public void Forums_Test()
    {
        var category = this.board.Database.AddCategory("Cars & Bikes");
        var open = this.board.Database.AddForum("Open <1>", category);
        this.board.Database.AddForum("Hidden", category);
        this.board.GrantAccess(this.alice, open);

        var all = Content<SelectPagedGroupOptions>(new ForumController().GetForums(new SearchTopic { AllForumsOption = true }));

        all.Total.Should().Be(1);
        all.Results.Should().HaveCount(2);
        all.Results[0].children.Single().id.Should().Be("0", "the option for all forums is the first");
        all.Results[1].text.Should().Be("Cars &amp; Bikes");
        all.Results[1].children.Select(c => c.text).Should().Equal("Open &lt;1&gt;");

        Content<SelectPagedGroupOptions>(new ForumController().GetForums(new SearchTopic { SearchTerm = "OPEN" }))
            .Results.Single().children.Single().id.Should().Be(open.ToString());
        Content<SelectPagedGroupOptions>(new ForumController().GetForums(new SearchTopic { SearchTerm = "hidden" }))
            .Results.Should().BeEmpty();
    }

    [Test]
    [Description("A single forum: 0 is the option for all forums, a forum without access is not returned")]
    public void Single_Forum_Test()
    {
        var open = this.board.Database.AddForum("Open");
        var hidden = this.board.Database.AddForum("Hidden");
        this.board.GrantAccess(this.alice, open);

        Content<SelectPagedGroupOptions>(new ForumController().GetForum(0)).Results.Single().children.Single().id
            .Should().Be("0");
        Content<SelectPagedGroupOptions>(new ForumController().GetForum(open)).Results.Single().children.Single().text
            .Should().Be("Open");
        Content<SelectPagedGroupOptions>(new ForumController().GetForum(hidden)).Results.Should().BeEmpty();
    }

    [Test]
    [Description("The topics of a forum are only listed for its moderators, without the current, deleted and moved topics")]
    public void Topics_Test()
    {
        var forum = this.board.Database.AddForum();
        var current = this.AddTopicWithMessage(forum, "Current topic");
        var target = this.AddTopicWithMessage(forum, "Target topic");
        this.AddTopicWithMessage(forum, "Deleted topic", t => t.Flags = new TopicFlags { IsDeleted = true }.BitValue);
        this.AddTopicWithMessage(forum, "Moved topic", t => t.TopicMovedID = target);

        var request = new SearchTopic { ForumId = forum, TopicId = current };
        var searchRequest = new SearchTopic { ForumId = forum, TopicId = current, SearchTerm = "TOPIC" };

        new TopicController().GetTopics(request).Should().BeOfType<NotFoundResult>("a member is no moderator");

        // a moderator of another forum
        this.board.PageLoad.IsForumModerator = true;
        new TopicController().GetTopics(request).Should().BeOfType<NotFoundResult>("the user can't moderate this forum");

        this.board.GrantAccess(this.alice, forum, TestDatabase.MemberAccess | AccessFlags.Flags.ModeratorAccess);

        foreach (var search in new[] { request, searchRequest })
        {
            Content<SelectPagedOptions>(new TopicController().GetTopics(search)).Results.Select(t => t.id)
                .Should().Equal(target.ToString());
        }
    }

    [Test]
    [Description("The users are only listed for moderators, with the display name if the board uses it")]
    public void Users_Test()
    {
        this.users.GetUsersPaged(default, default, default, default, default, default, default, default, default, default)
            .ReturnsForAnyArgs([new PagedUser { UserID = 7, Name = "login", DisplayName = "Shown", TotalRows = 31 }]);

        new UserController().GetUsers(new SearchTopic()).Should().BeOfType<NotFoundResult>();

        this.board.PageLoad.IsForumModerator = true;

        foreach (var (displayName, expected) in new[] { (true, "Shown"), (false, "login") })
        {
            this.board.BoardSettings.EnableDisplayName = displayName;

            var result = Content<SelectPagedOptions>(new UserController().GetUsers(new SearchTopic()));

            result.Total.Should().Be(31);
            result.Results.Single().id.Should().Be("7");
            result.Results.Single().text.Should().Be(expected);
        }
    }

    [Test]
    [Description("The tags of the board are paged, a search finds a part of the tag in any case")]
    public void Tags_Test()
    {
        using (var db = this.board.Database.Open())
        {
            for (var i = 1; i <= 25; i++)
            {
                db.Insert(new Tag { BoardID = TestDatabase.BoardId, TagName = $"Tag{i:00}" });
            }
        }

        var first = Content<SelectPagedOptions>(new TagsController().GetBoardTags(new SearchTopic { Page = 0 }));

        first.Total.Should().Be(25);
        first.Results.Should().HaveCount(20);

        Content<SelectPagedOptions>(new TagsController().GetBoardTags(new SearchTopic { Page = 1 })).Results
            .Should().HaveCount(5);
        Content<SelectPagedOptions>(new TagsController().GetBoardTags(new SearchTopic { SearchTerm = "tAG2" })).Results
            .Select(t => t.text).Should().Equal("Tag20", "Tag21", "Tag22", "Tag23", "Tag24", "Tag25");
    }

    [Test]
    [Description("The search needs the permission of the board, the page size of the client is limited")]
    public void Search_Test()
    {
        var request = new SearchTopic { SearchTerm = "yaf", PageSize = 100000, Page = -3 };

        new SearchController().GetSearchResults(request).Should().BeOfType<NotFoundResult>("the user can't search");
        this.search.ReceivedCalls().Should().BeEmpty();

        this.permissions.Check(default).ReturnsForAnyArgs(true);
        this.search.SearchPaged(out _, default, default, default, default).ReturnsForAnyArgs(
            c =>
            {
                c[0] = 12;
                return [new SearchMessage { Topic = "Found" }];
            });

        var result = Content<SearchGridDataSet>(new SearchController().GetSearchResults(request));

        result.TotalRecords.Should().Be(12);
        result.PageSize.Should().Be(100);
        result.PageNumber.Should().Be(0);
        result.SearchResults.Single().Topic.Should().Be("Found");
        this.search.Received(1).SearchPaged(out _, 0, "yaf", 0, 100);
    }

    [Test]
    [Description("Similar titles: no result (e.g. there is no index) is an empty list")]
    public void Similar_Titles_Test()
    {
        this.search.SearchSimilar(default, default).ReturnsForAnyArgs(
            _ => null,
            _ => [new SearchMessage { Topic = "One" }, new SearchMessage { Topic = "Two" }]);

        var request = new SearchTopic { SearchTerm = "title" };

        Content<SearchGridDataSet>(new SearchController().GetSimilarTitles(request)).TotalRecords.Should().Be(0);
        Content<SearchGridDataSet>(new SearchController().GetSimilarTitles(request)).TotalRecords.Should().Be(2);
    }

    [Test]
    [Description("The user gets only the own attachments, only an image has a preview, a guest gets none")]
    public void Attachments_Test()
    {
        using (var db = this.board.Database.Open())
        {
            db.Insert(new Attachment { UserID = this.alice, FileName = "photo.png", Bytes = 2048, ContentType = "image/png" });
            db.Insert(new Attachment { UserID = this.alice, FileName = "a<b>.zip", Bytes = 1024, ContentType = "application/zip" });
            db.Insert(new Attachment { UserID = this.bob, FileName = "secret.png", Bytes = 1, ContentType = "image/png" });
        }

        var result = Content<GridDataSet>(new AttachmentController().GetAttachments(new PagedResults { PageSize = -5 }));

        result.PageSize.Should().Be(1);
        result.TotalRecords.Should().Be(2);
        result.AttachmentList.Should().HaveCount(1);

        var all = Content<GridDataSet>(new AttachmentController().GetAttachments(new PagedResults { PageSize = 500 }));

        all.PageSize.Should().Be(100);

        var image = all.AttachmentList.Single(a => a.FileName == "photo.png");
        var archive = all.AttachmentList.Single(a => a != image);

        image.DataURL.Should().Contain("resource.ashx?i=");
        image.IconImage.Should().Contain("<img").And.Contain("photo.png (2 kb)");
        archive.DataURL.Should().BeNull();
        archive.IconImage.Should().Contain("a&lt;b&gt;.zip (1 kb)").And.NotContain("<b>");

        this.board.User.IsGuest = true;

        Content<GridDataSet>(new AttachmentController().GetAttachments(new PagedResults { PageSize = 10 }))
            .AttachmentList.Should().BeEmpty("all guests are the same user");
    }

    [Test]
    [Description("The images of the own albums, the file name is the caption of an image without caption")]
    public void Album_Images_Test()
    {
        using (var db = this.board.Database.Open())
        {
            var own = (int)db.Insert(new UserAlbum { UserID = this.alice, Title = "Own", Updated = DateTime.UtcNow }, selectIdentity: true);
            var other = (int)db.Insert(new UserAlbum { UserID = this.bob, Title = "Other", Updated = DateTime.UtcNow }, selectIdentity: true);

            db.Insert(new UserAlbumImage { AlbumID = own, FileName = "a&b.png", ContentType = "image/png", Uploaded = DateTime.UtcNow });
            db.Insert(new UserAlbumImage { AlbumID = own, FileName = "c.png", Caption = "Sunset", ContentType = "image/png", Uploaded = DateTime.UtcNow });
            db.Insert(new UserAlbumImage { AlbumID = other, FileName = "d.png", ContentType = "image/png", Uploaded = DateTime.UtcNow });
        }

        var result = Content<GridDataSet>(new AlbumController().GetAlbumImages(new PagedResults { PageSize = 10 }));

        result.TotalRecords.Should().Be(2);
        result.AttachmentList.Select(a => a.FileName).Should().BeEquivalentTo("a&amp;b.png", "c.png");
        result.AttachmentList.Should().ContainSingle(a => a.IconImage.Contains("title=\"a&amp;b.png\""));
        result.AttachmentList.Should().ContainSingle(a => a.IconImage.Contains("title=\"Sunset\""));

        Content<GridDataSet>(new AlbumController().GetAlbumImages(new PagedResults { PageSize = 10, PageNumber = 5 }))
            .TotalRecords.Should().Be(0);
    }

    [Test]
    [Description("Each kind of notification has its text and icon, a topic the user can't read anymore is not shown")]
    public void Notifications_Test()
    {
        this.names.GetNameById(this.bob).Returns("<Bob>");

        var forum = this.board.Database.AddForum();
        var hidden = this.board.Database.AddForum();
        this.board.GrantAccess(this.alice, forum);

        var topic = this.AddTopicWithMessage(forum, "Readable");
        var hiddenTopic = this.AddTopicWithMessage(hidden, "Hidden");
        var deleted = this.AddTopicWithMessage(forum, "Deleted", t => t.Flags = new TopicFlags { IsDeleted = true }.BitValue);

        var kinds = new Dictionary<string, (string Icon, ActivityFlags Flags)>
        {
            ["RECEIVED_THANKS_MSG"] = ("heart", new ActivityFlags { ReceivedThanks = true }),
            ["WAS_MENTIONED_MSG"] = ("at", new ActivityFlags { WasMentioned = true }),
            ["WAS_QUOTED_MSG"] = ("quote-left", new ActivityFlags { WasQuoted = true }),
            ["WATCH_FORUM_MSG"] = ("comments", new ActivityFlags { WatchForumReply = true }),
            ["WATCH_TOPIC_MSG"] = ("comment", new ActivityFlags { WatchTopicReply = true })
        };

        using (var db = this.board.Database.Open())
        {
            foreach (var kind in kinds)
            {
                this.board.Localization.Add("DEFAULT", kind.Key, $"{kind.Key} {{0}} {{1}}");
                db.Insert(this.CreateActivity(topic, kind.Value.Flags));
            }

            db.Insert(this.CreateActivity(hiddenTopic, new ActivityFlags { WasQuoted = true }));
            db.Insert(this.CreateActivity(deleted, new ActivityFlags { WasQuoted = true }));
        }

        var items = Content<GridDataSet>(new NotifyController().GetNotifications(new PagedResults { PageSize = 50 }))
            .AttachmentList.Select(a => a.FileName).ToList();

        items.Should().HaveCount(kinds.Count);

        foreach (var kind in kinds)
        {
            items.Should().ContainSingle(i => i.Contains(kind.Key)).Which.Should().Contain($"fa-{kind.Value.Icon} ")
                .And.Contain("&lt;Bob&gt;").And.Contain("Readable");
        }
    }

    [Test]
    [Description("The scripts of the pages read these properties")]
    public void Property_Names_Test()
    {
        Names(new GridDataSet()).Should().BeEquivalentTo("PageNumber", "TotalRecords", "PageSize", "AttachmentList");
        Names(new SearchGridDataSet()).Should().BeEquivalentTo("PageNumber", "TotalRecords", "PageSize", "SearchResults");
        Names(new AttachmentItem()).Should().BeEquivalentTo("FileName", "OnClick", "IconImage", "DataURL");
        Names(new SelectPagedOptions()).Should().BeEquivalentTo("Total", "Results");
        Names(new SelectPagedGroupOptions()).Should().BeEquivalentTo("Total", "Results");
        Names(new FilesUploadStatus("a.png", 5, 3)).Should().BeEquivalentTo("name", "size", "progress", "fileID", "error");
        new FilesUploadStatus("a.png", 5, 3).progress.Should().Be("1.0");
    }

    private static IEnumerable<string> Names(object value)
    {
        return JObject.FromObject(value).Properties().Select(p => p.Name);
    }

    private static T Content<T>(IHttpActionResult result)
    {
        return result.Should().BeOfType<OkNegotiatedContentResult<T>>().Subject.Content;
    }

    private Activity CreateActivity(int topicId, ActivityFlags flags)
    {
        return new Activity
        {
            UserID = this.alice,
            FromUserID = this.bob,
            TopicID = topicId,
            MessageID = 1,
            Notification = true,
            Created = DateTime.UtcNow,
            Flags = flags.BitValue
        };
    }

    private int AddTopicWithMessage(int forumId, string subject, Action<Topic> configure = null)
    {
        var topicId = this.board.Database.AddTopic(forumId, this.bob, subject, configure);
        this.board.Database.AddMessage(topicId, this.bob);

        return topicId;
    }
}
