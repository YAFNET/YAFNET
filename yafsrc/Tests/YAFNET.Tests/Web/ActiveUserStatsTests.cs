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

namespace YAF.Tests.Web;

using System.IO;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

using Autofac;

using Microsoft.AspNetCore.Html;

using NSubstitute;

using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Web.HtmlHelpers;

/// <summary>
/// The active users of the board footer: the counts with or without the links to the active users, the guests, the
/// hidden users for the admins and no links for the search engines to follow.
/// </summary>
[TestFixture]
public class ActiveUserStatsTests
{
    private TestBoardContext board;

    private IPermissions permissions;

    [SetUp]
    public void SetUp()
    {
        this.permissions = Substitute.For<IPermissions>();
        this.permissions.Check(Arg.Any<YAF.Types.Constants.ViewPermissions>()).Returns(true);

        this.board = new TestBoardContext(b => b.RegisterInstance(this.permissions).As<IPermissions>());

        this.board.Localization
            .Add("DEFAULT", "ACTIVE_USERS_COUNT1", "{0} active user")
            .Add("DEFAULT", "ACTIVE_USERS_COUNT2", "{0} active users")
            .Add("DEFAULT", "ACTIVE_USERS_MEMBERS1", "{0} member")
            .Add("DEFAULT", "ACTIVE_USERS_MEMBERS2", "{0} members")
            .Add("DEFAULT", "ACTIVE_USERS_GUESTS1", "{0} guest")
            .Add("DEFAULT", "ACTIVE_USERS_GUESTS2", "{0} guests")
            .Add("DEFAULT", "ACTIVE_USERS_HIDDEN", "{0} hidden")
            .Add("DEFAULT", "ACTIVE_USERS_TIME", "in the past {0} minutes");

        this.board.BoardSettings.ActiveListTime = 15;
        this.board.BoardSettings.ShowGuestsInDetailedActiveList = false;
        this.board.BoardSettings.ShowCrawlersInActiveList = false;
    }

    [TearDown]
    public void TearDown()
    {
        this.board.Dispose();
    }

    [Test]
    [Description("Only members: the count and the members link to the active users")]
    public void Members_Only_Test()
    {
        var html = Stats(activeUsers: 2, activeMembers: 2);

        html.Should().Contain(">2 active users</a>").And.Contain(">2 members</a>").And.EndWith(" in the past 15 minutes");
        html.Should().NotContain("nofollow");
    }

    [Test]
    [Description("Guests that are not in the detailed list: the count has no link, the guests are text")]
    public void Guests_Not_Listed_Test()
    {
        var html = Stats(activeUsers: 2, activeMembers: 1, activeGuests: 1);

        html.Should().StartWith("2 active users, <a").And.Contain(">1 member</a>, 1 guest in the past");
    }

    [Test]
    [Description("Guests in the detailed list: the count and the guests link to the active users")]
    public void Guests_Listed_Test()
    {
        this.board.BoardSettings.ShowGuestsInDetailedActiveList = true;

        var html = Stats(activeUsers: 3, activeMembers: 1, activeGuests: 2);

        html.Should().Contain(">3 active users</a>").And.Contain(">1 member</a>").And.Contain(">2 guests</a>");
    }

    [Test]
    [Description("A search engine gets the links with nofollow")]
    public void Crawler_Gets_No_Follow_Test()
    {
        this.board.BoardSettings.ShowCrawlersInActiveList = true;
        this.board.PageLoad.IsCrawler = true;

        var html = Stats(activeUsers: 2, activeMembers: 1, activeGuests: 1);

        Regex.Matches(html, "rel=\"nofollow\"").Count.Should().Be(3, "the count, the members and the guests");
    }

    [Test]
    [Description("An admin sees the hidden users in the count and as an own link, the others don't")]
    public void Hidden_Users_For_Admins_Test()
    {
        Stats(activeUsers: 1, activeHidden: 1, activeMembers: 1).Should().Contain(">1 active user</a>").And.NotContain("hidden");

        this.board.PageLoad.IsAdmin = true;

        Stats(activeUsers: 1, activeHidden: 1, activeMembers: 1)
            .Should().Contain(">2 active users</a>").And.Contain(">1 hidden</a>");
    }

    [Test]
    [Description("Without the permission to view the active users there are no links")]
    public void No_Permission_No_Links_Test()
    {
        this.permissions.Check(Arg.Any<YAF.Types.Constants.ViewPermissions>()).Returns(false);
        this.board.BoardSettings.ShowGuestsInDetailedActiveList = true;

        Stats(activeUsers: 3, activeMembers: 2, activeGuests: 1)
            .Should().Be("3 active users, 2 members, 1 guest in the past 15 minutes");
    }

    private static string Stats(int activeUsers, int activeMembers, int activeHidden = 0, int activeGuests = 0)
    {
        IHtmlContent content = ActiveUserStatsHtmlHelper.ActiveUserStats(null, activeUsers, activeHidden, activeMembers, activeGuests);

        using var writer = new StringWriter();

        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }
}
