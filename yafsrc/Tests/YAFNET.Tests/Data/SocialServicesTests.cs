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

using System.Globalization;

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
using YAF.Types.Objects.Model;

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
                b.RegisterType<Reactions>().As<IReactions>();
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
    [Description("The reactions box groups the reactions with their counts and the encoded names of the users")]
    public void Reactions_Html_Test()
    {
        var service = this.board.Resolve<IReactions>();
        this.board.BoardSettings.ShowThanksDate = false;
        this.board.Localization.Add("BUTTON", "REACTION_LIKE", "Like").Add("BUTTON", "REACTION_LOVE", "Love")
            .Add("BUTTON", "BUTTON_REACT_TT", "Add a reaction");

        service.ReactionsHtml(this.message, false).Should()
            .Be($"<span id=\"dvReactions{this.message}\" class=\"reactions d-inline-flex flex-wrap align-items-center gap-1\"></span>");

        this.Repository<Thanks>().AddMessageThanks(this.bob, this.alice, this.message);
        this.Repository<Thanks>().AddMessageThanks(this.carol, this.alice, this.message, ReactionType.Like);

        var html = service.ReactionsHtml(this.message, false);

        // the tooltip is html, the encoded name is encoded again for the attribute
        html.Should().Contain("data-bs-toggle=\"tooltip\" data-bs-animation=\"false\" data-bs-html=\"true\" title=\"Like&lt;br&gt;Carol\"")
            .And.Contain("title=\"Love&lt;br&gt;Bob &amp;lt;b&amp;gt;\"").And.NotContain("Bob <b>").And.NotContain("Bob &lt;b&gt;");
        html.Should().Contain("&#x1F44D;<span class=\"ms-1\">1</span>").And.NotContain("setReaction").And.NotContain("dropdown");
        html.IndexOf("&#x1F44D;", StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("&#x2764;", StringComparison.Ordinal));

        // the picker and the buttons, the reaction of the current user is highlighted
        this.LoginAs(this.bob);
        html = service.ReactionsHtml(this.message, true);

        html.Should().Contain($"btn-primary\" data-bs-toggle=\"tooltip\" data-bs-animation=\"false\" data-bs-html=\"true\" title=\"Love&lt;br&gt;Bob &amp;lt;b&amp;gt;\" onclick=\"setReaction({this.message}, 2);\"");
        html.Should().Contain($"btn-outline-secondary\" data-bs-toggle=\"tooltip\" data-bs-animation=\"false\" data-bs-html=\"true\" title=\"Like&lt;br&gt;Carol\" onclick=\"setReaction({this.message}, 1);\"");
        html.Should().Contain("class=\"btn btn-link p-0 reaction-picker\" data-bs-toggle=\"dropdown\" aria-expanded=\"false\" aria-label=\"Add a reaction\"><span class=\"d-inline-block px-2 py-1\" data-bs-toggle=\"tooltip\" data-bs-animation=\"false\" data-bs-trigger=\"hover\" title=\"Add a reaction\"><i class=\"far fa-face-smile\"></i></span></button>");
        html.Should().Contain($"data-bs-toggle=\"tooltip\" data-bs-animation=\"false\" title=\"Like\" onclick=\"setReaction({this.message}, 1);\"").And.Contain($"onclick=\"setReaction({this.message}, 5);\"");

        var info = service.GetReactionInfo(this.message);
        info.MessageID.Should().Be(this.message);
        info.UserReaction.Should().Be((int)ReactionType.Love);
        info.ReactionsHtml.Should().Be(html);
    }

    [Test]
    [Description("The reactions of the posts of a page are loaded with one query and give the same box as each post on its own")]
    public void Reactions_Loaded_For_Page_Test()
    {
        this.board.BoardSettings.ShowThanksDate = false;
        this.board.Localization.Add("BUTTON", "REACTION_LIKE", "Like").Add("BUTTON", "REACTION_LOVE", "Love")
            .Add("BUTTON", "BUTTON_REACT_TT", "Add a reaction");

        var second = this.db.AddMessage(this.topic, this.bob);
        var other = this.db.AddMessage(this.topic, this.bob);

        this.Repository<Thanks>().AddMessageThanks(this.bob, this.alice, this.message);
        this.Repository<Thanks>().AddMessageThanks(this.carol, this.alice, this.message, ReactionType.Like);
        this.Repository<Thanks>().AddMessageThanks(this.alice, this.bob, other, ReactionType.Wow);

        var single = this.board.Resolve<IReactions>();
        var expected = new[] { this.message, second, other }.Select(m => single.ReactionsHtml(m, true)).ToList();

        var page = this.board.Resolve<IReactions>();

        CountQueries(
                () => page.LoadReactions(
                    [
                        new PagedMessage { MessageID = this.message, ThanksNumber = 2 },
                        new PagedMessage { MessageID = second, ThanksNumber = 0 }
                    ]))
            .Should().Be(1);

        var queries = CountQueries(
            () =>
            {
                page.ReactionsHtml(this.message, true).Should().Be(expected[0]);
                page.ReactionsHtml(second, true).Should().Be(expected[1]);
            });

        queries.Should().Be(0, "the reactions of the page are loaded");

        CountQueries(() => page.ReactionsHtml(other, true).Should().Be(expected[2]))
            .Should().Be(1, "a post that is not on the page is loaded on its own");

        CountQueries(() => page.LoadReactions([new PagedMessage { MessageID = second, ThanksNumber = 0 }]))
            .Should().Be(0, "no post of the page has reactions");
        CountQueries(() => page.ReactionsHtml(second, true).Should().Be(expected[1])).Should().Be(0);
    }

    [Test]
    [Description("Guests only see the counts of the reactions, not the names")]
    public void Reactions_Guest_Test()
    {
        this.board.Localization.Add("BUTTON", "REACTION_LOVE", "Love");
        this.Repository<Thanks>().AddMessageThanks(this.bob, this.alice, this.message);
        this.board.BoardSettings.ShowThanksDate = false;
        this.board.User.IsGuest = true;

        this.board.Resolve<IReactions>().ReactionsHtml(this.message, false).Should().Contain("title=\"Love\"")
            .And.NotContain("Bob");
    }

    [Test]
    [Description("The date of the reactions is shown in the title when enabled")]
    public void Reactions_Date_Test()
    {
        this.board.BoardSettings.ShowThanksDate = true;
        this.board.Localization.Add("DEFAULT", "ONDATE", "on {0}").Add("DEFAULT", "FORMAT_DATE_SHORT", "yyyy-MM-dd")
            .Add("BUTTON", "REACTION_LOVE", "Love");
        this.Repository<Thanks>().AddMessageThanks(this.bob, this.alice, this.message);

        this.board.Resolve<IReactions>().ReactionsHtml(this.message, false).Should()
            .Contain($"title=\"Love&lt;br&gt;Bob &amp;lt;b&amp;gt; on {DateTime.UtcNow:yyyy-MM-dd}\"");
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
    [Description("Reputation percentage with negative reputation: 0 points are the middle, each side is scaled to its own limit, no jumps")]
    public void Reputation_Percentage_Test()
    {
        var reputation = this.board.Resolve<IReputation>();

        // defaults: -100 .. 500, negative allowed
        reputation.ConvertPointsToPercentage(0).Should().Be(50);
        reputation.ConvertPointsToPercentage(250).Should().Be(75, "half of the highest reputation is half of the positive side");
        reputation.ConvertPointsToPercentage(200).Should().BeLessThan(100, "the bar is only full at the highest reputation");
        reputation.ConvertPointsToPercentage(500).Should().Be(100);
        reputation.ConvertPointsToPercentage(5000).Should().Be(100);
        reputation.ConvertPointsToPercentage(-50).Should().Be(25, "half of the lowest reputation is half of the negative side");
        reputation.ConvertPointsToPercentage(-100).Should().Be(0);
        reputation.ConvertPointsToPercentage(-1000).Should().Be(0);

        var values = Enumerable.Range(-120, 640).Select(reputation.ConvertPointsToPercentage).ToList();
        values.Should().BeInAscendingOrder().And.OnlyContain(v => v >= 0 && v <= 100);
        values.Zip(values.Skip(1), (a, b) => b - a).Should().OnlyContain(step => step <= 0.5f, "one point never jumps");

        // the lowest reputation entered without the minus
        this.board.BoardSettings.ReputationMaxNegative = 100;
        reputation.ConvertPointsToPercentage(-50).Should().Be(25);
    }

    [Test]
    [Description("Reputation percentage without negative reputation: the bar goes from 0 points to the highest reputation")]
    public void Reputation_Percentage_Without_Negative_Test()
    {
        this.board.BoardSettings.ReputationAllowNegative = false;

        var reputation = this.board.Resolve<IReputation>();

        reputation.ConvertPointsToPercentage(0).Should().Be(0);
        reputation.ConvertPointsToPercentage(-5).Should().Be(0);
        reputation.ConvertPointsToPercentage(1).Should().BeApproximately(0.2f, 0.001f, "the first point doesn't jump to the middle");
        reputation.ConvertPointsToPercentage(250).Should().Be(50);
        reputation.ConvertPointsToPercentage(500).Should().Be(100);
        reputation.ConvertPointsToPercentage(5000).Should().Be(100);
    }

    [TestCase(true, 0f, "HATED", " bg-danger")]
    [TestCase(true, 10f, "HATED", " bg-danger")]
    [TestCase(true, 20f, "HOSTILE", " bg-warning")]
    [TestCase(true, 40f, "UNFRIENDLY", " bg-warning")]
    [TestCase(true, 50f, "NEUTRAL", " bg-secondary")]
    [TestCase(true, 60f, "FRIENDLY", " bg-info")]
    [TestCase(true, 75f, "HONORED", " bg-success")]
    [TestCase(true, 100f, "EXALTED", " bg-success")]
    [TestCase(false, 0f, "NEUTRAL", " bg-secondary")]
    [TestCase(false, 10f, "FRIENDLY", " bg-info")]
    [TestCase(false, 50f, "HONORED", " bg-success")]
    [TestCase(false, 90f, "EXALTED", " bg-success")]
    [Description("The reputation bar text and colour: three even steps on each side of neutral, without negative reputation a new member is neutral")]
    public void Reputation_Bar_Test(bool allowNegative, float percentage, string expectedText, string expectedColor)
    {
        this.board.BoardSettings.ReputationAllowNegative = allowNegative;

        var reputation = this.board.Resolve<IReputation>();

        reputation.GetReputationBarText(percentage).Should().Be($"[REPUTATION_VALUES.{expectedText}]");
        // the class is appended to the other classes, it starts with a space
        reputation.GetReputationBarColor(percentage).Should().Be(expectedColor);
    }

    [Test]
    [Description("The reputation bar renders the percentage with a dot as decimal separator, the text below the bar")]
    public void Reputation_Bar_Html_Test()
    {
        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            var html = this.board.Resolve<IReputation>().GenerateReputationBar(1, this.alice);

            html.Should().Contain("style=\"width:50.1%;\"").And.Contain("aria-valuenow=\"50.1\"")
                .And.Contain(">50.1% ([REPUTATION_VALUES.FRIENDLY])</div>");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        // without negative reputation a new member has an empty, neutral bar (not "Hated")
        this.board.BoardSettings.ReputationAllowNegative = false;

        var empty = this.board.Resolve<IReputation>().GenerateReputationBar(0, this.alice);

        empty.Should().Contain("style=\"width:0%;\"").And.Contain("bg-secondary")
            .And.Contain(">0% ([REPUTATION_VALUES.NEUTRAL])</div>").And.NotContain("HATED");
    }

    [Test]
    [Description("A friend request becomes a friendship once approved, in both directions")]
    public void Friends_Request_And_Approve_Test()
    {
        var friends = this.board.Resolve<IFriends>();

        friends.AddRequest(this.bob).Should().BeFalse("the request still has to be approved");
        friends.AddRequest(this.bob).Should().BeFalse("a second request is ignored");

        this.Buddies.GetSendRequests(this.alice).Select(b => b.UserID).Should().Equal(this.bob);
        this.Buddies.GetReceivedRequests(this.bob).Select(b => b.UserID).Should().Equal(this.alice);
        friends.IsBuddy(this.bob).Should().BeTrue("a sent request counts for IsBuddy");

        this.LoginAs(this.bob);
        friends.ApproveRequest(this.Buddies.GetReceivedRequests(this.bob).Single()).Should().BeTrue();

        this.Buddies.GetAllFriends(this.bob).Select(b => b.UserID).Should().Equal(this.alice);
        this.Buddies.GetAllFriends(this.alice).Select(b => b.UserID).Should().Equal(this.bob);
        this.Buddies.GetReceivedRequests(this.bob).Should().BeEmpty();

        var activities = this.Repository<Activity>().Get(a => (a.Flags & 32768) == 32768);
        activities.Select(a => (a.UserID, a.FromUserID)).Should().BeEquivalentTo([(this.bob, (int?)this.alice), (this.alice, (int?)this.bob)]);

        this.board.Events.OfType<UpdateUserEvent>().Should().NotBeEmpty();
    }

    [Test]
    [Description("IsBuddy loads the buddy list of the page user once (a topic page asks for each post), a change loads it again")]
    public void Friends_IsBuddy_Loads_Once_Test()
    {
        var friends = this.board.Resolve<IFriends>();

        CountQueries(
                () =>
                {
                    friends.IsBuddy(this.bob).Should().BeFalse();
                    friends.IsBuddy(this.carol).Should().BeFalse();
                    friends.IsBuddy(this.bob).Should().BeFalse();
                    friends.IsBuddy(this.alice).Should().BeTrue("the page user is its own buddy");
                })
            .Should().Be(1);

        friends.AddRequest(this.bob);

        friends.IsBuddy(this.bob).Should().BeTrue("a sent request counts for IsBuddy");
        friends.IsBuddy(this.carol).Should().BeFalse();

        this.LoginAs(this.bob);
        friends.IsBuddy(this.alice).Should().BeFalse("the list of another page user");

        this.LoginAs(this.alice);
        friends.Remove(this.bob);
        friends.IsBuddy(this.bob).Should().BeFalse("the buddy was removed");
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

        this.Buddies.GetAllFriends(this.alice).Select(b => b.UserID).Should().Equal(this.bob);
        this.Buddies.GetAllFriends(this.bob).Select(b => b.UserID).Should().Equal(this.alice);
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

        this.Buddies.GetReceivedRequests(this.alice).Select(b => b.UserID).Should().Equal(this.carol);

        friends.DenyRequest(this.carol);

        this.Buddies.GetReceivedRequests(this.alice).Should().BeEmpty();
    }

    [Test]
    [Description("A request that was accepted in the meantime can't be taken back or denied, it removed only one side of the friendship")]
    public void Friends_Accepted_Request_Test()
    {
        var friends = this.board.Resolve<IFriends>();

        friends.AddRequest(this.bob);

        this.LoginAs(this.bob);
        friends.AddRequest(this.alice).Should().BeTrue();

        // the pages were opened before
        friends.DenyRequest(this.alice);
        this.LoginAs(this.alice);
        this.Buddies.RemoveRequest(this.alice, this.bob);

        this.Buddies.GetAllFriends(this.alice).Select(b => b.UserID).Should().Equal(this.bob);
        this.Buddies.GetAllFriends(this.bob).Select(b => b.UserID).Should().Equal(this.alice);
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

        this.Buddies.GetAllFriends(this.alice).Select(b => b.UserID).Should().BeEquivalentTo([this.bob, this.carol]);

        // Carol has the activity stream disabled
        this.Repository<Activity>().Count(a => a.UserID == this.carol).Should().Be(0);
    }

    [Test]
    [Description("Removing a friend deletes the friendship from the current user's side")]
    public void Friends_Remove_Test()
    {
        var friends = this.board.Resolve<IFriends>();
        friends.AddRequest(this.bob);
        this.LoginAs(this.bob);
        friends.ApproveRequest(this.Buddies.GetReceivedRequests(this.bob).Single());

        this.LoginAs(this.alice);
        friends.Remove(this.bob).Should().Be($"User {this.bob}");

        this.Buddies.GetAllFriends(this.alice).Should().BeEmpty();
        friends.IsBuddy(this.bob).Should().BeFalse();
        friends.IsBuddy(this.alice).Should().BeTrue("you are always your own buddy");
    }

    [Test]
    [Description("Activity stream entries get the right flags, notification state and events")]
    public void ActivityStream_Test()
    {
        var stream = this.board.Resolve<IActivityStream>();
        var aliceUser = this.Repository<User>().GetById(this.alice);

        this.board.Cache[string.Format(Constants.Cache.ActiveUserLazyData, this.alice)] = "cached";

        stream.AddTopicToStream(aliceUser, this.topic, this.message, "Topic", "text");
        stream.AddReplyToStream(aliceUser, this.topic, this.message, "Topic", "text");
        stream.AddWatchTopicToStream(aliceUser, this.topic, this.message, "Topic", "text", this.bob);
        stream.AddWatchReplyToStream(aliceUser, this.topic, this.message, "Topic", "text", this.bob);
        stream.AddMentionToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddQuotingToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddThanksReceivedToStream(this.alice, this.topic, this.message, this.bob);
        stream.AddThanksGivenToStream(this.bob, this.topic, this.message, this.alice);
        stream.AddBecomeFriendsToStream(this.alice, this.bob);

        var activities = this.Repository<Activity>().GetAll().ToDictionary(a => new ActivityFlags(a.Flags).BitValue);

        activities[new ActivityFlags { CreatedTopic = true }.BitValue].Notification.Should().BeFalse();
        activities[new ActivityFlags { CreatedReply = true }.BitValue].Notification.Should().BeFalse();
        activities[new ActivityFlags { WatchForumReply = true }.BitValue].Notification.Should().BeTrue();
        activities[new ActivityFlags { WatchTopicReply = true }.BitValue].FromUserID.Should().Be(this.bob);
        activities[new ActivityFlags { WasMentioned = true }.BitValue].Notification.Should().BeTrue();
        activities[new ActivityFlags { WasQuoted = true }.BitValue].Notification.Should().BeTrue();
        activities[new ActivityFlags { ReceivedThanks = true }.BitValue].UserID.Should().Be(this.alice);
        activities[new ActivityFlags { GivenThanks = true }.BitValue].UserID.Should().Be(this.bob);
        activities[new ActivityFlags { BecomeFriends = true }.BitValue].MessageID.Should().BeNull();

        this.board.Events.OfType<ActivityNotificationEvent>().Should().HaveCount(7);
        this.board.Cache[string.Format(Constants.Cache.ActiveUserLazyData, this.alice)].Should()
            .BeNull("notifications clear the cached lazy data");
    }

    [Test]
    [Description("A notification of a watched topic or forum clears the cached lazy data (notification count) of the user")]
    public void ActivityStream_Watch_Clears_LazyData_Test()
    {
        var stream = this.board.Resolve<IActivityStream>();
        var aliceUser = this.Repository<User>().GetById(this.alice);
        var key = string.Format(Constants.Cache.ActiveUserLazyData, this.alice);

        this.board.Cache[key] = "cached";
        stream.AddWatchTopicToStream(aliceUser, this.topic, this.message, "Topic", "text", this.bob);
        this.board.Cache[key].Should().BeNull("a new topic in a watched forum is a notification");

        this.board.Cache[key] = "cached";
        stream.AddWatchReplyToStream(aliceUser, this.topic, this.message, "Topic", "text", this.bob);
        this.board.Cache[key].Should().BeNull("a reply in a watched topic is a notification");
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

        var data = await this.Repository<User>().LazyDataAsync(this.alice, TestDatabase.BoardId, false, false, false);

        data.Mention.Should().Be(1);
        data.Quoted.Should().Be(2);
        data.ReceivedThanks.Should().Be(1);
    }

    private IRepository<Buddy> Buddies => this.board.Current.GetRepository<Buddy>();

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
    /// The number of SQL statements the action runs.
    /// </summary>
    private static int CountQueries(Action action)
    {
        var count = 0;
        var previous = DbAccessBase.BeforeExecute;
        DbAccessBase.BeforeExecute = _ => count++;

        try
        {
            action();
        }
        finally
        {
            DbAccessBase.BeforeExecute = previous;
        }

        return count;
    }
}
