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

namespace YAF.Tests.Controls;

using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

using Autofac;

using NSubstitute;

using YAF.Core.BasePages;
using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Orm;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;
using YAF.Web.BBCodes;
using YAF.Web.Controls;
using YAF.Web.Editors;
using YAF.Web.Extensions;

using ListItem = System.Web.UI.WebControls.ListItem;
using Pager = YAF.Web.Controls.Pager;

/// <summary>
/// Renders the controls of YAF.Web without a hosted application
/// </summary>
[TestFixture]
[NonParallelizable]
public class WebControlTests
{
    private readonly IPermissions permissions = Substitute.For<IPermissions>();

    private readonly IReadTrackCurrentUser readTrack = Substitute.For<IReadTrackCurrentUser>();

    private readonly IAspNetUsersHelper users = Substitute.For<IAspNetUsersHelper>();

    private DateTime lastRead;

    private TestBoardContext board;

    private int userId;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(this.permissions).As<IPermissions>();
                b.RegisterInstance(this.readTrack).As<IReadTrackCurrentUser>();
                b.RegisterInstance(this.users).As<IAspNetUsersHelper>();
                b.RegisterType<DateTimeService>().As<IDateTimeService>();
                b.RegisterType<StyleTransform>().As<IStyleTransform>();
                b.RegisterType<BadWordReplace>().As<IBadWordReplace>();
                b.RegisterType<FormatMessage>().As<IFormatMessage>();
                b.RegisterInstance(Substitute.For<ITheme>()).As<ITheme>();
                b.RegisterType<StopWatch>().As<IStopWatch>();
                b.RegisterInstance(Substitute.For<ILoggerProvider>()).As<ILoggerProvider>();
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(
                    _ => _ => new YAF.Core.BBCode.ProcessReplaceRules());
                b.RegisterType<YAF.Core.BBCode.BBCode>().As<IBBCode>();
                b.RegisterInstance<IList<Assembly>>([typeof(WebControlTests).Assembly])
                    .Named<IList<Assembly>>("ExtensionAssemblies");
            },
            useDatabase: true);

        this.lastRead = DateTime.UtcNow.AddDays(-1);
        this.readTrack.GetForumTopicRead(0, 0, null, null).ReturnsForAnyArgs(_ => this.lastRead);
        this.permissions.Check(ViewPermissions.Everyone).ReturnsForAnyArgs(true);

        this.board.Localization.Add("DEFAULT", "FORMAT_DATE_TIME", "yyyy-MM-dd HH:mm")
            .Add("DEFAULT", "FORMAT_DATE_TIME_TOPIC", "yyyy-MM-dd HH:mm")
            .Add("DEFAULT", "FORMAT_DATE_TIME_LONG", "yyyy-MM-dd HH:mm")
            .Add("DEFAULT", "FORMAT_DATE_TIME_SHORT", "yyyy-MM-dd HH:mm")
            .Add("DEFAULT", "FORMAT_DATE_SHORT", "yyyy-MM-dd")
            .Add("DEFAULT", "FORMAT_TIME", "HH:mm")
            .Add("DEFAULT", "USERSUSPENDED", "suspended until {0}")
            .Add("DEFAULT", "GOTO_POST_PAGER", "page {0}");

        this.userId = this.board.Database.AddUser("Bob");
        this.board.LoginAs(this.userId);

        this.SetPage(ForumPages.Board);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A button without a text has no closing tag of a text it did not open")]
    public void ThemeButton_With_Icon_Only_Test()
    {
        var html = Render(new ThemeButton { Icon = "edit", NavigateUrl = "a?b=1&c=2", Size = ButtonSize.Large });

        html.Should().Contain("href=\"a?b=1&amp;c=2\"").And.Contain("btn btn-primary btn-lg")
            .And.Contain("aria-label=\"edit\"").And.NotContain("span");
    }

    [Test]
    [Description("All parts of a button")]
    public void ThemeButton_Test()
    {
        this.board.Localization.Add("BUTTON", "TIP", "Tip {0}").Add("DEFAULT", "SURE", "Sure?");

        var button = new ThemeButton
        {
            Text = "Go",
            Icon = "edit",
            IconColor = "text-info",
            IconMobileOnly = true,
            CssClass = "extra",
            Enabled = false,
            TitleLocalizedTag = "TIP",
            ParamTitle0 = "\"x\"",
            ReturnConfirmTag = "SURE",
            DataTarget = "dialog",
            DataDismiss = "modal",
            NavigateUrl = "a"
        };

        button.Attributes.Add("onclick", "run()");
        button.Attributes.Add("data-x", "1");
        button.Attributes.Add("other", "2");

        var html = Render(button);

        html.Should().Contain("extra").And.Contain("disabled").And.Contain("title=\"Tip &quot;x&quot;\"")
            .And.Contain("onclick=\"run();\"").And.Contain("data-x=\"1\"").And.NotContain("other=")
            .And.Contain("data-title=\"Sure?\"").And.Contain("data-bs-toggle=\"confirm\"")
            .And.Contain("data-bs-target=\"#dialog\"").And.Contain("data-bs-dismiss=\"modal\"")
            .And.Contain("d-none d-lg-inline-block").And.Contain("fa-edit text-info").And.Contain("Go</span></a>");
    }

    [Test]
    [Description("Each style has its css class, an unknown one is an error")]
    public void ThemeButton_Styles_Test()
    {
        foreach (ButtonStyle style in Enum.GetValues(typeof(ButtonStyle)))
        {
            Render(new ThemeButton { Type = style, Text = "a", NavigateUrl = "b", TitleNonLocalized = "tip" }).Should()
                .Contain("title=\"tip\"").And.ContainEquivalentOf(style == ButtonStyle.None ? "class=\"\"" : "class=\"btn btn-");
        }

        FluentActions.Invoking(() => Render(new ThemeButton { Type = (ButtonStyle)99 })).Should()
            .Throw<InvalidOperationException>();
        FluentActions.Invoking(() => Render(new ThemeButton { Size = (ButtonSize)99 })).Should()
            .Throw<InvalidOperationException>();
    }

    [Test]
    [Description("The content of a popover is html, an encoded name must stay encoded for the script that shows it")]
    public void ThemeButton_Popover_Content_Is_Encoded_Test()
    {
        const string Content = "<b class=\"x\">&lt;img src=x&gt;</b>";

        var html = Render(new ThemeButton { Text = "a", DataToggle = "popover", DataContent = Content });

        HttpUtility.HtmlDecode(Regex.Match(html, "data-bs-content=\"([^\"]*)\"").Groups[1].Value).Should().Be(Content);
        html.Should().NotContain("href=");
    }

    [Test]
    [Description("The click of a button raises the command and the click event")]
    public void ThemeButton_Click_Test()
    {
        var button = new ThemeButton { ID = "b", CommandName = "save", CommandArgument = "5" };
        var raised = new List<string>();

        button.Click += (_, _) => raised.Add("click");
        button.Command += (_, e) => raised.Add($"{e.CommandName} {e.CommandArgument}");

        AddToPage(button);

        ((IPostBackEventHandler)button).RaisePostBackEvent(string.Empty);

        raised.Should().Equal("save 5", "click");
    }

    [TestCase(0, 1, "1|2|3|>|>>")]
    [TestCase(5, 1, "<<|<|4|5|6|7|8|>|>>")]
    [TestCase(9, 1, "<<|<|8|9|10")]
    [Description("The pager shows the pages around the current one")]
    public void Pager_Test(int index, int unused, string expected)
    {
        var pager = new Pager { Count = 200, PageSize = 20, CurrentPageIndex = index };

        var html = Render(pager);

        var links = Regex.Matches(html, @"fa-angle-(double-)?(left|right)|ms-1"">(\d+)<").Cast<Match>().Select(
            m => m.Groups[3].Success
                ? m.Groups[3].Value
                : string.Concat(Enumerable.Repeat(m.Groups[2].Value == "left" ? "<" : ">", m.Groups[1].Success ? 2 : 1)));

        string.Join("|", links).Should().Be(expected);
        html.Should().Contain("__doPostBack");
    }

    [Test]
    [Description("One page has no pager, a linked pager shows the pages of the other one and raises its event")]
    public void Pager_Linked_Test()
    {
        var pager = new Pager { ID = "first", Count = 50, PageSize = 20 };
        var linked = new Pager { ID = "second", LinkedPager = "first" };
        var page = AddToPage(pager);
        page.Controls.Add(linked);

        var changed = 0;
        pager.PageChange += (_, _) => changed++;

        linked.RaisePostBackEvent("3");

        changed.Should().Be(1);
        pager.CurrentPageIndex.Should().Be(2);
        Html(linked).Should().Contain("active").And.Contain(">3<");

        Render(new Pager { Count = 20, PageSize = 20 }).Should().BeEmpty();

        var wrong = new Pager { ID = "third", LinkedPager = "nothing" };
        page.Controls.Add(wrong);
        FluentActions.Invoking(() => Html(wrong)).Should().Throw<InvalidOperationException>();
    }

    [TestCase("3", 2)]
    [TestCase("1", 0)]
    [TestCase("0", 0)]
    [TestCase("-5", 0)]
    [TestCase("-2147483648", 0)]
    [Description("The page of the address, a page below the first one is the first page")]
    public void Pager_Page_Of_The_Address_Test(string value, int expected)
    {
        this.SetQuery($"p={value}");

        var pager = new Pager { Count = 200 };

        ((IRaiseControlLifeCycles)pager).RaiseInit();

        pager.CurrentPageIndex.Should().Be(expected);
    }

    [TestCase(ForumPages.Topics, "g=Topics&f=")]
    [TestCase(ForumPages.Posts, "g=Posts&t=")]
    [Description("The pager of the topics and posts has links")]
    public void Pager_Links_Test(ForumPages page, string expected)
    {
        this.SetPage(page);
        this.SetForumAndTopic("Forum", "Topic");

        HttpUtility.HtmlDecode(Render(new Pager { Count = 60, PageSize = 20, UsePostBack = false })).Should()
            .Contain(expected);
    }

    [Test]
    [Description("The name of a user is a link to the profile, encoded")]
    public void UserLink_Test()
    {
        this.board.BoardSettings.UseNoFollowLinks = true;

        var html = Render(
            new UserLink { UserID = 5, ReplaceName = "<b>Bob", BlankTarget = true, PostfixText = " (2)", Style = "color:red" });

        html.Should().Contain("<a href=\"g=UserProfile&u=5").And.Contain("&lt;b&gt;Bob (2)</a>")
            .And.Contain("rel=\"nofollow\"").And.Contain("target=\"_blank\"").And.Contain("hc-user")
            .And.Contain("user-offline");

        Render(new UserLink { ReplaceName = "Bob" }).Should().BeEmpty();
    }

    [Test]
    [Description("Guests and crawlers have no link")]
    public void UserLink_Without_Profile_Test()
    {
        Render(new UserLink { UserID = 5, ReplaceName = "Guest", IsGuest = true }).Should().Contain("Guest")
            .And.NotContain("href");
        Render(new UserLink { UserID = 5, CrawlerName = "Bing" }).Should().Contain("fa-robot").And.Contain("Bing")
            .And.NotContain("href");

        this.permissions.Check(ViewPermissions.Everyone).ReturnsForAnyArgs(false);

        Render(new UserLink { UserID = 5, ReplaceName = "Bob" }).Should().NotContain("hc-user");
    }

    [Test]
    [Description("The label of a user has no link")]
    public void UserLabel_Test()
    {
        this.board.BoardSettings.UseStyledNicks = true;

        Render(new UserLabel { UserID = 5, ReplaceName = "Bob", PostfixText = "!", CssClass = "x", Style = "color:red" })
            .Should().Contain("Bob</span>!").And.ContainEquivalentOf("class=\"x\"").And.ContainEquivalentOf("style=");
        Render(new UserLabel { UserID = 5, ReplaceName = "Bob", CrawlerName = "Bing" }).Should().Contain("Bing")
            .And.NotContain("Bob");
        Render(new UserLabel()).Should().BeEmpty();
    }

    [Test]
    [Description("The end of a suspension is shown in the time zone of the reader")]
    public void OnlineStatusIcon_Suspended_Test()
    {
        this.board.User.TimeZoneUser = "W. Europe Standard Time";

        Render(new OnlineStatusIcon { UserId = 5, Suspended = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc) })
            .Should().Contain("user-suspended").And.Contain("suspended until 2026-01-15 13:00");
    }

    [TestCase(true, "user-online")]
    [TestCase(false, "user-offline")]
    [Description("An active user is online, but not if the user is hidden")]
    public void OnlineStatusIcon_Test(bool visible, string expected)
    {
        this.board.Cache.Set(
            Constants.Cache.UsersOnlineStatus,
            new List<ActiveUser> { new() { UserID = 5, IsActiveExcluded = !visible } });

        Render(new OnlineStatusIcon { UserId = 5 }).Should().Contain(expected);
    }

    [Test]
    [Description("Icons: normal, stack and badge")]
    public void Icon_Test()
    {
        Render(new Icon { IconName = "a", IconSize = "fa-lg", IconType = "t" }).ToLower().Should()
            .Contain("fas fa-a fa-fw t me-1 fa-lg");
        Render(new Icon { IconName = "a", IconStackName = "b" }).ToLower().Should().Contain("fa-stack fa-2x")
            .And.Contain("fa fa-b fa-stack-1x");
        Render(new Icon { IconName = "a", IconNameBadge = "c" }).ToLower().Should().Contain("fa fa-c fa-badge");
        Html(new Icon { IconName = "a", Visible = false }).Should().BeEmpty();
        Render(new IconHeader { IconName = "a", IconStyle = "far" }).Should().Contain("far fa-a").And.Contain("[BOARD.TITLE]");
        Regex.Matches(Render(new IconLegend()), "fa-stack-2x").Count.Should().Be(7);
    }

    [Test]
    [Description("The topic of a list with all its parts")]
    public void TopicContainer_Test()
    {
        this.board.BoardSettings.ShowDeletedMessages = true;
        this.board.BoardSettings.PostsPerPage = 10;
        this.board.BoardSettings.UseStyledTopicTitles = true;

        var topic = CreateTopic();
        topic.Description = "<i>About</i>";
        topic.Replies = 95;
        topic.NumPostsDeleted = 5;
        topic.Styles = "color:red";
        topic.Priority = 1;

        var html = Render(new TopicContainer { Item = topic });

        html.Should().Contain("[DEFAULT.NEW_POSTS]").And.Contain("[BOARD.STICKY]").And.Contain(">About<")
            .And.Contain("&lt;b&gt;Subject").And.Contain("[DEFAULT.LASTPOST]").And.Contain("100")
            .And.Contain("title=\"page 11\"").And.Contain("title=\"page 9\"").And.NotContain("title=\"page 8\"")
            .And.Contain("title=\"page 1\"");
        AssertTags(html);
    }

    [Test]
    [Description("The name of the last user in the popover is encoded")]
    public void TopicContainer_Popover_Test()
    {
        var topic = CreateTopic();
        topic.LastUserName = topic.LastUserDisplayName = "<img src=x>";

        var html = Render(new TopicContainer { Item = topic });

        foreach (Match match in Regex.Matches(html, "data-bs-content=\"([^\"]*)\""))
        {
            HttpUtility.HtmlDecode(match.Groups[1].Value).Should().NotContain("<img");
        }
    }

    [TestCase(1, false, false, "fire", "text-success")]
    [TestCase(1, true, false, "lock", "text-success")]
    [TestCase(0, false, false, "comment", "text-success")]
    [TestCase(0, false, true, "comment", "text-secondary")]
    [TestCase(0, true, true, "lock", "text-secondary")]
    [TestCase(1, false, true, "fire", "text-secondary")]
    [Description("The icon of a topic: new, popular, locked")]
    public void TopicContainer_Icon_Test(int popular, bool locked, bool read, string icon, string color)
    {
        this.board.BoardSettings.PopularTopicReplys = 10;
        this.lastRead = read ? DateTime.UtcNow.AddDays(1) : DateTime.UtcNow.AddDays(-1);

        var topic = CreateTopic();
        topic.Replies = popular * 20;
        topic.TopicFlags = new TopicFlags { IsLocked = locked }.BitValue;

        var html = Render(new TopicContainer { Item = topic });

        html.Should().Contain($"fa fa-{icon} fa-stack-1x fa-inverse").And.Contain($"fa-stack-2x {color}");
    }

    [Test]
    [Description("The label of a moved topic, a poll and an announcement")]
    public void TopicContainer_Label_Test()
    {
        var moved = CreateTopic();
        moved.TopicMovedID = 3;
        var poll = CreateTopic();
        poll.PollID = 1;
        var announcement = CreateTopic();
        announcement.Priority = 2;
        announcement.LastMessageID = null;

        Render(new TopicContainer { Item = moved }).Should().Contain("[BOARD.MOVED]").And.Contain("fa-arrows-alt fa-stack-1x");
        Render(new TopicContainer { Item = poll }).Should().Contain("[BOARD.POLL]");
        Render(new TopicContainer { Item = announcement }).Should().Contain("[BOARD.ANNOUNCEMENT]")
            .And.NotContain("[DEFAULT.LASTPOST]");
        Html(new TopicContainer { Item = poll, Visible = false }).Should().BeEmpty();
    }

    [Test]
    [Description("The active users: hidden users only for admins, a crawler once, guests not at all")]
    public void ActiveUsers_Test()
    {
        List<ActiveUser> users =
        [
            new() { UserID = 10, UserName = "Alice", UserDisplayName = "Alice", UserCount = 2 },
            new() { UserID = 11, UserName = "Hidden", UserDisplayName = "Hidden", IsActiveExcluded = true },
            new() { UserID = 1, UserName = "Guest", UserDisplayName = "Guest", Flags = new ActiveFlags { IsGuest = true }.BitValue },
            new() { UserID = 1, Browser = "Bing", Flags = new ActiveFlags { IsCrawler = true }.BitValue },
            new() { UserID = 1, Browser = "Bing", Flags = new ActiveFlags { IsCrawler = true }.BitValue }
        ];

        var html = Render(new ActiveUsers { ActiveUsersList = users });

        html.Should().Contain("Alice (2)").And.NotContain("Hidden").And.NotContain("Guest");
        Regex.Matches(html, "Bing").Count.Should().Be(1);
        AssertTags(html);

        this.board.PageUser.UserFlags = new UserFlags(this.board.PageUser.Flags) { IsHostAdmin = true };

        Render(new ActiveUsers { ActiveUsersList = users }).Should().Contain("Hidden").And.Contain("fa-user-secret")
            .And.Contain("Guest");
        Render(new ActiveUsers()).Should().Contain("<ul").And.NotContain("<li");
    }

    [TestCase(true)]
    [TestCase(false)]
    [Description("The users that read the forum or the topic")]
    public void ForumUsers_Test(bool inTopic)
    {
        this.SetForumAndTopic("Forum", "Topic");
        this.board.Query.TopicID = inTopic ? this.board.Query.TopicID : 0;
        this.board.BoardSettings.ShowBrowsingUsers = true;

        Render(new ForumUsers()).Should().Contain(inTopic ? "[DEFAULT.TOPICBROWSERS]" : "[DEFAULT.FORUMUSERS]");

        this.board.BoardSettings.ShowBrowsingUsers = false;

        Render(new ForumUsers()).Should().BeEmpty();
    }

    [TestCase("letter=B", "B")]
    [TestCase("letter=_", "#")]
    [TestCase("letter=long", null)]
    [TestCase("", null)]
    [Description("The letters of the member list")]
    public void AlphaSort_Test(string query, string active)
    {
        this.board.Localization.Add("LANGUAGE", "CHARSET", "#AB/C").Add("DEFAULT", "ALPHABET_FILTER_BY", "by {0}");
        this.SetQuery(query);

        var html = Render(new AlphaSort());

        Regex.Matches(html, "<a ").Count.Should().Be(4);
        html.Should().Contain("letter=_");
        Regex.Match(html, @"active""[^>]*>(.)<").Groups[1].Value.Should().Be(active ?? string.Empty);
    }

    [Test]
    [Description("The collapse button toggles the panel and the control next to it")]
    public void CollapseButton_Test()
    {
        this.board.BoardSettings.DefaultCollapsiblePanelState = CollapsiblePanelState.Expanded;

        var button = new TestCollapseButton { PanelID = "panel", AttachedControlID = "content", DefaultState = CollapsiblePanelState.None };
        var content = new PlaceHolder { ID = "content" };
        AddToPage(button).Controls.Add(content);

        button.PreRenderNow();
        button.Text.Should().Contain("chevron-up");
        content.Visible.Should().BeTrue();

        button.ClickNow();
        button.PanelState.Should().Be(CollapsiblePanelState.Collapsed);
        content.Visible.Should().BeFalse();

        button.PreRenderNow();
        button.Text.Should().Contain("chevron-down");
    }

    [Test]
    [Description("The label of a setting with its help text")]
    public void HelpLabel_Test()
    {
        this.board.Localization.Add("P", "NAME", "Name {0}:").Add("P", "NAME_HELP", "The \"name\"");

        var html = Render(
            new HelpLabel { LocalizedPage = "P", LocalizedTag = "NAME", Param0 = "x", Suffix = "?", AssociatedControlID = "box" });

        html.Should().Contain("Name x?").And.ContainEquivalentOf("for=\"box\"")
            .And.ContainEquivalentOf("title=\"The &quot;name&quot;\"");
        AssertTags(html);
    }

    [Test]
    [Description("Small controls: labels, alerts, menus, empty states")]
    public void Small_Controls_Test()
    {
        this.board.Localization.Add("P", "T", "Text {0}");

        Render(new LocalizedLabel { LocalizedPage = "P", LocalizedTag = "T", Param0 = "1" }).Should().Be("Text 1");

        var empty = Render(
            new EmptyState { Icon = "folder", HeaderTextPage = "P", HeaderTextTag = "H", MessageTextPage = "P", MessageTextTag = "M" });
        empty.Should().Contain("fa-folder").And.Contain("[P.H]").And.Contain("[P.M]");
        AssertTags(empty);

        var alert = new Alert { Type = MessageTypes.warning, Dismissing = true, CssClass = "x" };
        alert.Controls.Add(new Literal { Text = "careful" });
        var alertHtml = Render(alert);
        alertHtml.Should().Contain("alert-warning alert-dismissible fade show x").And.Contain("careful").And.Contain("btn-close");
        AssertTags(alertHtml);

        Html(new Alert { Visible = false }).Should().BeEmpty();
        Html(new EmptyState { Visible = false }).Should().BeEmpty();

        AssertTags(Render(new NotifyPopMenu()));

        // its last div is closed by the editor
        AssertTags($"{Render(new AlbumListPopMenu())}</div>");
    }

    [Test]
    [Description("The date with a tooltip")]
    public void DisplayDateTime_Test()
    {
        this.board.BoardSettings.ShowRelativeTime = false;

        Render(new DisplayDateTime { DateTime = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc), Format = DateTimeFormat.BothTopic })
            .Should().Contain("2026-01-15 12:00</abbr>");
        Render(new DisplayDateTime()).Should().BeEmpty();
    }

    [TestCase(ForumPages.Board, "feed=")]
    [TestCase(ForumPages.Topics, "&f=")]
    [TestCase(ForumPages.Posts, "&t=")]
    [Description("The feed of the current page")]
    public void RssFeedLink_Test(ForumPages page, string expected)
    {
        this.SetPage(page);
        this.SetForumAndTopic("Forum", "Topic");
        this.board.BoardSettings.ShowAtomLink = true;

        HttpUtility.HtmlDecode(Render(new RssFeedLink())).Should().Contain(expected);

        this.board.BoardSettings.ShowAtomLink = false;

        Render(new RssFeedLink()).Should().BeEmpty();
    }

    [Test]
    [Description("The menu of the profile pages, the current page is active")]
    public void ProfileMenu_Test()
    {
        this.SetPage(ForumPages.Profile_EditSignature);
        this.board.BoardSettings.AllowSignatures = true;
        this.board.BoardSettings.EnableAlbum = true;
        this.board.BoardSettings.EnableBuddyList = true;
        this.board.BoardSettings.AvatarUpload = true;
        this.board.User.UserHasBuddies = true;
        this.board.PageLoad.UploadAccess = true;

        using (var db = this.board.Database.Open())
        {
            db.Insert(new Attachment { UserID = this.userId, FileName = "a.png", Bytes = 1 });
        }

        var html = Render(new ProfileMenu());

        foreach (var page in new[]
                 {
                     ForumPages.MyAccount, ForumPages.UserProfile, ForumPages.Profile_EditProfile,
                     ForumPages.Profile_Attachments, ForumPages.Friends, ForumPages.Albums, ForumPages.Profile_EditAvatar,
                     ForumPages.Profile_DeleteAccount, ForumPages.Profile_ChangePassword
                 })
        {
            html.Should().Contain($"\"g={page}");
        }

        Regex.Matches(html, @" active"" href=""g=Profile_EditSignature""").Count.Should().Be(2);
        AssertTags(html);
    }

    [TestCase("", false)]
    [TestCase("faq=registration", false)]
    [TestCase("faq=registration", true)]
    [Description("The menu of the help pages, without the registration if it is disabled")]
    public void HelpMenu_Test(string query, bool disableRegistrations)
    {
        this.board.BoardSettings.DisableRegistrations = disableRegistrations;
        this.SetQuery(query);

        var folder = this.board.MapPath($"{YAF.Configuration.BoardInfo.ForumServerFileRoot}Resources");
        Directory.CreateDirectory(folder);
        File.WriteAllText(
            Path.Combine(folder, "HelpMenuList.xml"),
            "<ArrayOfHelpNavigation><HelpNavigation><HelpCategory>GENERAL</HelpCategory><HelpPages>" +
            "<HelpNavigationPage><HelpPage>FORUMS</HelpPage></HelpNavigationPage>" +
            "<HelpNavigationPage><HelpPage>REGISTRATION</HelpPage></HelpNavigationPage>" +
            "</HelpPages></HelpNavigation></ArrayOfHelpNavigation>");

        var html = Render(new HelpMenu());

        html.Should().Contain("faq=forums").And.Contain("[HELP_INDEX.FORUMSTITLE]");
        html.Contains("faq=registration").Should().Be(!disableRegistrations);
        html.Contains(" fw-bold\">[HELP_INDEX.REGISTRATIONTITLE]").Should().Be(query.Length > 0 && !disableRegistrations);
    }

    [Test]
    [Description("The menu of a button")]
    public void PopMenu_Test()
    {
        var menu = new PopMenu();
        var button = new ThemeButton { ID = "b" };
        string clicked = null;

        menu.Attach(button);
        menu.AddPostBackItem("one", "One");
        menu.AddClientScriptItem("Two", "go('{postbackcode}')", "fa fa-x");
        menu.ItemClick += (_, e) => clicked = e.Item;
        menu.RaisePostBackEvent("one");

        clicked.Should().Be("one");
        Render(menu).Should().Contain("One</a>").And.Contain("Two</a>").And.Contain("fa fa-x").And.NotContain("{postbackcode}");

        string album = null;
        var albums = new AlbumListPopMenu();
        albums.ItemClick += (_, e) => album = e.Item;
        albums.RaisePostBackEvent("7");
        album.Should().Be("7");
    }

    [Test]
    [Description("The items of an image list have the image and the encoded name")]
    public void ImageListBox_Test()
    {
        var images = new ImageListBox { PlaceHolder = "pick", AllowClear = true };
        images.Items.Add(new ListItem("none", string.Empty));
        images.Items.Add(new ListItem("<b>", "a.PNG"));
        var countries = new CountryImageListBox();
        countries.Items.Add(new ListItem("Germany", "DE"));

        var html = HttpUtility.HtmlDecode(Render(images));
        html.Should().Contain("placeholder=\"pick\"").And.Contain("a.png").And.NotContain("\"<b>");
        HttpUtility.HtmlDecode(Render(countries)).Should().Contain("fi-de");
    }

    [Test]
    [Description("The forums of a list, the categories are the groups")]
    public void Forum_List_Items_Test()
    {
        var list = new DropDownList();

        list.AddForumAndCategoryIcons(
            [
                new ForumSorted { Icon = "folder", Category = "C" },
                new ForumSorted { Icon = "comments", Category = "C", Forum = "A &amp; B", ForumID = 5, ForumLink = "link" }
            ],
            "Select");

        list.Items.Count.Should().Be(2);
        list.Items[1].Text.Should().Be("A & B");
        list.Items[1].Attributes["data-custom-properties"].Should().Contain("\"url\": \"link\"").And.Contain("A \\u0026amp; B");
    }

    [Test]
    [Description("The post, its signature, the reason of the change and the link to the answer")]
    public void MessagePostData_Test()
    {
        this.SetForumAndTopic("Forum", "Topic");
        this.board.BoardSettings.AllowSignatures = true;

        var message = this.CreateMessage("[b]Hello[/b]");
        message.Signature = "my [i]signature[/i]";
        message.AnswerMessageId = 77;

        var html = Render(new MessagePostData { CurrentMessage = message });
        html.Should().Contain("<strong>Hello</strong>").And.Contain("card-message-signature").And.Contain("signature")
            .And.Contain("[DEFAULT.GO_TO_ANSWER]").And.Contain("m=77").And.Contain("selectionQuoteable");
        AssertTags(html);

        message.Edited = message.Posted.AddDays(1);
        message.EditReason = "typo";
        var edited = Render(new MessagePostData { CurrentMessage = message, ShowEditMessage = true, ShowSignature = false });
        edited.Should().Contain("typo").And.Contain("[POSTS.EDITED_BY_USER]").And.Contain("g=MessageHistory")
            .And.Contain("[DEFAULT.GO_TO_ANSWER]").And.NotContain("card-message-signature");
        AssertTags(edited);

        this.board.BoardSettings.MaxPostSize = 5;
        MessagePostData.TruncateMessage("0123456789").Length.Should().BeLessThan(10);
    }

    [TestCase(true, "spam", "[POSTS.MESSAGEDELETED_MOD]", "spam")]
    [TestCase(false, null, "[POSTS.MESSAGEDELETED_USER]", "[DEFAULT.EDIT_REASON_NA]")]
    [Description("A deleted post shows who deleted it and why, not the text")]
    public void MessagePostData_Deleted_Test(bool moderator, string reason, string expected, string expectedReason)
    {
        var message = this.CreateMessage("secret");
        message.Flags = new MessageFlags { IsDeleted = true }.BitValue;
        message.IsModeratorChanged = moderator;
        message.DeleteReason = reason;

        Render(new MessagePostData { CurrentMessage = message }).Should().Contain(expected).And.Contain(expectedReason)
            .And.NotContain("secret");
    }

    [Test]
    [Description("The preview of a post")]
    public void MessagePost_Test()
    {
        Render(new MessagePost { Message = "[b]a word[/b]", MessageID = 5, MessageFlags = new MessageFlags { IsBBCode = true }, HighlightWords = ["word"] })
            .Should().Contain("id=\"5\"").And.Contain("<mark>word</mark>");
        Render(new MessagePost { Message = "raw", MessageFlags = new MessageFlags { NotFormatted = true } }).Should().Contain("raw");
        Render(new MessagePost { Message = "raw", MessageFlags = new MessageFlags { IsDeleted = true } }).Should()
            .Contain("MESSAGEDELETED_USER").And.NotContain("raw");
        Render(new MessagePostData { DataRow = null }).Should().NotBeEmpty();
    }

    [Test]
    [Description("The preview of a signature")]
    public void SignaturePreview_Test()
    {
        Render(new SignaturePreview { Signature = "<b>x</b> [b]y[/b]", DisplayUserID = this.userId }).Should()
            .Contain("<strong>y</strong>").And.NotContain("<b>");
        Render(new SignaturePreview { Signature = "x" }).Should().BeEmpty();
        Render(new MessageSignature { Signature = "x" }).Should().NotContain("x</div>");
        Render(new MessageSignature()).Should().BeEmpty();
    }

    [TestCase(true)]
    [TestCase(false)]
    [Description("The reports of a post, also if the user who resolved an older report was deleted")]
    public void BaseReportedPosts_Test(bool resolverExists)
    {
        var db = this.board.Database;
        var message = db.AddMessage(db.AddTopic(db.AddForum(), this.userId), this.userId);
        var reporter = db.AddUser("Reporter");

        using (var connection = db.Open())
        {
            connection.Insert(
                new MessageReportedAudit
                {
                    MessageID = message, UserID = reporter, Reported = DateTime.UtcNow, ReportedNumber = 2, ReportText = "bad <b>"
                });
        }

        this.board.Localization.Add("DEFAULT", "REPORTED_TIMES", "{0} times");

        var html = Render(
            new BaseReportedPosts
            {
                MessageID = message,
                ResolvedBy = resolverExists ? this.userId : 9999,
                ResolvedDate = new DateTime(2026, 1, 15).ToString(CultureInfo.CurrentCulture)
            });

        html.Should().Contain("Reporter").And.Contain("2 times").And.Contain("bad").And.NotContain("<b>");
        html.Contains("Bob").Should().Be(resolverExists);
        AssertTags(html);

        Render(new BaseReportedPosts { MessageID = 9999 }).Should().BeEmpty();
    }

    [TestCase(null, null, false)]
    [TestCase("PortalSettings", "DotNetNuke.Settings", true)]
    [TestCase("SiteSettings", "mojoPortal.Settings", true)]
    [Description("The footer has the name of the portal the forum runs in")]
    public void Footer_Test(string key, string value, bool portal)
    {
        if (key != null)
        {
            this.board.HttpContext.Items[key] = value;
        }

        this.board.BoardSettings.ShowPageGenerationTime = true;
        this.board.BoardSettings.ShowYAFVersion = true;

        var html = Render(new Footer());

        html.Should().Contain("YetAnotherForum.NET");
        html.Contains("[COMMON.PRIVACY_POLICY]").Should().Be(!portal);
        html.Contains("Under DNN").Should().Be(key == "PortalSettings");
        html.Contains("Under MojoPortal").Should().Be(key == "SiteSettings");

        this.board.BoardSettings.HideCopyright = true;

        Render(new Footer()).Should().NotContain("[COMMON.POWERED_BY]");
        Render(new Footer { SimpleRender = true }).Should().BeEmpty();
    }

    [TestCase(ForumPages.Posts, false, "Topic - Page 3")]
    [TestCase(ForumPages.Topics, false, "Forum - Page 3")]
    [TestCase(ForumPages.Members, false, "Here")]
    [TestCase(ForumPages.Admin_Admin, true, "Here")]
    [TestCase(ForumPages.Board, false, null)]
    [Description("The title of a page")]
    public void GeneratePageTitle_Test(ForumPages type, bool admin, string expected)
    {
        this.board.BoardSettings.Name = "Board";
        this.board.BoardSettings.TitleTemplate = "{title} | {boardName}";
        this.board.BoardSettings.PagingTitleTemplate = " - {paging}";
        this.board.Localization.Add("COMMON", "PAGE", "Page");
        this.SetForumAndTopic("Forum", "Topic");

        var page = this.SetPage(type, admin);
        page.Controls.Add(new Pager { ID = "Pager", CurrentPageIndex = 2 });
        this.board.Current.PageLinks = [new PageLink { Title = "Link", URL = "a" }, new PageLink { Title = "Here" }];

        page.GeneratePageTitle().Should().Be(expected is null ? "Board" : $"{expected} | Board");
    }

    [Test]
    [Description("The links of the navigation")]
    public void PageLinks_Extensions_Test()
    {
        this.board.BoardSettings.Name = "Board";
        this.SetForumAndTopic("Child", "Topic");
        var parent = this.board.Database.AddForum("Parent");
        this.board.PageForum.ParentID = parent;

        var links = new List<PageLink>().AddRoot().AddAdminIndex().AddCategory(new Category { ID = 1, Name = "Cat" })
            .AddForum(this.board.PageForum).AddTopic(this.board.PageTopic).AddUser(5, "Bob").AddLink(null);

        links.Select(l => l.Title).Should().Equal(
            "Board", "[ADMIN_ADMIN.ADMINISTRATION]", "Cat", "Parent", "Child", "Topic", "Bob", string.Empty);

        new List<PageLink>().AddForum(this.board.PageForum, true)[1].URL.Should().BeEmpty();
    }

    [TestCase(typeof(BBCodeEditor))]
    [TestCase(typeof(BBCodeEditorBasic))]
    [TestCase(typeof(SCEditor))]
    [TestCase(typeof(TextEditor))]
    [Description("The editors, with the custom BB codes in the toolbar")]
    public void Editors_Test(Type type)
    {
        this.board.BoardSettings.EnableAlbum = true;
        this.board.User.NumAlbums = 1;
        this.board.PageLoad.UploadAccess = true;

        this.AddBBCode("Tool", true, "Tool description", null);
        this.AddBBCode("Menu", false, "Menu description", "run()");
        this.AddBBCode("Attach", false, "Attach description", null);

        var editor = (TextEditor)Activator.CreateInstance(type);
        editor.MaxCharacters = 50;
        editor.UserCanUpload = true;
        AddToPage(editor);
        ((IRaiseControlLifeCycles)editor).RaiseInit();
        editor.Text = "<b>text";

        var html = Html(editor);

        editor.Text.Should().Be("<b>text");
        editor.Description.Should().NotBeEmpty();
        editor.ModuleId.Should().NotBeEmpty();
        editor.UsesBBCode.Should().Be(type != typeof(TextEditor));
        html.Should().Contain("&lt;b&gt;text</textarea>").And.ContainEquivalentOf("maxlength=\"50\"");
        AssertTags(html);

        if (type != typeof(BBCodeEditor))
        {
            return;
        }

        html.Should().Contain("title=\"Tool description\">").And.Contain("setStyle('Tool','')").And.Contain("Menu description</a>")
            .And.Contain("onclick=\"run()\"").And.Contain("#UploadDialog").And.Contain("albums-toggle")
            .And.NotContain("Attach description");
    }

    [TestCase(typeof(Attach), true)]
    [TestCase(typeof(Attach), false)]
    [TestCase(typeof(AlbumImage), true)]
    [TestCase(typeof(AlbumImage), false)]
    [Description("An image in the preview of a signature, which belongs to no post")]
    public void Image_Without_Message_Test(Type type, bool resize)
    {
        this.board.BoardSettings.EnableAlbum = true;
        this.board.BoardSettings.EnableImageAttachmentResize = resize;
        this.board.BoardSettings.PictureAttachmentDisplayTreshold = 1000;
        this.board.PageLoad.DownloadAccess = true;

        long id;

        using (var db = this.board.Database.Open())
        {
            id = type == typeof(Attach)
                     ? db.Insert(new Attachment { UserID = this.userId, FileName = "a.png", Bytes = 1 }, true)
                     : db.Insert(
                         new UserAlbumImage { AlbumID = this.AddAlbum(), FileName = "a.png", Uploaded = DateTime.UtcNow },
                         true);
        }

        this.RenderCode(type, id.ToString()).Should().Contain("<img src=").And.Contain($"={id}");
    }

    [TestCase(typeof(HideReplyModule), true, false)]
    [TestCase(typeof(HideReplyThanksModule), true, true)]
    [TestCase(typeof(HideBBCodeModule), false, true)]
    [Description("Hidden text is shown to the author, the admins and the users who replied or said thanks, not to guests")]
    public void Hide_Codes_Test(Type type, bool afterReply, bool afterThanks)
    {
        var db = this.board.Database;
        var author = db.AddUser("Author");
        var forum = db.AddForum();
        var topic = db.AddTopic(forum, author);
        var message = db.AddMessage(topic, author);
        this.board.SetPage(forum, topic);

        this.RenderCode(type, "secret", message, author).Should().NotContain("secret").And.Contain("alert");
        this.RenderCode(type, string.Empty, message, author).Should().BeEmpty();
        this.RenderCode(type, "secret", message, this.userId).Should().Be("secret", "it is the own post");

        this.board.User.IsGuest = true;
        this.RenderCode(type, "secret", message, author).Should().NotContain("secret");
        this.board.User.IsGuest = false;

        this.board.Current.GetRepository<Thanks>().AddMessageThanks(this.userId, author, message);
        this.RenderCode(type, "secret", message, author).Contains("secret").Should().Be(afterThanks);

        db.AddMessage(topic, this.userId);
        this.RenderCode(type, "secret", message, author).Contains("secret").Should().Be(afterReply || afterThanks);
    }

    [TestCase(true, "<a href=")]
    [TestCase(false, "[DEFAULT.ATTACH_NO]")]
    [Description("A file is a link, but only if the user can download it; files of other users are not shown")]
    public void Attach_File_Test(bool access, string expected)
    {
        this.board.PageLoad.DownloadAccess = access;

        long id;

        using (var db = this.board.Database.Open())
        {
            id = db.Insert(new Attachment { UserID = this.userId, FileName = "<b>.zip", Bytes = 2000 }, true);
        }

        this.RenderCode(typeof(Attach), id.ToString()).Should().Contain(expected).And.Contain("&lt;b&gt;.zip");
        this.RenderCode(typeof(Attach), id.ToString(), null, 9999).Should().BeEmpty();
    }

    [TestCase("Bob", "text-bg-primary")]
    [TestCase("@Alice", "text-bg-secondary")]
    [TestCase("Nobody", null)]
    [Description("The own name has another color than the names of the others")]
    public void UserLink_Code_Test(string name, string expected)
    {
        this.board.Database.AddUser("Alice", u => u.ProviderUserKey = "alice");

        this.users.GetUserByName(Arg.Any<string>()).Returns(
            c =>
            {
                var userName = c.Arg<string>();
                var user = this.board.Current.GetRepository<User>().GetSingle(u => u.Name == userName);

                return user is null ? null : new YAF.Types.Models.Identity.AspNetUsers { Id = user.ProviderUserKey };
            });

        var html = this.RenderCode(typeof(UserLinkBBCodeModule), name);

        html.Should().Contain(name.TrimStart('@'));

        if (expected is null)
        {
            html.Should().NotContain("badge");
        }
        else
        {
            html.Should().Contain(expected);
        }
    }

    private string RenderCode(Type type, string inner, int? messageId = null, int? displayUserId = null)
    {
        var code = (YAF.Core.BBCode.BBCodeControl)Activator.CreateInstance(type);
        code.Parameters = new Dictionary<string, string> { ["inner"] = inner };

        code.MessageID = messageId;
        code.DisplayUserID = displayUserId;

        return Render(code);
    }

    private int AddAlbum()
    {
        using var db = this.board.Database.Open();

        return (int)db.Insert(new UserAlbum { UserID = this.userId, Title = "Album", Updated = DateTime.UtcNow }, true);
    }

    private void AddBBCode(string name, bool toolbar, string description, string script)
    {
        using var db = this.board.Database.Open();

        db.Insert(
            new YAF.Types.Models.BBCode
            {
                BoardID = TestDatabase.BoardId,
                Name = name,
                Description = description,
                OnClickJS = script,
                UseToolbar = toolbar,
                SearchRegex = "x",
                ExecOrder = 1
            });
    }

    /// <summary>
    /// Every tag is closed, and no tag is closed that is not open
    /// </summary>
    internal static void AssertTags(string html)
    {
        string[] noEnd = ["br", "hr", "img", "input"];
        var open = new Stack<string>();

        foreach (Match match in Regex.Matches(html, @"<(/?)([a-z][a-z0-9]*)(?:[^>""']|""[^""]*""|'[^']*')*?(/?)>", RegexOptions.IgnoreCase))
        {
            var tag = match.Groups[2].Value.ToLowerInvariant();

            if (noEnd.Contains(tag) || match.Groups[3].Length > 0)
            {
                continue;
            }

            if (match.Groups[1].Length == 0)
            {
                open.Push(tag);
                continue;
            }

            open.Should().NotBeEmpty($"</{tag}> has no start in {html}");
            open.Pop().Should().Be(tag, $"the tags are nested in {html}");
        }

        open.Should().BeEmpty($"all tags are closed in {html}");
    }

    internal static string Render(Control control)
    {
        AddToPage(control);

        return Html(control);
    }

    private static string Html(Control control)
    {
        return control.RenderToString();
    }

    private static Page AddToPage(Control control)
    {
        var page = new RenderPage { EnableEventValidation = false };
        page.Controls.Add(control);

        return page;
    }

    private static PagedTopic CreateTopic()
    {
        return new PagedTopic
        {
            TopicID = 5,
            LinkTopicID = 5,
            ForumID = 1,
            Subject = "<b>Subject",
            UserID = 3,
            Starter = "Starter",
            StarterDisplay = "Starter",
            Posted = DateTime.UtcNow.AddDays(-2),
            LastPosted = DateTime.UtcNow,
            LastMessageID = 9,
            LastUserID = 4,
            LastUserName = "Last",
            LastUserDisplayName = "Last"
        };
    }

    private Message CreateMessage(string text)
    {
        return new Message
        {
            ID = 5,
            UserID = this.userId,
            MessageText = text,
            Posted = DateTime.UtcNow.AddDays(-2),
            Flags = new MessageFlags { IsBBCode = true, IsHtml = false }.BitValue
        };
    }

    private void SetForumAndTopic(string forumName, string topicName)
    {
        var forum = this.board.Database.AddForum(forumName);
        this.board.SetPage(forum, this.board.Database.AddTopic(forum, this.userId, topicName));
    }

    private TestPage SetPage(ForumPages type, bool admin = false)
    {
        var page = new TestPage(type, admin);
        var host = AddToPage(page);
        host.Items[typeof(ScriptManager)] = new ScriptManager();

        // the header of the page, where the css files are added
        typeof(Page).GetField("_header", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(host, new System.Web.UI.HtmlControls.HtmlHead());

        return page;
    }

    private void SetQuery(string query)
    {
        // the query string of the request is parsed by its constructor only
        typeof(HttpRequest).GetField("_queryString", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(this.board.HttpContext.Request, HttpUtility.ParseQueryString(query));
    }

    /// <summary>
    /// A page that renders list controls without a form
    /// </summary>
    private sealed class RenderPage : Page
    {
        public override void VerifyRenderingInServerForm(Control control)
        {
            // no form is needed
        }
    }

    private sealed class TestCollapseButton : CollapseButton
    {
        public void PreRenderNow()
        {
            this.OnPreRender(EventArgs.Empty);
        }

        public void ClickNow()
        {
            this.OnClick(EventArgs.Empty);
        }
    }

    internal sealed class TestPage : ForumPage
    {
        public TestPage(ForumPages type, bool admin)
            : base(type.ToString(), type)
        {
            this.IsAdminPage = admin;
        }
    }
}
