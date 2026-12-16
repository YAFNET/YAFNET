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

using System;
using System.Linq;

using Autofac;

using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Models;

/// <summary>
/// The community health (<see cref="CommunityHealth"/>): the answered topics and the time to the first reply of
/// another member, the comparison with the period before, the unanswered topics by age and the lapsing regulars.
/// </summary>
[TestFixture]
[NonParallelizable]
public class CommunityHealthTests
{
    private static readonly DateTime Now = new(2026, 6, 30, 12, 0, 0, DateTimeKind.Utc);

    private TestBoardContext board;

    private TestDatabase db;

    private CommunityHealth health;

    private int alice;

    private int bob;

    private int forum;

    private int otherForum;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(b => b.RegisterType<CommunityHealth>().AsSelf(), useDatabase: true);

        this.db = this.board.Database;
        this.health = this.board.Resolve<CommunityHealth>();

        this.alice = this.db.AddUser("Alice", u => u.Joined = Now.AddDays(-100));
        this.bob = this.db.AddUser("Bob", u => u.Joined = Now.AddDays(-2));

        var category = this.db.AddCategory();

        this.forum = this.db.AddForum("Questions", category);
        this.otherForum = this.db.AddForum("Chat", category);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A topic is answered by the first reply of another member, the median time and the replies within a day are computed per period and forum")]
    public void Answered_And_First_Reply_Test()
    {
        // answered after 2 hours
        this.NewTopic(this.forum, this.alice, Now.AddDays(-5), (this.bob, 2));

        // answered after 30 hours (the own reply of the starter does not count)
        this.NewTopic(this.forum, this.alice, Now.AddDays(-4), (this.alice, 1), (this.bob, 30));

        // without a reply
        this.NewTopic(this.otherForum, this.bob, Now.AddDays(-3));

        // in the period before: answered after 10 hours
        this.NewTopic(this.forum, this.alice, Now.AddDays(-10), (this.bob, 10));

        var report = this.health.GetReport(TestDatabase.BoardId, 7, Now);

        report.Current.Topics.Should().Be(3);
        report.Current.Replies.Should().Be(3);
        report.Current.Answered.Should().Be(2);
        report.Current.AnsweredWithinDay.Should().Be(1);
        report.Current.MedianFirstReply.Should().Be(TimeSpan.FromHours(16));
        report.Current.Posters.Should().Be(2);
        report.Current.NewMembers.Should().Be(1);

        report.Previous.Topics.Should().Be(1);
        report.Previous.Answered.Should().Be(1);
        report.Previous.MedianFirstReply.Should().Be(TimeSpan.FromHours(10));

        report.Forums.Select(f => (f.Forum.Name, f.Topics, f.Answered)).Should()
            .Equal(("Questions", 2, 2), ("Chat", 1, 0));
        report.Forums[0].MedianFirstReply.Should().Be(TimeSpan.FromHours(16));
        report.Forums[1].MedianFirstReply.Should().BeNull();
    }

    [Test]
    [Description("The open topics without a reply are counted by age, locked and deleted topics are not, the waiting list has the oldest topics of the period first")]
    public void Unanswered_By_Age_Test()
    {
        var hours = this.NewTopic(this.forum, this.alice, Now.AddHours(-5));
        var days = this.NewTopic(this.forum, this.alice, Now.AddDays(-2));
        this.NewTopic(this.forum, this.alice, Now.AddDays(-50));
        this.NewTopic(this.forum, this.alice, Now.AddDays(-6), (this.bob, 1));
        this.NewTopic(this.forum, this.alice, Now.AddDays(-1.5), configure: t => t.Flags = new TopicFlags { IsLocked = true }.BitValue);
        this.NewTopic(this.forum, this.alice, Now.AddDays(-1.5), configure: t => t.Flags = new TopicFlags { IsDeleted = true }.BitValue);

        var report = this.health.GetReport(TestDatabase.BoardId, 7, Now);

        report.Unanswered.Should().Equal(1, 1, 0, 0, 1);
        report.Waiting.Select(t => t.ID).Should().Equal(days, hours);
    }

    [Test]
    [Description("A member with at least five posts in the period before and none in the period is a lapsing regular, guests are not")]
    public void Lapsing_Regulars_Test()
    {
        var carol = this.db.AddUser("Carol");
        var guest = this.db.AddUser("Guest", u => u.Flags |= (int)UserFlags.Flags.IsGuest);

        var topic = this.NewTopic(this.forum, this.alice, Now.AddDays(-12));

        Enumerable.Range(1, 6).ToList().ForEach(i => this.db.AddMessage(topic, carol, posted: Now.AddDays(-12).AddHours(i)));
        Enumerable.Range(1, 6).ToList().ForEach(i => this.db.AddMessage(topic, guest, posted: Now.AddDays(-11).AddHours(i)));
        Enumerable.Range(1, 6).ToList().ForEach(i => this.db.AddMessage(topic, this.bob, posted: Now.AddDays(-10).AddHours(i)));

        // Bob still posts
        this.db.AddMessage(topic, this.bob, posted: Now.AddDays(-1));

        var report = this.health.GetReport(TestDatabase.BoardId, 7, Now);

        report.Lapsing.Should().ContainSingle();
        report.Lapsing[0].User.ID.Should().Be(carol);
        report.Lapsing[0].Posts.Should().Be(6);
        report.Lapsing[0].LastPost.Should().Be(Now.AddDays(-12).AddHours(6));
    }

    [Test]
    [Description("The buckets of the ages and the median")]
    public void Bucket_And_Median_Test()
    {
        CommunityHealth.Bucket(0.5).Should().Be(0);
        CommunityHealth.Bucket(1).Should().Be(1);
        CommunityHealth.Bucket(6.9).Should().Be(2);
        CommunityHealth.Bucket(29).Should().Be(3);
        CommunityHealth.Bucket(400).Should().Be(4);

        CommunityHealth.Median([]).Should().BeNull();
        CommunityHealth.Median([TimeSpan.FromHours(3), TimeSpan.FromHours(1), TimeSpan.FromHours(2)]).Should()
            .Be(TimeSpan.FromHours(2));
        CommunityHealth.Median([TimeSpan.FromHours(4), TimeSpan.FromHours(1)]).Should().Be(TimeSpan.FromHours(2.5));
    }

    /// <summary>
    /// Adds a topic with its first post and replies.
    /// </summary>
    private int NewTopic(
        int forumId,
        int userId,
        DateTime posted,
        params (int User, double Hours)[] replies) => this.NewTopic(forumId, userId, posted, null, replies);

    /// <summary>
    /// Adds a topic with its first post and replies.
    /// </summary>
    private int NewTopic(
        int forumId,
        int userId,
        DateTime posted,
        Action<Topic> configure,
        params (int User, double Hours)[] replies)
    {
        var topic = this.db.AddTopic(
            forumId,
            userId,
            configure: t =>
                {
                    t.Posted = posted;
                    configure?.Invoke(t);
                });

        this.db.AddMessage(topic, userId, posted: posted);

        foreach (var reply in replies)
        {
            this.db.AddMessage(topic, reply.User, posted: posted.AddHours(reply.Hours));
        }

        return topic;
    }
}
