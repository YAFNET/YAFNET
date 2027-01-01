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

using System;
using System.Threading.Tasks;

using YAF.Orm;

using Autofac;

using NSubstitute;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Migrations;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// The scheduled topics (published in the name of their user when their time has come) and the end of the
/// priority of topics.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ScheduledTopicTests
{
    private TestBoardContext board;

    private int moderator;

    private int member;

    private int forum;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b => b.RegisterType<ScheduledTopicPublisher>().As<IScheduledTopicPublisher>(),
            useDatabase: true);

        this.moderator = this.board.Database.AddUser("Moderator", u => u.Activity = false);
        this.member = this.board.Database.AddUser("Member", u => u.Activity = false);
        this.forum = this.board.Database.AddForum();

        this.board.GrantAccess(this.moderator, this.forum, TestDatabase.MemberAccess | AccessFlags.Flags.PriorityAccess);
        this.board.GrantAccess(this.member, this.forum);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    private IRepository<ScheduledTopic> Repository => this.board.Current.GetRepository<ScheduledTopic>();

    private int Schedule(int userId, DateTime publishAt, short priority = 0, DateTime? priorityEnd = null, string subject = "Scheduled")
    {
        return this.Repository.Insert(
            new ScheduledTopic
            {
                UserID = userId,
                ForumID = this.forum,
                Subject = subject,
                Description = "The description",
                MessageText = "The text of the scheduled topic",
                Priority = priority,
                PriorityEnd = priorityEnd,
                Tags = "news,release",
                Watch = true,
                PublishAt = publishAt,
                Created = DateTime.UtcNow
            });
    }

    [Test]
    [Description("Only the topics whose time has come are published, in the name of their user with priority, priority end, tags and watch")]
    public async Task Publish_Due_Topics_Test()
    {
        var end = DateTime.UtcNow.AddDays(7);

        this.Schedule(this.moderator, DateTime.UtcNow.AddMinutes(-1), 2, end, "Due");
        this.Schedule(this.moderator, DateTime.UtcNow.AddHours(1), subject: "Later");

        (await this.board.Resolve<IScheduledTopicPublisher>().PublishDueAsync(DateTime.UtcNow)).Should().Be(1);

        var topic = await this.board.Current.GetRepository<Topic>().GetSingleAsync(t => t.TopicName == "Due");

        topic.Should().NotBeNull();
        topic.UserID.Should().Be(this.moderator);
        topic.Priority.Should().Be(2);
        topic.PriorityEnd.Should().BeCloseTo(end, TimeSpan.FromSeconds(1));
        topic.Description.Should().Be("The description");

        (await this.board.Current.GetRepository<Message>().GetSingleAsync(m => m.TopicID == topic.ID)).MessageText
            .Should().Be("The text of the scheduled topic");
        this.board.Current.GetRepository<TopicTag>().List(topic.ID).Should().HaveCount(2);
        (await this.board.Current.GetRepository<WatchTopic>().ExistsAsync(w => w.TopicID == topic.ID && w.UserID == this.moderator))
            .Should().BeTrue();

        (await this.Repository.CountAsync(s => s.ID > 0)).Should().Be(1, "the later topic is still scheduled");
        (await this.board.Current.GetRepository<Topic>().ExistsAsync(t => t.TopicName == "Later")).Should().BeFalse();
    }

    [Test]
    [Description("A topic is published once: the second call finds the scheduled topic removed")]
    public async Task Publish_Once_Test()
    {
        var id = this.Schedule(this.moderator, DateTime.UtcNow.AddMinutes(-1));
        var scheduled = await this.Repository.GetByIdAsync(id);

        (await this.board.Resolve<IScheduledTopicPublisher>().PublishAsync(scheduled)).Should().NotBeNull();
        (await this.board.Resolve<IScheduledTopicPublisher>().PublishAsync(scheduled)).Should().BeNull();

        (await this.board.Current.GetRepository<Topic>().CountAsync(t => t.TopicName == "Scheduled")).Should().Be(1);
    }

    [Test]
    [Description("In a moderated forum the topic waits for the approval and the moderators are told (they got no email)")]
    public async Task Publish_In_Moderated_Forum_Test()
    {
        this.board.BoardSettings.EmailModeratorsOnModeratedPost = true;
        await this.board.Current.GetRepository<Forum>().UpdateOnlyAsync(
            () => new Forum { Flags = new ForumFlags { IsModerated = true }.BitValue },
            f => f.ID == this.forum);

        this.Schedule(this.member, DateTime.UtcNow.AddMinutes(-1), subject: "Waiting topic");

        (await this.board.Resolve<IScheduledTopicPublisher>().PublishDueAsync(DateTime.UtcNow)).Should().Be(1);

        var topic = await this.board.Current.GetRepository<Topic>().GetSingleAsync(t => t.TopicName == "Waiting topic");
        var message = await this.board.Current.GetRepository<Message>().GetSingleAsync(m => m.TopicID == topic.ID);

        message.MessageFlags.IsApproved.Should().BeFalse();
        await this.board.Notifications.Received(1)
            .ToModeratorsThatMessageNeedsApprovalAsync(this.forum, message.ID, false);
    }

    [Test]
    [Description("Without the priority access the topic is a normal topic, without the post access it is not published (and removed)")]
    public async Task Publish_Checks_The_Access_Test()
    {
        this.Schedule(this.member, DateTime.UtcNow.AddMinutes(-1), 1, subject: "Member topic");

        var stranger = this.board.Database.AddUser("Stranger", u => u.Activity = false);
        this.Schedule(stranger, DateTime.UtcNow.AddMinutes(-1), subject: "Stranger topic");

        (await this.board.Resolve<IScheduledTopicPublisher>().PublishDueAsync(DateTime.UtcNow)).Should().Be(1);

        (await this.board.Current.GetRepository<Topic>().GetSingleAsync(t => t.TopicName == "Member topic")).Priority.Should().Be(0);
        (await this.board.Current.GetRepository<Topic>().ExistsAsync(t => t.TopicName == "Stranger topic")).Should().BeFalse();
        (await this.Repository.CountAsync(s => s.ID > 0)).Should().Be(0);
    }

    [Test]
    [Description("The topic of a suspended user waits until the suspension is over (it was published), a disabled or deleted user publishes nothing")]
    public async Task Publish_Suspended_User_Test()
    {
        var users = this.board.Current.GetRepository<User>();
        var publisher = this.board.Resolve<IScheduledTopicPublisher>();

        this.Schedule(this.member, DateTime.UtcNow.AddMinutes(-1), subject: "Suspended topic");

        await users.SuspendAsync(this.member, DateTime.UtcNow.AddDays(2), "Spam");

        (await publisher.PublishDueAsync(DateTime.UtcNow)).Should().Be(0);
        (await this.Repository.CountAsync(s => s.ID > 0)).Should().Be(1, "the topic is still scheduled");

        // the suspension is over
        (await publisher.PublishDueAsync(DateTime.UtcNow.AddDays(3))).Should().Be(1);
        (await this.board.Current.GetRepository<Topic>().ExistsAsync(t => t.TopicName == "Suspended topic")).Should().BeTrue();

        var deleted = this.board.Database.AddUser(
            "Deleted",
            u => u.Flags = (int)(UserFlags.Flags.IsApproved | UserFlags.Flags.IsDeleted));

        this.board.GrantAccess(deleted, this.forum);
        this.Schedule(deleted, DateTime.UtcNow.AddMinutes(-1), subject: "Deleted topic");

        (await publisher.PublishDueAsync(DateTime.UtcNow)).Should().Be(0);
        (await this.Repository.CountAsync(s => s.ID > 0)).Should().Be(0, "the topic is removed");
    }

    [Test]
    [Description("The version of the software is saved with the topic")]
    public async Task Publish_Version_Test()
    {
        var id = this.Schedule(this.moderator, DateTime.UtcNow.AddMinutes(-1));

        await this.Repository.UpdateOnlyAsync(() => new ScheduledTopic { Version = "4.2" }, s => s.ID == id);

        (await this.board.Resolve<IScheduledTopicPublisher>().PublishDueAsync(DateTime.UtcNow)).Should().Be(1);

        (await this.board.Current.GetRepository<Topic>().GetSingleAsync(t => t.TopicName == "Scheduled")).Version.Should().Be("4.2");
    }

    [Test]
    [Description("The priority of topics whose priority end has passed ends, the other topics keep theirs")]
    public async Task End_Priorities_Test()
    {
        var expired = this.board.Database.AddTopic(this.forum, this.moderator, "Expired", t => { t.Priority = 1; t.PriorityEnd = DateTime.UtcNow.AddMinutes(-1); });
        var running = this.board.Database.AddTopic(this.forum, this.moderator, "Running", t => { t.Priority = 2; t.PriorityEnd = DateTime.UtcNow.AddDays(1); });
        var forever = this.board.Database.AddTopic(this.forum, this.moderator, "Forever", t => t.Priority = 1);

        (await this.board.Current.GetRepository<Topic>().EndPrioritiesAsync(DateTime.UtcNow)).Should().Be(1);

        var topics = this.board.Current.GetRepository<Topic>();

        (await topics.GetByIdAsync(expired)).Priority.Should().Be(0);
        (await topics.GetByIdAsync(expired)).PriorityEnd.Should().BeNull();
        (await topics.GetByIdAsync(running)).Priority.Should().Be(2);
        (await topics.GetByIdAsync(forever)).Priority.Should().Be(1);
    }

    [Test]
    [Description("A time the user entered is converted from the time zone of the user to UTC")]
    public void User_Time_To_Utc_Test()
    {
        var berlin = DateTimeHelper.GetTimeZoneInfo("W. Europe Standard Time");

        DateTimeHelper.UserTimeToUtc(new DateTime(2026, 12, 24, 18, 0, 0, DateTimeKind.Unspecified), berlin)
            .Should().Be(new DateTime(2026, 12, 24, 17, 0, 0, DateTimeKind.Utc));
        DateTimeHelper.UserTimeToUtc(new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Unspecified), berlin)
            .Should().Be(new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc));
        DateTimeHelper.UserTimeToUtc(new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Unspecified), null)
            .Should().Be(new DateTime(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc));
    }

    [Test]
    [Description("Deleting the user or the forum removes the scheduled topics, moving the forum moves them")]
    public async Task Delete_User_And_Forum_Test()
    {
        this.Schedule(this.member, DateTime.UtcNow.AddDays(1));
        this.Schedule(this.moderator, DateTime.UtcNow.AddDays(1));

        this.board.PageLoad.GuestUserID = this.board.Database.AddUser(
            "Guest",
            u => u.Flags = (int)(UserFlags.Flags.IsGuest | UserFlags.Flags.IsApproved));

        var users = this.board.Current.GetRepository<User>();
        await users.DeleteAsync(await users.GetByIdAsync(this.member), this.board.Current.GuestUserID);

        (await this.Repository.CountAsync(s => s.ID > 0)).Should().Be(1);

        var other = this.board.Database.AddForum();
        await this.board.Current.GetRepository<Forum>().MoveAsync(this.forum, other);

        (await this.Repository.GetAllAsync()).Single().ForumID.Should().Be(other);

        await this.board.Current.GetRepository<Forum>().DeleteAsync(other);

        (await this.Repository.CountAsync(s => s.ID > 0)).Should().Be(0);
    }

    [Test]
    [Description("The upgrade (migration 1008) adds the scheduled topic table and the priority end of the topics")]
    public void Migration_Test()
    {
        using var db = this.board.Database.Open();

        db.DropTable<ScheduledTopic>();
        db.DropColumn<Topic>(x => x.PriorityEnd);

        this.board.Database.RunMigration<Migration1008>();

        db.TableExists<ScheduledTopic>().Should().BeTrue();
        db.ColumnExists<Topic>(x => x.PriorityEnd).Should().BeTrue();
    }
}
