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

namespace YAF.Tests.Data;

using Autofac;

using NSubstitute;

using YAF.Orm;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.EventProxies;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// Thanks, reputation, friends and the activity stream.
/// </summary>
[TestFixture]
[NonParallelizable]
public class SocialServicesTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private IAvatars avatars;

    private IUserDisplayName displayName;

    private int alice;

    private int bob;

    private int carol;

    private int topic;

    private int message;

    [SetUp]
    public void SetUp()
    {
        this.avatars = Substitute.For<IAvatars>();
        this.avatars.GetAvatarUrlForUser(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>())
            .Returns(c => $"/avatar/{c.ArgAt<int>(0)}");

        this.displayName = Substitute.For<IUserDisplayName>();
        this.displayName.GetNameById(Arg.Any<int>()).Returns(c => $"User {c.Arg<int>()}");

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterType<ThankYou>().As<IThankYou>();
                b.RegisterType<Reputation>().As<IReputation>();
                b.RegisterType<Friends>().As<IFriends>();
                b.RegisterType<ActivityStream>().As<IActivityStream>();
                b.RegisterType<DateTimeService>().As<IDateTimeService>();
                b.RegisterInstance(this.avatars).As<IAvatars>();
                b.RegisterInstance(this.displayName).As<IUserDisplayName>();
            },
            useDatabase: true);

        this.db = this.board.Database;

        this.alice = this.db.AddUser("Alice", u => u.Activity = true);
        this.bob = this.db.AddUser("Bob <b>", u => u.Activity = true);
        this.carol = this.db.AddUser("Carol", u => u.Activity = false);

        this.topic = this.db.AddTopic(this.db.AddForum(), this.alice);
        this.message = this.db.AddMessage(this.topic, this.alice);

        this.LoginAs(this.alice);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Thanks are added, counted and removed per user and message")]
    public void Thanks_Repository_Test()
    {
        var thanks = this.Repository<Thanks>();

        thanks.AddMessageThanks(this.bob, this.alice, this.message);
        thanks.AddMessageThanks(this.carol, this.alice, this.message);

        thanks.ThankedMessage(this.message, this.bob).Should().BeTrue();
        thanks.ThankedMessage(this.message, this.alice).Should().BeFalse();
        thanks.ThanksFromUser(this.bob).Should().Be(1);
        thanks.ThanksToUser(this.alice).Posts.Should().Be(1);
        thanks.ThanksToUser(this.alice).ThanksReceived.Should().Be("2");
        thanks.MessageGetThanksList(this.message).Select(t => t.Item2.ID).Should().BeEquivalentTo([this.bob, this.carol]);

        thanks.RemoveMessageThanks(this.bob, this.message);

        thanks.ThankedMessage(this.message, this.bob).Should().BeFalse();
        thanks.ThankedMessage(this.message, this.carol).Should().BeTrue();
    }

    [Test]
    [Description("The thank you box lists the thankers with encoded names")]
    public void ThankYou_Info_Test()
    {
        var service = this.board.Resolve<IThankYou>();

        service.ThanksInfo("Alice", this.message, false).Should().Be("&nbsp;");

        this.Repository<Thanks>().AddMessageThanks(this.bob, this.alice, this.message);

        var html = service.ThanksInfo("Alice", this.message, false);

        // the names are still encoded in the content that the popover shows as html
        System.Web.HttpUtility.HtmlDecode(html).Should().Contain("Bob &lt;b&gt;").And.NotContain("Bob <b>");
        html.Should().Contain("+1");

        service.ThanksInfo("Alice", this.message, true).Should().StartWith("<li").And.NotContain("\"");

        this.board.Localization.Add("BUTTON", "BUTTON_THANKS", "Thanks").Add("BUTTON", "BUTTON_THANKS_TT", "Say thanks");

        var info = service.CreateThankYou("Alice", "BUTTON_THANKS", "BUTTON_THANKS_TT", this.message);
        info.MessageID.Should().Be(this.message);
        info.Text.Should().Be("Thanks");
        info.Title.Should().Be("Say thanks");
    }

    [Test]
    [Description("The thanks date is shown when enabled")]
    public void ThankYou_Date_Test()
    {
        this.board.BoardSettings.ShowThanksDate = true;
        this.board.Localization.Add("DEFAULT", "ONDATE", "on {0}").Add("DEFAULT", "FORMAT_DATE_SHORT", "yyyy-MM-dd");
        this.Repository<Thanks>().AddMessageThanks(this.bob, this.alice, this.message);

        this.board.Resolve<IThankYou>().ThanksInfo("Alice", this.message, true).Should()
            .Contain($"on {DateTime.UtcNow:yyyy-MM-dd}");
    }

    [Test]
    [Description("Reputation voting is allowed once every 24 hours")]
    public void Reputation_Voting_Allowed_Test()
    {
        var reputation = this.board.Resolve<IReputation>();

        reputation.CheckIfAllowReputationVoting(null).Should().BeTrue();
        reputation.CheckIfAllowReputationVoting(DBNull.Value).Should().BeTrue();
        reputation.CheckIfAllowReputationVoting(DateTime.UtcNow.AddHours(-25)).Should().BeTrue();
        reputation.CheckIfAllowReputationVoting(DateTime.UtcNow.AddHours(-1)).Should().BeFalse();
    }

    [Test]
    [Description("Reputation percentage: 0 is neutral, the limits are 0% and 100%, more points never mean less")]
    public void Reputation_Percentage_Test()
    {
        var reputation = this.board.Resolve<IReputation>();

        // defaults: -100 .. 500, negative allowed
        reputation.ConvertPointsToPercentage(0).Should().Be(50);
        reputation.ConvertPointsToPercentage(500).Should().Be(100);
        reputation.ConvertPointsToPercentage(5000).Should().Be(100);
        reputation.ConvertPointsToPercentage(-100).Should().Be(0);
        reputation.ConvertPointsToPercentage(-1000).Should().Be(0);

        var values = Enumerable.Range(-120, 640).Select(reputation.ConvertPointsToPercentage).ToList();
        values.Should().BeInAscendingOrder().And.OnlyContain(v => v >= 0 && v <= 100);
    }

    [TestCase(0f, "HATED", " bg-danger")]
    [TestCase(10f, "HOSTILE", " bg-warning")]
    [TestCase(45f, "UNFRIENDLY", " bg-info")]
    [TestCase(55f, "NEUTRAL", " bg-info")]
    [TestCase(70f, "FRIENDLY", " bg-success")]
    [TestCase(85f, "HONORED", " bg-success")]
    [TestCase(100f, "EXALTED", " bg-success")]
    [Description("The reputation bar text and colour follow the percentage")]
    public void Reputation_Bar_Test(float percentage, string expectedText, string expectedColor)
    {
        var reputation = this.board.Resolve<IReputation>();

        reputation.GetReputationBarText(percentage).Should().Be($"[REPUTATION_VALUES.{expectedText}]");
        reputation.GetReputationBarColor(percentage).Trim().Should().Be(expectedColor.Trim());
    }

    [Test]
    [Description("The reputation bar renders the percentage with a dot as decimal separator")]
    public void Reputation_Bar_Html_Test()
    {
        var html = this.board.Resolve<IReputation>().GenerateReputationBar(0, this.alice);

        html.Should().Contain("style=\"width:50%;\"").And.Contain("[REPUTATION_VALUES.NEUTRAL]");
    }

    [Test]
    [Description("A friend request becomes a friendship once approved, in both directions")]
    public void Friends_Request_And_Approve_Test()
    {
        var friends = this.board.Resolve<IFriends>();

        friends.AddRequest(this.bob).Should().BeFalse("the request still has to be approved");
        friends.AddRequest(this.bob).Should().BeFalse("a second request is ignored");

        this.Repository<Buddy>().Count(b => b.FromUserID == this.alice).Should().Be(1);
        this.ReceivedRequests(this.bob).Should().Equal(this.alice);
        friends.IsBuddy(this.bob, false).Should().BeTrue("a sent request counts for IsBuddy");
        friends.IsBuddy(this.bob, true).Should().BeFalse("the request is not approved");

        this.LoginAs(this.bob);
        friends.ApproveRequest(this.alice).Should().BeTrue();

        this.FriendsOf(this.bob).Should().Equal(this.alice);
        this.FriendsOf(this.alice).Should().Equal(this.bob);
        this.ReceivedRequests(this.bob).Should().BeEmpty();

        this.board.Events.OfType<UpdateUserEvent>().Should().NotBeEmpty();
    }

    [Test]
    [Description("No friend request to users who block them, to the guest, to unapproved users, users of other boards or yourself, and not with the friend list turned off")]
    public void Friends_Request_Refused_Test()
    {
        var friends = this.board.Resolve<IFriends>();

        var blocking = this.db.AddUser("Blocking", u => u.BlockFlags = new UserBlockFlags { BlockFriendRequests = true }.BitValue);
        var guest = this.db.AddUser("Guest", u => u.Flags = (int)(UserFlags.Flags.IsApproved | UserFlags.Flags.IsGuest));
        var unapproved = this.db.AddUser("Unapproved", u => u.Flags = 0);
        var otherBoard = this.db.AddUser("Other", u => u.BoardID = TestDatabase.BoardId + 1);

        foreach (var user in new[] { blocking, guest, unapproved, otherBoard, this.alice })
        {
            friends.AddRequest(user).Should().BeFalse();
        }

        this.board.BoardSettings.EnableBuddyList = false;
        friends.AddRequest(this.bob).Should().BeFalse();

        this.Repository<Buddy>().Count(b => b.FromUserID == this.alice).Should().Be(0);
    }

    [Test]
    [Description("A request to someone who already asked you makes you friends immediately")]
    public void Friends_Mutual_Request_Test()
    {
        var friends = this.board.Resolve<IFriends>();

        this.LoginAs(this.bob);
        friends.AddRequest(this.alice);

        this.LoginAs(this.alice);
        friends.AddRequest(this.bob).Should().BeTrue();

        this.FriendsOf(this.alice).Should().Equal(this.bob);
        this.FriendsOf(this.bob).Should().Equal(this.alice);
    }

    [Test]
    [Description("Denying removes the request; deny all only removes requests older than 14 days")]
    public void Friends_Deny_Test()
    {
        var friends = this.board.Resolve<IFriends>();

        using (var connection = this.db.Open())
        {
            connection.Insert(new Buddy { FromUserID = this.bob, ToUserID = this.alice, Requested = DateTime.UtcNow.AddDays(-20) });
            connection.Insert(new Buddy { FromUserID = this.carol, ToUserID = this.alice, Requested = DateTime.UtcNow.AddDays(-1) });
        }

        friends.DenyAllRequests();

        this.ReceivedRequests(this.alice).Should().Equal(this.carol);

        friends.DenyRequest(this.carol);

        this.ReceivedRequests(this.alice).Should().BeEmpty();
    }

    [Test]
    [Description("Approve all approves every received request")]
    public void Friends_Approve_All_Test()
    {
        using (var connection = this.db.Open())
        {
            connection.Insert(new Buddy { FromUserID = this.bob, ToUserID = this.alice, Requested = DateTime.UtcNow });
            connection.Insert(new Buddy { FromUserID = this.carol, ToUserID = this.alice, Requested = DateTime.UtcNow });
        }

        this.board.Resolve<IFriends>().ApproveAllRequests();

        this.FriendsOf(this.alice).Should().BeEquivalentTo([this.bob, this.carol]);
        this.ReceivedRequests(this.alice).Should().BeEmpty();
    }

    [Test]
    [Description("Removing a friend ends the friendship for both members")]
    public void Friends_Remove_Test()
    {
        var friends = this.board.Resolve<IFriends>();
        friends.AddRequest(this.bob);
        this.LoginAs(this.bob);
        friends.ApproveRequest(this.alice);

        this.LoginAs(this.alice);
        friends.Remove(this.bob).Should().Be($"User {this.bob}");

        this.FriendsOf(this.alice).Should().BeEmpty();
        friends.IsBuddy(this.alice, true).Should().BeTrue("you are always your own buddy");

        // the friend lists of the page: bob doesn't list alice anymore either
        this.Repository<Buddy>().ListAll(this.alice).Where(b => b.Approved).Select(b => b.UserID).Should().NotContain(this.bob);
        this.Repository<Buddy>().ListAll(this.bob).Where(b => b.Approved).Select(b => b.UserID).Should().NotContain(this.alice);
        this.FriendsOf(this.bob).Should().BeEmpty();
    }

    [Test]
    [Description("Activity stream entries get the right flags, notification state and events")]
    public void ActivityStream_Test()
    {
        var stream = this.board.Resolve<IActivityStream>();

        this.board.Cache[string.Format(Constants.Cache.ActiveUserLazyData, this.alice)] = "cached";

        stream.AddTopicToStream(this.alice, this.topic, this.message, "Topic", "text");
        stream.AddReplyToStream(this.alice, this.topic, this.message, "Topic", "text");
        stream.AddWatchTopicToStream(this.alice, this.topic, this.message, "Topic", "text", this.bob);
        stream.AddWatchReplyToStream(this.alice, this.topic, this.message, "Topic", "text", this.bob);
        stream.AddMentionToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddQuotingToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddThanksReceivedToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddThanksGivenToStream(this.bob, this.topic, this.message, this.alice);

        var activities = this.Repository<Activity>().GetAll().ToDictionary(a => new ActivityFlags(a.Flags).BitValue);

        activities[new ActivityFlags { CreatedTopic = true }.BitValue].Notification.Should().BeFalse();
        activities[new ActivityFlags { CreatedReply = true }.BitValue].Notification.Should().BeFalse();
        activities[new ActivityFlags { WatchForumReply = true }.BitValue].Notification.Should().BeTrue();
        activities[new ActivityFlags { WatchTopicReply = true }.BitValue].FromUserID.Should().Be(this.bob);
        activities[new ActivityFlags { WasMentioned = true }.BitValue].Notification.Should().BeTrue();
        activities[new ActivityFlags { WasQuoted = true }.BitValue].Notification.Should().BeTrue();
        activities[new ActivityFlags { ReceivedThanks = true }.BitValue].UserID.Should().Be(this.alice);
        activities[new ActivityFlags { GivenThanks = true }.BitValue].UserID.Should().Be(this.bob);

        this.board.Cache[string.Format(Constants.Cache.ActiveUserLazyData, this.alice)].Should()
            .BeNull("notifications clear the cached lazy data");
    }

    [Test]
    [Description("The notification counters see the activity stream entries")]
    public async System.Threading.Tasks.Task ActivityStream_LazyData_Counters_Test()
    {
        var stream = this.board.Resolve<IActivityStream>();

        stream.AddMentionToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddQuotingToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddQuotingToStream(this.alice, this.topic, this.message, this.carol);
        stream.AddThanksReceivedToStream(this.alice, this.topic, this.message, this.bob);

        var data = this.Repository<User>().LazyData(this.alice, TestDatabase.BoardId, false, false, false);

        data.Mention.Should().Be(1);
        data.Quoted.Should().Be(2);
        data.ReceivedThanks.Should().Be(1);
    }


    private IRepository<T> Repository<T>()
        where T : IEntity
    {
        return this.board.Current.GetRepository<T>();
    }

    private void LoginAs(int userId)
    {
        var user = this.Repository<User>().GetById(userId);

        this.board.PageUser.ID = user.ID;
        this.board.PageUser.Name = user.Name;
        this.board.PageUser.DisplayName = user.DisplayName;
        this.board.PageUser.Activity = user.Activity;
    }

    /// <summary>
    /// The approved friends of the user.
    /// </summary>
    private List<int> FriendsOf(int userId)
    {
        return
        [
            .. this.board.Current.GetRepository<Buddy>().ListAll(userId)
                .Where(b => b.Approved && b.FromUserID == userId).Select(b => b.UserID)
        ];
    }

    /// <summary>
    /// The users that sent the user a friend request that is not approved yet.
    /// </summary>
    private List<int> ReceivedRequests(int userId)
    {
        return
        [
            .. this.board.Current.GetRepository<Buddy>().ListAll(userId)
                .Where(b => !b.Approved && b.FromUserID != userId).Select(b => b.FromUserID)
        ];
    }
}