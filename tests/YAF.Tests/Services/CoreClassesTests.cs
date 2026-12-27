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

using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Web;
using System.Web.Http.Results;
using System.Web.UI;
using System.Web.UI.WebControls;

using Autofac;

using NSubstitute;

using YAF.Core.Context;
using YAF.Core.Controllers;
using YAF.Core.Events;
using YAF.Core.Events.Cache;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Core.Services.Startup;
using YAF.Core.Tasks;
using YAF.Core.URLBuilder;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.EventProxies;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Events;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Interfaces.Tasks;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

using Image = System.Drawing.Image;

/// <summary>
/// The small services, helpers, tasks and repository methods of YAF.Core
/// </summary>
[TestFixture]
[NonParallelizable]
public class CoreClassesTests
{
    private readonly HttpResponseBase response = Substitute.For<HttpResponseBase>();

    private readonly IAspNetUsersHelper users = Substitute.For<IAspNetUsersHelper>();

    private readonly IAspNetRolesHelper roles = Substitute.For<IAspNetRolesHelper>();

    private readonly IThankYou thankYou = Substitute.For<IThankYou>();

    private readonly IUserDisplayName names = Substitute.For<IUserDisplayName>();

    private readonly ITaskModuleManager tasks = Substitute.For<ITaskModuleManager>();

    private TestBoardContext board;

    private int alice;

    private int bob;

