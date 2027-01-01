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
namespace YAF.Tests.Web;

using System.IO;
using System.Text.Encodings.Web;

using Autofac;

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

using NSubstitute;

using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Web.HtmlHelpers;

/// <summary>
/// The link to the profile of a user: a crawler and a guest are a name without a link, no user (-1) renders
/// nothing, a link that opens in a new window with appended css classes.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UserLinkTests
{
    private TestBoardContext board;

    private readonly IDateTimeService dates = Substitute.For<IDateTimeService>();

    private readonly IHtmlHelper html = Substitute.For<IHtmlHelper>();

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(Substitute.For<IPermissions>()).As<IPermissions>();
                b.RegisterInstance(this.dates).As<IDateTimeService>();
            });

        this.board.BoardSettings.ShowUserOnlineStatus = false;
        this.board.Localization.Add("COMMON", "VIEW_USRPROFILE", "View profile");
        this.board.LinkBuilder.GetUserProfileLink(7, Arg.Any<string>()).Returns("/profile/7");
    }

    [TearDown]
    public void TearDown()
    {
        this.board.Dispose();
    }

    [Test]
    public void A_Crawler_Is_A_Name_Without_A_Link()
    {
        Render(this.html.UserLink(7, "Googlebot")).Should().Be("<span>Googlebot</span>");
    }

    [Test]
    public void A_Guest_Is_A_Name_Without_A_Link_And_No_User_Is_Nothing()
    {
        Render(this.html.UserLink(7, "Visitor <b>", null, string.Empty, isGuest: true))
            .Should().Be("<span>Visitor &lt;b&gt;</span>", "the name a guest entered is encoded");

        Render(this.html.UserLink(-1, "Nobody", null, string.Empty)).Should().BeEmpty();

        Render(this.html.UserLink(this.board.Current.GuestUserID, "Guest", null, string.Empty))
            .Should().Be("<span>Guest</span>", "the profile of the guest account is empty");
    }

    [Test]
    public void A_Link_In_A_New_Window_With_Appended_Css_Classes()
    {
        var link = Render(this.html.UserLink(7, "Alice", null, string.Empty, true, " fw-bold"));

        link.Should().StartWith("<a ").And.EndWith(">Alice</a>");
        link.Should().Contain("href=\"/profile/7\"").And.Contain("target=\"_blank\"");
        link.Should().Contain("class=\"btn btn-sm btn-outline-secondary position-relative fw-bold\"");
        link.Should().Contain("title=\"View profile\"", "without the permission to view profiles there is no hover card")
            .And.NotContain("data-hovercard");
    }

    [Test]
    public void The_End_Of_A_Suspension_Has_The_Date_Format_And_Time_Zone_Of_The_Reader()
    {
        var suspended = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);
        this.board.BoardSettings.ShowUserOnlineStatus = true;
        this.board.Localization.Add("COMMON", "USERSUSPENDED", "Suspended until {0}");
        this.board.Cache.Set(YAF.Types.Constants.Constants.Cache.UsersOnlineStatus, new List<YAF.Types.Objects.Model.ActiveUser>());
        this.dates.FormatDateTime(suspended).Returns("date of the reader");

        Render(this.html.UserLink(7, "Alice", suspended, string.Empty)).Should().Contain("title=\"Suspended until date of the reader\"");
    }

    private static string Render(IHtmlContent content)
    {
        using var writer = new StringWriter();

        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }
}
