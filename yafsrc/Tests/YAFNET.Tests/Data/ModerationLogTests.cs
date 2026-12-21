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

namespace YAF.Tests.Data;

using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// The moderation log and the appeals (<see cref="ModerationLog"/>): what is logged, who sees an entry, who can
/// appeal and decide, and what an accepted appeal undoes.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ModerationLogTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private IModerationLog log;

    private int moderator;

    private int otherModerator;

    private int member;

    private int reader;

    private int forum;

    private int otherForum;

    private int topic;

    private int message;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
                {
                    b.RegisterType<ModerationLog>().As<IModerationLog>();
                    b.RegisterType<ActivityStream>().As<IActivityStream>();
                },
            useDatabase: true);

        this.db = this.board.Database;
        this.log = this.board.Resolve<IModerationLog>();

        this.moderator = this.db.AddUser("Moderator");
        this.otherModerator = this.db.AddUser("OtherModerator");
        this.member = this.db.AddUser("Member");
        this.reader = this.db.AddUser("Reader");

        var category = this.db.AddCategory();

        this.forum = this.db.AddForum("Forum", category);
        this.otherForum = this.db.AddForum("Other", category);

        this.topic = this.db.AddTopic(this.forum, this.member, "The topic");
        this.db.AddMessage(this.topic, this.member);
        this.message = this.db.AddMessage(this.topic, this.member, "A reply");

        const AccessFlags.Flags Moderate = TestDatabase.MemberAccess | AccessFlags.Flags.ModeratorAccess;

        this.board.GrantAccess(this.moderator, this.forum, Moderate);
        this.board.GrantAccess(this.otherModerator, this.forum, Moderate);
        this.board.GrantAccess(this.member, this.forum);
        this.board.GrantAccess(this.reader, this.forum);

        this.board.LoginAs(this.moderator);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("An action on the post of another member is logged with the topic and the member gets a notification, an action on the own post is no moderation")]
    public async Task AddAsync_Logs_And_Notifies_Test()
    {
        var entry = await this.log.AddAsync(ModerationActionType.DeletePost, this.member, this.Topic(), this.message, "  Spam  ");

        entry.Should().NotBeNull();
        entry.ModeratorID.Should().Be(this.moderator);
        entry.ForumID.Should().Be(this.forum);
        entry.Subject.Should().Be("The topic");
        entry.Reason.Should().Be("Spam");
        entry.AppealStatus.Should().Be((int)AppealStatus.None);

        var activity = await this.board.Current.GetRepository<Activity>().GetSingleAsync(a => a.UserID == this.member);

        activity.ModerationActionID.Should().Be(entry.ID);
        activity.ActivityFlags.ModerationAction.Should().BeTrue();
        activity.Notification.Should().BeTrue();

        (await this.log.AddAsync(ModerationActionType.DeletePost, this.moderator, this.Topic(), this.message)).Should()
            .BeNull("a moderator who deletes the own post does not moderate");

        (await this.board.Current.GetRepository<ModerationAction>().CountAsync(a => a.BoardID == TestDatabase.BoardId)).Should().Be(1);

        // a long reason is cut to its column, an empty one is null
        var longReason = await this.log.AddAsync(ModerationActionType.LockTopic, this.member, this.Topic(), reason: new string('x', 300));

        longReason.Reason.Should().HaveLength(255);
        (await this.log.AddAsync(ModerationActionType.UnlockTopic, this.member, this.Topic(), reason: " ")).Reason.Should().BeNull();
    }

    [Test]
    [Description("Only the member can appeal, once, against an appealable action within the days of the board setting")]
    public async Task Appeal_Rules_Test()
    {
        var entry = await this.log.AddAsync(ModerationActionType.DeletePost, this.member, this.Topic(), this.message);
        var restore = await this.log.AddAsync(ModerationActionType.RestorePost, this.member, this.Topic(), this.message);

        this.log.CanAppeal(entry, this.reader).Should().BeFalse("only the member");
        this.log.CanAppeal(restore, this.member).Should().BeFalse("a restored post is no decision against the member");
        this.log.CanAppeal(entry, this.member).Should().BeTrue();

        (await this.log.AppealAsync(entry, this.member, "  ")).Should().BeFalse("an appeal needs a text");
        (await this.log.AppealAsync(entry, this.reader, "Not mine")).Should().BeFalse();
        (await this.log.AppealAsync(entry, this.member, "It was no spam")).Should().BeTrue();

        var saved = this.Reload(entry);

        saved.AppealStatus.Should().Be((int)AppealStatus.Open);
        saved.AppealText.Should().Be("It was no spam");
        saved.Appealed.Should().NotBeNull();

        this.log.CanAppeal(saved, this.member).Should().BeFalse("only once");
        (await this.log.AppealAsync(saved, this.member, "Again")).Should().BeFalse();

        // the days of the appeal
        var old = await this.log.AddAsync(ModerationActionType.LockTopic, this.member, this.Topic());

        old.Created = DateTime.UtcNow.AddDays(-15);
        this.log.CanAppeal(old, this.member).Should().BeFalse("14 days by default");

        this.board.BoardSettings.AppealDays = 0;
        this.log.CanAppeal(await this.log.AddAsync(ModerationActionType.LockTopic, this.member, this.Topic()), this.member)
            .Should().BeFalse("no appeals");
    }

    [Test]
    [Description("Another moderator of the forum decides an appeal, not the moderator who made the decision or the member; a suspension only an administrator")]
    public async Task CanDecide_Test()
    {
        var entry = await this.Appealed(ModerationActionType.DeletePost, this.message);

        (await this.log.CanDecideAsync(entry, this.moderator, false)).Should().BeFalse("the own decision");
        (await this.log.CanDecideAsync(entry, this.otherModerator, false)).Should().BeTrue();
        (await this.log.CanDecideAsync(entry, this.reader, false)).Should().BeFalse("no moderator of the forum");
        (await this.log.CanDecideAsync(entry, this.moderator, true)).Should().BeTrue("an administrator");
        (await this.log.CanDecideAsync(entry, this.member, true)).Should().BeFalse("not the own appeal");

        // a moderator of another forum
        var elsewhere = this.db.AddUser("Elsewhere");

        this.board.GrantAccess(elsewhere, this.otherForum, TestDatabase.MemberAccess | AccessFlags.Flags.ModeratorAccess);

        (await this.log.CanDecideAsync(entry, elsewhere, false)).Should().BeFalse();

        var suspension = await this.log.AddAsync(ModerationActionType.Suspend, this.member, details: "2030-01-01T00:00:00Z");

        await this.log.AppealAsync(suspension, this.member, "Too long");
        suspension = this.Reload(suspension);

        (await this.log.CanDecideAsync(suspension, this.otherModerator, false)).Should().BeFalse("only administrators");
        (await this.log.CanDecideAsync(suspension, this.otherModerator, true)).Should().BeTrue();

        // not an appeal that is not open
        var notAppealed = await this.log.AddAsync(ModerationActionType.LockTopic, this.member, this.Topic());

        (await this.log.CanDecideAsync(notAppealed, this.otherModerator, true)).Should().BeFalse();
    }

    [Test]
    [Description("An accepted appeal restores the post, unlocks the topic, removes the warning and ends the suspension, the member gets a notification; a decided appeal is not decided again")]
    public async Task Decide_Accept_Undoes_Test()
    {
        // the deleted post
        this.db.Open().UpdateOnly(
            () => new Message { Flags = new MessageFlags { IsApproved = true, IsBBCode = true, IsDeleted = true }.BitValue },
            m => m.ID == this.message);

        var deleted = await this.Appealed(ModerationActionType.DeletePost, this.message);

        (await this.log.DecideAsync(deleted, this.otherModerator, true, "Sorry")).Should().BeTrue();

        (await this.board.Current.GetRepository<Message>().GetByIdAsync(this.message)).MessageFlags.IsDeleted.Should().BeFalse();

        var decided = this.Reload(deleted);

        decided.AppealStatus.Should().Be((int)AppealStatus.Accepted);
        decided.DecidedBy.Should().Be(this.otherModerator);
        decided.Answer.Should().Be("Sorry");

        (await this.board.Current.GetRepository<Activity>()
            .GetAsync(a => a.UserID == this.member && a.ModerationActionID == deleted.ID))
            .Should().Contain(a => a.ActivityFlags.AppealDecided);

        (await this.log.DecideAsync(decided, this.otherModerator, false, "No")).Should().BeFalse("already decided");
        this.Reload(deleted).AppealStatus.Should().Be((int)AppealStatus.Accepted);

        // the locked topic
        var topicToLock = this.Topic();
        var flags = topicToLock.TopicFlags;

        flags.IsLocked = true;
        this.board.Current.GetRepository<Topic>().Lock(topicToLock.ID, flags.BitValue);

        await this.log.DecideAsync(await this.Appealed(ModerationActionType.LockTopic), this.otherModerator, true, null);

        this.Topic().TopicFlags.IsLocked.Should().BeFalse();

        // the warning
        var warning = this.db.Open().Insert(
            new UserWarning
                {
                    UserID = this.member, MessageID = this.message, WarnedBy = this.moderator, Reason = "Rude",
                    Points = 5, Created = DateTime.UtcNow
                },
            selectIdentity: true);

        var warned = await this.log.AddAsync(ModerationActionType.Warn, this.member, this.Topic(), this.message, "Rude", "5", (int)warning);

        await this.log.AppealAsync(warned, this.member, "I was not rude");
        await this.log.DecideAsync(this.Reload(warned), this.otherModerator, true, null);

        (await this.board.Current.GetRepository<UserWarning>().ExistsAsync(w => w.ID == warning)).Should().BeFalse();

        // the suspension
        await this.board.Current.GetRepository<User>().SuspendAsync(this.member, DateTime.UtcNow.AddDays(3), "Rude", this.moderator);

        var suspended = await this.log.AddAsync(ModerationActionType.Suspend, this.member, reason: "Rude");

        await this.log.AppealAsync(suspended, this.member, "Too long");
        await this.log.DecideAsync(this.Reload(suspended), this.moderator, true, null);

        (await this.board.Current.GetRepository<User>().GetByIdAsync(this.member)).Suspended.Should().BeNull();
    }

    [Test]
    [Description("A rejected appeal keeps the decision and saves the answer")]
    public async Task Decide_Reject_Test()
    {
        var topicToLock = this.Topic();
        var flags = topicToLock.TopicFlags;

        flags.IsLocked = true;
        this.board.Current.GetRepository<Topic>().Lock(topicToLock.ID, flags.BitValue);

        var locked = await this.Appealed(ModerationActionType.LockTopic);

        (await this.log.DecideAsync(locked, this.otherModerator, false, "The rules are clear")).Should().BeTrue();

        this.Topic().TopicFlags.IsLocked.Should().BeTrue();

        var decided = this.Reload(locked);

        decided.AppealStatus.Should().Be((int)AppealStatus.Rejected);
        decided.Answer.Should().Be("The rules are clear");
    }

    [Test]
    [Description("The log shows the actions in the readable forums, the warnings only to the member and the moderators; the own entries and the open appeals can be filtered")]
    public async Task GetLogAsync_Visibility_Test()
    {
        var deleted = await this.log.AddAsync(ModerationActionType.DeletePost, this.member, this.Topic(), this.message);
        var warned = await this.log.AddAsync(ModerationActionType.Warn, this.member, this.Topic(), this.message, "Rude", "5");

        // in a forum the reader can't read
        var hiddenTopic = this.db.AddTopic(this.otherForum, this.member, "Hidden");
        var hidden = await this.log.AddAsync(
                         ModerationActionType.LockTopic,
                         this.member,
                         await this.board.Current.GetRepository<Topic>().GetByIdAsync(hiddenTopic));

        await this.log.AppealAsync(deleted, this.member, "No spam");

        async Task<int[]> Visible(int userId, bool isAdmin = false, bool mine = false, bool open = false)
        {
            var (actions, total) = await this.log.GetLogAsync(TestDatabase.BoardId, userId, isAdmin, mine, open, 0, 10);

            total.Should().Be(actions.Count);

            return [.. actions.Select(a => a.ID)];
        }

        (await Visible(this.reader)).Should().BeEquivalentTo([deleted.ID], "no warnings of others, no unreadable forum");
        (await Visible(this.member)).Should().BeEquivalentTo([deleted.ID, warned.ID, hidden.ID], "the own entries");
        (await Visible(this.member, mine: true)).Should().BeEquivalentTo([deleted.ID, warned.ID, hidden.ID]);
        (await Visible(this.reader, mine: true)).Should().BeEmpty();
        (await Visible(this.otherModerator)).Should().BeEquivalentTo([deleted.ID, warned.ID], "the moderated forum");
        (await Visible(this.reader, isAdmin: true)).Should().BeEquivalentTo([deleted.ID, warned.ID, hidden.ID]);
        (await Visible(this.otherModerator, open: true)).Should().BeEquivalentTo([deleted.ID]);

        // the newest first, paged
        var (page, count) = await this.log.GetLogAsync(TestDatabase.BoardId, this.reader, true, false, false, 1, 2);

        count.Should().Be(3);
        page.Should().ContainSingle().Which.ID.Should().Be(deleted.ID);
    }

    [Test]
    [Description("An action without a member, or on a post of a guest, is logged without a notification")]
    public async Task AddAsync_Without_Member_Test()
    {
        var guest = this.db.AddUser("Guest", u => u.Flags |= (int)UserFlags.Flags.IsGuest);

        (await this.log.AddAsync(ModerationActionType.LockTopic, null, this.Topic())).ID.Should().BePositive();
        (await this.log.AddAsync(ModerationActionType.LockTopic, guest, this.Topic())).ID.Should().BePositive();
        (await this.log.AddAsync(ModerationActionType.LockTopic, 98765, this.Topic())).ID.Should().BePositive("a deleted user");

        (await this.board.Current.GetRepository<Activity>().CountAsync(a => a.UserID > 0)).Should().Be(0);
    }

    [Test]
    [Description("An accepted appeal restores a deleted topic, also when it was deleted with its first post")]
    public async Task Decide_Accept_Restores_Topic_Test()
    {
        async Task DeleteTopic()
        {
            await this.board.Current.GetRepository<Topic>().DeleteAsync(this.forum, this.topic);
            this.Topic().TopicFlags.IsDeleted.Should().BeTrue();
        }

        await DeleteTopic();
        (await this.log.DecideAsync(await this.Appealed(ModerationActionType.DeleteTopic), this.otherModerator, true, null))
            .Should().BeTrue();
        this.Topic().TopicFlags.IsDeleted.Should().BeFalse();

        // the first post
        var first = (await this.board.Current.GetRepository<Message>().GetSingleAsync(m => m.TopicID == this.topic && m.Position == 0)).ID;

        await DeleteTopic();
        this.db.Open().UpdateOnly(
            () => new Message { Flags = new MessageFlags { IsApproved = true, IsBBCode = true, IsDeleted = true }.BitValue },
            m => m.ID == first);

        (await this.log.DecideAsync(await this.Appealed(ModerationActionType.DeletePost, first), this.otherModerator, true, null))
            .Should().BeTrue();
        this.Topic().TopicFlags.IsDeleted.Should().BeFalse();
    }

    [Test]
    [Description("An accepted appeal changes nothing when the action was undone or its post, topic or suspension is gone in the meantime")]
    public async Task Decide_Accept_Nothing_To_Undo_Test()
    {
        // the post is not deleted (restored by a moderator), or it is gone
        var restored = await this.Appealed(ModerationActionType.DeletePost, this.message);
        var erased = await this.Appealed(ModerationActionType.DeletePost, 98765);
        var unlocked = await this.Appealed(ModerationActionType.LockTopic);
        var notDeleted = await this.Appealed(ModerationActionType.DeleteTopic);
        var suspended = await this.log.AddAsync(ModerationActionType.Suspend, this.member);

        await this.log.AppealAsync(suspended, this.member, "Too long");

        // a post is moved back by the moderator
        var moved = await this.Appealed(ModerationActionType.MovePost, this.message);

        foreach (var entry in new[] { restored, erased, unlocked, notDeleted, this.Reload(suspended), moved })
        {
            (await this.log.DecideAsync(entry, this.otherModerator, true, null)).Should().BeTrue();
            this.Reload(entry).AppealStatus.Should().Be((int)AppealStatus.Accepted);
        }

        this.Topic().TopicFlags.IsDeleted.Should().BeFalse();
        this.Topic().TopicFlags.IsLocked.Should().BeFalse();
        (await this.board.Current.GetRepository<Message>().GetByIdAsync(this.message)).MessageFlags.IsDeleted.Should().BeFalse();
        (await this.board.Current.GetRepository<User>().GetByIdAsync(this.member)).Suspended.Should().BeNull();
    }

    private Topic Topic()
    {
        return this.board.Current.GetRepository<Topic>().GetById(this.topic);
    }

    private ModerationAction Reload(ModerationAction action)
    {
        return this.board.Current.GetRepository<ModerationAction>().GetById(action.ID);
    }

    private async Task<ModerationAction> Appealed(ModerationActionType type, int? messageId = null)
    {
        var entry = await this.log.AddAsync(type, this.member, this.Topic(), messageId);

        (await this.log.AppealAsync(entry, this.member, "Wrong")).Should().BeTrue();

        return this.Reload(entry);
    }
}