    [SetUp]
    public void SetUp()
    {
        this.response.ClearReceivedCalls();
        this.response.Cookies.Returns(new HttpCookieCollection());

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(this.response).As<HttpResponseBase>();
                b.RegisterInstance(this.users).As<IAspNetUsersHelper>();
                b.RegisterInstance(this.roles).As<IAspNetRolesHelper>();
                b.RegisterType<DataBroker>().AsSelf();
                b.RegisterInstance(this.thankYou).As<IThankYou>();
                b.RegisterInstance(this.names).As<IUserDisplayName>();
                b.RegisterInstance(this.tasks).As<ITaskModuleManager>();
                b.RegisterInstance(Substitute.For<IObjectStore>()).As<IObjectStore>();
                b.RegisterType<ActivityStream>().As<IActivityStream>();
            },
            useDatabase: true);

        this.alice = this.board.Database.AddUser("Alice");
        this.bob = this.board.Database.AddUser("Bob");
        this.board.LoginAs(this.alice);
        this.names.GetNameById(Arg.Any<int>()).Returns("Name");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The address of a redirect has no html encoded characters")]
    public void Redirect_Test()
    {
        this.board.UrlBuilder.BuildUrl(Arg.Any<string>()).Returns(c => new DefaultUrlBuilder().BuildUrl(c.ArgAt<string>(0)));

        var links = this.board.Resolve<LinkBuilder>();

        links.Redirect(ForumPages.UserProfile, new { u = 5, name = "Bob" });
        this.response.Received().Redirect(Arg.Is<string>(u => u.EndsWith("g=UserProfile&u=5&name=Bob")));

        links.Redirect(ForumPages.UserProfile, false, new { u = 5, name = "Bob" });
        this.response.Received().Redirect(Arg.Is<string>(u => u.EndsWith("g=UserProfile&u=5&name=Bob")), false);

        links.AccessDenied();
        this.response.Received().Redirect(Arg.Is<string>(u => u.Contains("g=Info&i=")));

        links.GetSafeRawUrl("/a?b=\"<x>'&c").Should().Be("/a?b=%3Cx%3E%26c");
    }

    [Test]
    [Description("Who can see a page, the others are sent to the login or to the info page")]
    public void Permissions_Test()
    {
        var permissions = new Permissions(this.board.Current.ServiceLocator);

        permissions.Check(ViewPermissions.Everyone).Should().BeTrue();
        permissions.Check(ViewPermissions.RegisteredUsers).Should().BeTrue();
        permissions.Check(ViewPermissions.Nobody).Should().BeFalse();

        permissions.HandleRequest(ViewPermissions.Everyone);
        this.response.DidNotReceiveWithAnyArgs().Redirect(default);

        permissions.HandleRequest(ViewPermissions.Nobody);
        this.response.Received(1).Redirect(Arg.Is<string>(u => u.Contains("Info")));

        this.board.User.IsGuest = true;
        permissions.Check(ViewPermissions.RegisteredUsers).Should().BeFalse();
        permissions.HandleRequest(ViewPermissions.RegisteredUsers);
        this.response.Received(1).Redirect(Arg.Is<string>(u => u.Contains("Account_Login")));

        using var settings = TestAppSettings.Set("YAF.AllowLoginAndLogoff", "false");
        this.board.BoardSettings.CustomLoginRedirectUrl = "/login";
        permissions.HandleRequest(ViewPermissions.RegisteredUsers);
        this.response.Received(1).Redirect("/login");
    }

    [Test]
    [Description("The last visit of a member is in the database, of a guest in a cookie")]
    public void Last_Visit_Test()
    {
        var session = Substitute.For<ISession>();
        var cookies = new HttpCookieCollection();
        var request = Substitute.For<HttpRequestBase>();
        request.Cookies.Returns(cookies);
        var handler = new LastVisitEventHandler(session, request, this.response);

        void Load()
        {
            // a new session
            session.LastVisit.Returns((DateTime?)null);
            handler.Handle(new ForumPagePreLoadEvent());
        }

        this.board.PageLoad.PreviousVisit = new DateTime(2026, 1, 2);
        Load();
        session.Received(1).LastVisit = new DateTime(2026, 1, 2);
        this.response.Cookies.Count.Should().Be(0);

        this.board.User.IsGuest = true;
        Load();
        session.Received(1).LastVisit = DateTimeHelper.SqlDbMinTime();
        this.response.Cookies["PreviousVisit"].HttpOnly.Should().BeTrue();

        cookies.Add(new HttpCookie("PreviousVisit", "03/04/2026 05:06:07"));
        Load();
        session.Received(1).LastVisit = new DateTime(2026, 3, 4, 5, 6, 7);

        cookies["PreviousVisit"].Value = "no date";
        Load();
        session.Received(2).LastVisit = DateTimeHelper.SqlDbMinTime();
        handler.Handle(new ForumPageUnloadEvent());
    }

    [Test]
    [Description("The avatar of a user: uploaded, of the gallery or with the letters, never from another site")]
    public void Avatar_Url_Test()
    {
        this.board.BoardSettings.AvatarUpload = true;
        var avatars = new Avatars(this.board.BoardSettings);

        avatars.GetAvatarUrlForUser(5, null, true).Should().EndWith("resource.ashx?u=5");
        avatars.GetAvatarUrlForUser(5, "/images/a.png", false).Should().Be("/images/a.png");
        avatars.GetAvatarUrlForUser(5, "//example.com/a.png", false).Should().EndWith("resource.ashx?avatar=5");
        avatars.GetAvatarUrlForUser(5, "https://example.com/a.png", false).Should().EndWith("resource.ashx?avatar=5");
        avatars.GetAvatarUrlForCurrentUser().Should().EndWith($"resource.ashx?avatar={this.alice}");

        this.board.BoardSettings.AvatarUpload = false;
        avatars.GetAvatarUrlForUser(5, null, true).Should().EndWith("resource.ashx?avatar=5");
    }

    [Test]
    [Description("The logout needs the token of the session")]
    public void Logout_Token_Test()
    {
        LogoutTokenHelper.IsValid("x").Should().BeFalse();

        var token = LogoutTokenHelper.GetToken();

        LogoutTokenHelper.GetToken().Should().Be(token);
        LogoutTokenHelper.IsValid(token).Should().BeTrue();
        LogoutTokenHelper.IsValid("x").Should().BeFalse();
        LogoutTokenHelper.IsValid(null).Should().BeFalse();
    }

    [TestCase(400, 200, 100, 50)]
    [TestCase(200, 400, 50, 100)]
    [TestCase(50, 40, 50, 40)]
    [TestCase(1000, 2, 100, 1)]
    [TestCase(2, 1000, 1, 100)]
    [Description("A big image is made smaller and keeps its proportions, also a very flat one")]
    public void Resize_Image_Test(int width, int height, int newWidth, int newHeight)
    {
        using var image = CreateImage(new Bitmap(width, height), ImageFormat.Png);
        using var resized = Image.FromStream(ImageHelper.GetResizedImageStreamFromImage(image, 100, 100));

        resized.Size.Should().Be(new Size(newWidth, newHeight));
        resized.RawFormat.Should().Be(ImageFormat.Png);
    }

    [Test]
    [Description("A photo of a phone is saved turned with its orientation in the file, it must not lie on its side when it is made smaller")]
    public void Resize_Rotated_Photo_Test()
    {
        using var source = new Bitmap(400, 200);

        using (var graphics = Graphics.FromImage(source))
        {
            graphics.Clear(Color.Blue);
            graphics.FillRectangle(Brushes.Red, 0, 0, 200, 200);
        }

        // 6: turned clockwise by 90 degrees when it is shown
        var orientation = (PropertyItem)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(PropertyItem));
        orientation.Id = 0x0112;
        orientation.Type = 3;
        orientation.Len = 2;
        orientation.Value = [6, 0];
        source.SetPropertyItem(orientation);

        using var image = CreateImage(source, ImageFormat.Jpeg);
        image.PropertyIdList.Should().Contain(0x0112);

        using var resized = new Bitmap(ImageHelper.GetResizedImageStreamFromImage(image, 100, 100));

        resized.Size.Should().Be(new Size(50, 100));
        resized.GetPixel(25, 10).R.Should().BeGreaterThan(200, "the left side is the top");
        resized.GetPixel(25, 90).B.Should().BeGreaterThan(200);
    }

    [Test]
    [Description("Finding controls in the page")]
    public void Find_Control_Test()
    {
        using var root = new Page();
        var inner = new Panel { ID = "inner" };
        var label = new Label { ID = "label" };
        root.Controls.Add(inner);
        inner.Controls.Add(label);

        root.FindControlRecursive("label").Should().BeSameAs(label);
        root.FindControlRecursive("none").Should().BeNull();
        root.FindControlRecursiveAs<Label>("label").Should().BeSameAs(label);
        root.FindControlRecursiveAs<TextBox>("label").Should().BeNull();
        inner.FindControlRecursiveBoth("label").Should().BeSameAs(label);
        inner.FindControlRecursiveBothAs<TextBox>("label").Should().BeNull();
        label.FindControlRecursiveReverse("none").Should().BeNull();
        inner.FindControlType<Label>().Should().ContainSingle();

        ControlHelper.MakeCssIncludeControl("a.css").Attributes["rel"].Should().Be("stylesheet");
        ControlHelper.MakeCssControl("b{}").InnerHtml.Should().Be("b{}");
        ControlHelper.MakeMetaNoIndexControl().Content.Should().Be("noindex,follow");
    }

    [Test]
    [Description("The view of the private messages in the address, an unknown one is the inbox")]
    public void Pm_View_Test()
    {
        PmViewConverter.FromQueryString("OUT").Should().Be(PmView.Outbox);
        PmViewConverter.FromQueryString("in").Should().Be(PmView.Inbox);
        PmViewConverter.FromQueryString("x").Should().Be(PmView.Inbox);
        PmViewConverter.FromQueryString(null).Should().Be(PmView.Inbox);
        PmViewConverter.ToQueryStringParam(PmView.Outbox).Should().Be("out");
        PmViewConverter.ToQueryStringParam(PmView.Inbox).Should().Be("in");
        PmViewConverter.ToQueryStringParam((PmView)9).Should().BeNull();
    }

    [Test]
    [Description("The instance is created once and can be replaced")]
    public void Safe_Provider_Test()
    {
        var count = 0;
        var provider = new SafeReadWriteProvider<string>(() => $"{++count}");

        provider.Instance.Should().Be("1");
        provider.Instance.Should().Be("1");
        provider.Instance = "x";
        provider.Instance.Should().Be("x");
    }

    [Test]
    [Description("Requests of a banned user agent and without a user agent are refused")]
    public void Banned_User_Agent_Test()
    {
        this.Repository<BannedUserAgent>().Insert(new BannedUserAgent { BoardID = 1, UserAgent = "BadBot" });

        bool Allowed(string agent)
        {
            var request = Substitute.For<HttpRequestBase>();
            request.UserAgent.Returns(agent);

            // it runs once in a request
            this.board.Current["CheckBannedUserAgents_Init"] = null;

            var service = new StartupCheckBannedUserAgents(
                this.board.Cache, this.response, request, this.Repository<BannedUserAgent>(), this.board.Logger);
            service.Run();

            return service.Initialized;
        }

        Allowed("Mozilla/5.0 (Windows NT 10.0)").Should().BeTrue();
        this.response.DidNotReceive().Clear();
        Allowed("Mozilla/5.0 BadBot/1.0").Should().BeFalse();
        Allowed(null).Should().BeFalse();
        this.response.Received(2).Clear();
    }

    [Test]
    [Description("Thanks: only for members, only for readable posts of others, and only once")]
    public void Thank_You_Test()
    {
        var forum = this.board.Database.AddForum("Forum");
        var topic = this.board.Database.AddTopic(forum, this.bob);
        var message = this.board.Database.AddMessage(topic, this.bob, "Hello");
        var own = this.board.Database.AddMessage(topic, this.alice, "Mine");
        this.thankYou.CreateThankYou(null, null, null, 0).ReturnsForAnyArgs(new ThankYouInfo());
        this.thankYou.GetThankYou(null, null, null, 0).ReturnsForAnyArgs(new ThankYouInfo());
        this.users.GetUser().Returns(new AspNetUsers { Id = "x", UserName = "Alice" });

        var controller = new ThankYouController();

        controller.AddThanks(message).Should().BeOfType<NotFoundResult>("the forum is not readable");
        controller.GetThanks(message).Should().BeOfType<NotFoundResult>();
        controller.RemoveThanks(message).Should().BeOfType<NotFoundResult>();

        this.board.GrantAccess(this.alice, forum);

        controller.AddThanks(own).Should().BeOfType<NotFoundResult>("no thanks for the own post");
        controller.AddThanks(message).Should().BeOfType<OkNegotiatedContentResult<ThankYouInfo>>();
        controller.AddThanks(message).Should().BeOfType<NotFoundResult>("only once");
        controller.GetThanks(message).Should().BeOfType<OkNegotiatedContentResult<ThankYouInfo>>();
        this.Repository<Thanks>().Count(t => t.MessageID == message).Should().Be(1);
        this.Repository<Activity>().Count(a => a.MessageID == message).Should().Be(2);

        controller.RemoveThanks(message).Should().BeOfType<OkNegotiatedContentResult<ThankYouInfo>>();
        this.Repository<Thanks>().Count(t => t.MessageID == message).Should().Be(0);
        this.Repository<Activity>().Count(a => a.MessageID == message).Should().Be(0);

        this.board.User.IsGuest = true;
        controller.GetThanks(message).Should().BeOfType<NotFoundResult>();
        controller.RemoveThanks(message).Should().BeOfType<NotFoundResult>();
    }

    [Test]
    [Description("The deletion of the old not approved users keeps the locked accounts, the guest and newer users")]
    public void Delete_Old_Users_Test()
    {
        int Add(string name, UserFlags.Flags flags, int days)
        {
            return this.board.Database.AddUser(
                name,
                u =>
                {
                    u.Flags = (int)flags;
                    u.Joined = DateTime.UtcNow.AddDays(-days);
                });
        }

        this.board.PageLoad.GuestUserID = Add("Guest", UserFlags.Flags.IsGuest, 100);
        var old = Add("old", UserFlags.Flags.None, 100);
        var recent = Add("recent", UserFlags.Flags.None, 1);
        var locked = Add("locked", UserFlags.Flags.IsDeleted, 100);
        this.Repository<CheckEmail>().Insert(new CheckEmail { UserID = old, Email = "x", Hash = "x", Created = DateTime.UtcNow });

        this.Repository<User>().DeleteOld(1, 10);

        this.Repository<User>().GetById(old).Should().BeNull();
        this.Repository<CheckEmail>().Count(c => c.UserID == old).Should().Be(0);
        this.Repository<User>().GetById(recent).Should().NotBeNull();
        this.Repository<User>().GetById(locked).Should().NotBeNull("a locked account is no waiting registration");
        this.Repository<User>().GetById(this.board.PageLoad.GuestUserID).Should().NotBeNull();
        this.Repository<User>().GetById(this.alice).Should().NotBeNull();
    }

    [Test]
    [Description("The medals of a role and a user: added, changed and listed")]
    public void Medals_Test()
    {
        var medal = this.Repository<Medal>().Insert(new Medal { BoardID = 1, Name = "Hero", Message = "Hero", MedalURL = "a.png", Flags = 0 });
        var group = this.Repository<Group>().Insert(new Group { BoardID = 1, Name = "Members", Flags = 0 });

        this.Repository<GroupMedal>().SaveNew(group, medal, "a", false, 1);
        this.Repository<GroupMedal>().Save(group, medal, "b", true, 2);
        var row = this.Repository<GroupMedal>().List(group, medal).Should().ContainSingle().Subject;
        row.Item2.Message.Should().Be("b");
        row.Item2.Hide.Should().BeTrue();
        row.Item3.Name.Should().Be("Members");

        this.Repository<UserMedal>().SaveNew(this.bob, medal, "a", false, 1);
        this.Repository<UserMedal>().Save(this.bob, medal, "b", true, 2);
        var user = this.Repository<UserMedal>().List(this.bob, medal).Should().ContainSingle().Subject;
        user.Item2.Message.Should().Be("b");
        user.Item2.SortOrder.Should().Be(2);
    }

    [Test]
    [Description("The notifications of a user are marked as read for a post, a topic or all")]
    public void Activity_Read_Test()
    {
        var forum = this.board.Database.AddForum("Forum");
        var topic = this.board.Database.AddTopic(forum, this.bob);
        var other = this.board.Database.AddTopic(forum, this.bob);
        var activities = this.Repository<Activity>();

        foreach (var (messageId, topicId) in new[] { (1, topic), (2, topic), (3, other), (4, other) })
        {
            activities.Insert(
                new Activity { UserID = this.alice, FromUserID = this.bob, MessageID = messageId, TopicID = topicId, Notification = true, Flags = 0, Created = DateTime.UtcNow });
        }

        List<int?> Unread()
        {
            return [.. activities.Get(a => a.UserID == this.alice && a.Notification).Select(a => a.MessageID).OrderBy(m => m)];
        }

        activities.UpdateNotification(this.alice, 1);
        Unread().Should().Equal(2, 3, 4);
        activities.UpdateTopicNotification(this.alice, topic);
        Unread().Should().Equal(3, 4);
        activities.MarkAllAsRead(this.alice);
        Unread().Should().BeEmpty();
        activities.Timeline(this.alice).Should().HaveCount(4);
    }

    [Test]
    [Description("The access of a user to an admin page and the access of a user to a forum")]
    public void Access_Test()
    {
        var pages = this.Repository<AdminPageUserAccess>();
        pages.Save(this.bob, "Admin_Medals");
        pages.Save(this.bob, "Admin_Medals");
        pages.List(this.bob).Should().ContainSingle().Which.ReadAccess.Should().BeTrue();
        pages.HasAccess(this.bob, "Admin_Medals").Should().BeTrue();
        pages.Delete(this.bob, "Admin_Medals");
        pages.HasAccess(this.bob, "Admin_Medals").Should().BeFalse();

        var forum = this.board.Database.AddForum("Forum");
        var first = this.Repository<AccessMask>().Insert(new AccessMask { BoardID = 1, Name = "A", Flags = 1, SortOrder = 1 });
        var second = this.Repository<AccessMask>().Insert(new AccessMask { BoardID = 1, Name = "B", Flags = 3, SortOrder = 1 });
        this.Repository<UserForum>().Save(this.bob, forum, first);
        this.Repository<UserForum>().Save(this.bob, forum, second);
        this.Repository<UserForum>().List(this.bob, forum).Should().ContainSingle().Which.Item3.Name.Should().Be("B");
    }

    [Test]
    [Description("The expired links of moved topics are removed, the topic itself stays")]
    public void Linked_Topic_Task_Test()
    {
        var forum = this.board.Database.AddForum("Forum");
        var topic = this.board.Database.AddTopic(forum, this.bob);
        var message = this.board.Database.AddMessage(topic, this.bob, "Hello");
        var expired = this.board.Database.AddTopic(forum, this.bob, "x", t => { t.TopicMovedID = topic; t.LinkDate = DateTime.UtcNow.AddDays(-1); });
        var valid = this.board.Database.AddTopic(forum, this.bob, "y", t => { t.TopicMovedID = topic; t.LinkDate = DateTime.UtcNow.AddDays(1); });
        var endless = this.board.Database.AddTopic(forum, this.bob, "z", t => t.TopicMovedID = topic);

        new LinkedTopicCleanUpTask { ServiceLocator = this.board.Current.ServiceLocator, Logger = this.board.Logger }.RunOnce();

        this.Repository<Topic>().Get(t => t.ForumID == forum).Select(t => t.ID).Should().BeEquivalentTo([topic, valid, endless]);
        this.Repository<Topic>().Exists(t => t.ID == expired).Should().BeFalse();
        this.Repository<Message>().GetById(message).Should().NotBeNull();
    }

    [Test]
    [Description("The finished tasks are removed, the running ones stay")]
    public void Clean_Up_Task_Test()
    {
        var manager = Substitute.For<ITaskModuleManager>();
        var running = Substitute.For<IBackgroundTask>();
        var finished = Substitute.For<IBackgroundTask>();
        running.IsRunning.Returns(true);
        manager.TaskManagerInstances.Returns(["running", "finished", "gone"]);
        manager.TryGetTask("running", out Arg.Any<IBackgroundTask>()).Returns(c => { c[1] = running; return true; });
        manager.TryGetTask("finished", out Arg.Any<IBackgroundTask>()).Returns(c => { c[1] = finished; return true; });

        using var task = new CleanUpTask();
        task.RunOnce();
        task.TaskManager = manager;
        task.RunOnce();

        manager.DidNotReceive().TryRemoveTask("running");
        manager.Received(1).TryRemoveTask("finished");
        manager.Received(1).TryRemoveTask("gone");
        finished.Received(1).Dispose();
        running.DidNotReceive().Dispose();
    }

    [Test]
    [Description("A forum is not deleted while another one is deleted, the admin gets a message")]
    public void Forum_Delete_Start_Test()
    {
        this.tasks.AreTasksRunning(Arg.Any<string[]>()).Returns(false);
        this.tasks.StartTask(Arg.Any<string>(), Arg.Any<Func<IBackgroundTask>>()).Returns(true);
        ForumDeleteTask.Start(1, 2, out var message).Should().BeTrue();
        message.Should().BeEmpty();
        ForumDeleteTask.Start(1, 2, 3, out message).Should().BeTrue();

        this.tasks.StartTask(Arg.Any<string>(), Arg.Any<Func<IBackgroundTask>>()).Returns(false);
        ForumDeleteTask.Start(1, 2, out message).Should().BeFalse();
        message.Should().Contain("another forum delete task");
        ForumDeleteTask.Start(1, 2, 3, out message).Should().BeFalse();
        message.Should().Contain("another forum delete task");

        this.tasks.AreTasksRunning(Arg.Any<string[]>()).Returns(true);
        ForumDeleteTask.Start(1, 2, out message).Should().BeFalse();
        message.Should().Contain("blocking");
    }

    [Test]
    [Description("The changes of the admin clear the cached data")]
    public void Clear_Cache_Test()
    {
        var cache = this.board.Cache;
        var handler = new ClearCacheOnEvents(this.board.Current.ServiceLocator, cache);
        var lazy = string.Format(Constants.Cache.ActiveUserLazyData, this.alice);

        void Clears(string key, Action change)
        {
            cache.Set(key, "x");
            cache.Set("other", "x");
            change();
            cache.Get(key).Should().BeNull(key);
            cache.Get("other").Should().NotBeNull();
        }

        Clears(lazy, () => ((IHandleEvent<UpdateUserEvent>)handler).Handle(new UpdateUserEvent(this.alice)));
        Clears(lazy, () => handler.Handle(new UpdateUserPrivateMessageEvent(this.alice, 1)));
        Clears(lazy, () => handler.Handle(new RepositoryEvent<Group>(RepositoryEventType.Update, 1)));
        Clears(lazy, () => handler.Handle(new RepositoryEvent<Rank>(RepositoryEventType.Update, 1)));
        Clears(Constants.Cache.CustomBBCode, () => handler.Handle(new RepositoryEvent<YAF.Types.Models.BBCode>(RepositoryEventType.Update, 1)));
        Clears(Constants.Cache.BoardModerators, () => handler.Handle(new RepositoryEvent<UserForum>(RepositoryEventType.Update, 1)));
        Clears(Constants.Cache.BoardStats, () => handler.Handle(new RepositoryEvent<Topic>(RepositoryEventType.New, 1)));
        Clears($"{Constants.Cache.ActiveDiscussions}1", () => handler.Handle(new RepositoryEvent<Category>(RepositoryEventType.Update, 1)));
        Clears(string.Format(Constants.Cache.ForumJump, "1"), () => handler.Handle(new RepositoryEvent<Forum>(RepositoryEventType.Update, 1)));
    }

    [Test]
    [Description("The data of a page is loaded for the user, without a forum user the guest is used")]
    public void Load_Page_Test()
    {
        var guest = this.board.Database.AddUser("Guest", u => u.Flags = (int)(UserFlags.Flags.IsGuest | UserFlags.Flags.IsApproved));
        var forum = this.board.Database.AddForum("Forum");
        var topic = this.board.Database.AddTopic(forum, this.bob);
        this.board.GrantAccess(guest, forum);
        this.board.GrantAccess(this.bob, forum);
        this.Repository<User>().UpdateOnly(() => new User { ProviderUserKey = "bob-key", RankID = 1 }, u => u.ID == this.bob);

        this.users.GuestUser(1).Returns(this.Repository<User>().GetById(guest));

        InitPageLoadEvent Load(int topicId)
        {
            var pageLoad = new InitPageLoadEvent();
            pageLoad.UserRequestData.Browser = "Firefox 1";
            pageLoad.UserRequestData.Platform = "Win";
            pageLoad.UserRequestData.UserAgent = new string('a', 500);
            pageLoad.PageQueryData.TopicID = topicId;

            new LoadPageFromDatabase(this.board.Current.ServiceLocator, this.board.Logger, this.board.Cache).Handle(pageLoad);

            return pageLoad;
        }

        // a guest
        var loaded = Load(topic);
        loaded.PageLoadData.Item2.ID.Should().Be(guest);
        loaded.PageQueryData.ForumID.Should().Be(forum, "the forum of the topic");
        loaded.PageLoadData.Item2.DarkMode.Should().BeFalse();

        // a member
        this.users.GetUser().Returns(new AspNetUsers { Id = "bob-key", UserName = "Bob" });
        ResetMember();
        this.board.HttpContext.Request.Cookies.Add(new HttpCookie("YAF-Theme", "dark"));
        loaded = Load(topic);
        loaded.PageLoadData.Item2.ID.Should().Be(this.bob);
        loaded.PageLoadData.Item2.DarkMode.Should().BeTrue();

        // a login without a forum user sees what a guest sees
        this.users.GetUser().Returns(new AspNetUsers { Id = "new-key", UserName = "New" });
        ResetMember();
        Load(topic).PageLoadData.Item2.ID.Should().Be(guest);

        void ResetMember()
        {
            typeof(YAF.Core.Context.BoardContext)
                .GetField("membershipUser", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(this.board.Current, null);
        }
    }

    [Test]
    [Description("The ids of the page come from the address, wrong ones are ignored")]
    public void Load_Query_Test()
    {
        var request = Substitute.For<HttpRequestBase>();
        request.QueryString.Returns(HttpUtility.ParseQueryString("c=1&f=2&t=x&m=4"));
        var locator = Substitute.For<IServiceLocator>();
        locator.Get(typeof(HttpRequestBase)).Returns(request);
        var pageLoad = new InitPageLoadEvent();

        new LoadPageVariablesFromQuery(locator).Handle(pageLoad);

        pageLoad.PageQueryData.CategoryID.Should().Be(1);
        pageLoad.PageQueryData.ForumID.Should().Be(2);
        pageLoad.PageQueryData.TopicID.Should().Be(0);
        pageLoad.PageQueryData.MessageID.Should().Be(4);

        this.board.ControlSettings.CategoryID = 9;
        new LoadPageVariablesFromQuery(locator).Handle(pageLoad);
        pageLoad.PageQueryData.CategoryID.Should().Be(9);
        this.board.ControlSettings.CategoryID = 0;
    }

    [TestCase("Mozilla/5.0 (Windows NT 10.0; Win64; x64) Firefox/140.0", false, "Firefox 140.0")]
    [TestCase("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", true, "Googlebot 2.1")]
    [Description("The browser of the request, search engines are not listed as active users if this is turned off")]
    public void Load_Request_Test(string agent, bool searchEngine, string expectedBrowser)
    {
        var browser = Substitute.For<HttpBrowserCapabilitiesBase>();
        browser.Browser.Returns("Firefox");
        browser.Version.Returns("140.0");
        browser.Platform.Returns("WinNT");
        browser.Crawler.Returns(searchEngine);
        var request = Substitute.For<HttpRequestBase>();
        request.Browser.Returns(browser);
        request.UserAgent.Returns(agent);
        this.board.BoardSettings.ShowCrawlersInActiveList = false;
        var pageLoad = new InitPageLoadEvent();

        new LoadPageRequestInformation(this.board.Current.ServiceLocator, request).Handle(pageLoad);

        pageLoad.UserRequestData.Browser.Should().Be(expectedBrowser);
        pageLoad.UserRequestData.UserAgent.Should().Be(agent);
        pageLoad.UserRequestData.IsSearchEngine.Should().Be(searchEngine);
        pageLoad.UserRequestData.DontTrack.Should().Be(searchEngine);
    }

    [Test]
    [Description("The opened and closed panels are kept in the session and in a cookie")]
    public void Panel_State_Test()
    {
        var panels = new PanelSessionState();
        var cookies = this.board.HttpContext.Request.Cookies;

        panels["a"].Should().Be(CollapsiblePanelState.None);
        panels.TogglePanelState("a", CollapsiblePanelState.Expanded);
        panels["a"].Should().Be(CollapsiblePanelState.Collapsed);
        panels.TogglePanelState("a", CollapsiblePanelState.Expanded);
        panels["a"].Should().Be(CollapsiblePanelState.Expanded);
        this.response.Received(2).SetCookie(Arg.Is<HttpCookie>(c => c.Name == "panelstate_a" && c.HttpOnly));

        cookies.Add(new HttpCookie("panelstate_b", ((int)CollapsiblePanelState.Collapsed).ToString()));
        panels["b"].Should().Be(CollapsiblePanelState.Collapsed);
        cookies.Add(new HttpCookie("panelstate_c", "wrong"));
        panels["c"].Should().Be(CollapsiblePanelState.None);
    }

    [Test]
    [Description("The private messages are sorted by each column")]
    public void Sorted_Messages_Test()
    {
        var messages = this.Repository<PMessage>();
        messages.SendMessage(this.alice, this.bob, "B", "x", 6, null);
        messages.SendMessage(this.alice, this.alice, "A", "x", 6, null);
        messages.UpdateOnly(() => new PMessage { Created = DateTime.UtcNow.AddDays(-1) }, m => m.Subject == "B");

        List<string> Subjects(string field, bool ascending)
        {
            return [.. messages.List(this.alice, PmView.Outbox, field, ascending).Select(m => m.Subject)];
        }

        Subjects("Subject", true).Should().Equal("A", "B");
        Subjects("Subject", false).Should().Equal("B", "A");
        Subjects("Created", true).Should().Equal("B", "A");
        Subjects("Created", false).Should().Equal("A", "B");
        Subjects("ToUser", true).Should().Equal("A", "B");
        Subjects("ToUser", false).Should().Equal("B", "A");
        Subjects("FromUser", true).Should().HaveCount(2);
        Subjects("FromUser", false).Should().HaveCount(2);
        messages.List(9999, true).Should().BeEmpty();
    }

    [Test]
    [Description("The watched topics with the last read dates of the user")]
    public void Watched_Topics_Test()
    {
        var forum = this.board.Database.AddForum("Forum");
        this.board.GrantAccess(this.alice, forum);
        var topic = this.board.Database.AddTopic(forum, this.bob, "Watched");
        var message = this.board.Database.AddMessage(topic, this.bob, "Hello");
        this.board.Database.AddTopic(forum, this.bob, "Other");
        this.Repository<WatchTopic>().Insert(new WatchTopic { UserID = this.alice, TopicID = topic, Created = DateTime.UtcNow });
        this.Repository<TopicReadTracking>().Insert(
            new TopicReadTracking { UserID = this.alice, TopicID = topic, LastAccessDate = new DateTime(2026, 5, 6) }, false);

        var topics = this.Repository<Topic>().ListWatchedPaged(
            this.alice, DateTime.UtcNow.AddYears(-1), DateTime.UtcNow.AddDays(1), 0, 10, true);

        topics.Should().ContainSingle().Which.LastTopicAccess.Should().Be(new DateTime(2026, 5, 6));
        this.Repository<Topic>().GetNameFromMessage(message).Should().Be("Watched");
        this.Repository<Topic>().GetNameFromMessage(9999).Should().BeEmpty();
    }

    [Test]
    [Description("A second prune is not started, a finished one is removed first")]
    public void Prune_Start_Test()
    {
        this.tasks.TryGetTask(Arg.Any<string>(), out Arg.Any<IBackgroundTask>()).Returns(false);
        this.tasks.StartTask(Arg.Any<string>(), Arg.Any<Func<IBackgroundTask>>()).Returns(true, false);

        PruneTopicTask.Start(1, 2, 3, true).Should().BeTrue();
        PruneTopicTask.Start(1, 2, 3, true).Should().BeFalse("a prune is running");

        var finished = Substitute.For<IBackgroundTask>();
        this.tasks.TryGetTask(PruneTopicTask.TaskName, out Arg.Any<IBackgroundTask>()).Returns(c => { c[1] = finished; return true; });
        PruneTopicTask.Start(1, 2, 3, true);
        finished.Received(1).Dispose();
    }

    private static Image CreateImage(Image source, ImageFormat format)
    {
        var stream = new MemoryStream();
        source.Save(stream, format);
        stream.Position = 0;

        return Image.FromStream(stream);
    }

    private IRepository<T> Repository<T>()
        where T : class, IEntity, new()
    {
        return this.board.Current.GetRepository<T>();
    }
}
