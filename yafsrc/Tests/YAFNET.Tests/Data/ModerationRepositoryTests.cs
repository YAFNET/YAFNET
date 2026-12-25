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

namespace YAF.Tests.Data;

using System.Threading.Tasks;

using YAF.Orm;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Reported posts, message history and event log repositories.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ModerationRepositoryTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private int guest;

    private int alice;

    private int bob;

    private int forum;

    private int topic;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;

        this.guest = this.db.AddUser("Guest");
        this.alice = this.db.AddUser("Alice");
        this.bob = this.db.AddUser("Bob");

        this.board.PageLoad.GuestUserID = this.guest;

        this.forum = this.db.AddForum();
        this.topic = this.db.AddTopic(this.forum, this.alice);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Reporting a post flags it, stores the original text and one audit row per reporter")]
    public async Task Report_Creates_Report_And_Audit_Test()
    {
        var messageId = this.db.AddMessage(this.topic, this.alice, "spam spam");

        await this.Reported.ReportAsync(this.Message(messageId), this.bob, DateTime.UtcNow, "is spam");

        this.Message(messageId).MessageFlags.IsReported.Should().BeTrue();
        (await this.Reported.GetByIdAsync(messageId)).Message.Should().Be("spam spam");

        var audit = (await this.Audits.GetAsync(a => a.MessageID == messageId)).Should().ContainSingle().Subject;
        audit.UserID.Should().Be(this.bob);
        audit.ReportedNumber.Should().Be(1);
        audit.ReportText.Should().EndWith("??is spam");
    }

    [Test]
    [Description("The same user reporting again increments the counter instead of adding an audit row")]
    public async Task Report_Twice_By_Same_User_Increments_Test()
    {
        var messageId = this.db.AddMessage(this.topic, this.alice);

        await this.Reported.ReportAsync(this.Message(messageId), this.bob, DateTime.UtcNow, "first");
        await this.Reported.ReportAsync(this.Message(messageId), this.bob, DateTime.UtcNow, null);

        (await this.Reported.CountAsync(r => r.ID == messageId)).Should().Be(1, "the report row is shared by all reporters");

        var audit = (await this.Audits.GetAsync(a => a.MessageID == messageId)).Should().ContainSingle().Subject;
        audit.ReportedNumber.Should().Be(2);
        audit.ReportText.Should().Contain("??first|").And.EndWith("??", "a null report text is stored as empty");
    }

    [Test]
    [Description("Different reporters each get their own audit row and the list counts them")]
    public async Task ListReported_Counts_Reporters_Test()
    {
        var messageId = this.db.AddMessage(this.topic, this.alice, "bad");

        await this.Reported.ReportAsync(this.Message(messageId), this.bob, DateTime.UtcNow, "a");
        await this.Reported.ReportAsync(this.Message(messageId), this.guest, DateTime.UtcNow, "b");

        var reported = (await this.Reported.ListReportedAsync(this.forum)).Should().ContainSingle().Subject;

        reported.MessageID.Should().Be(messageId);
        reported.NumberOfReports.Should().Be(2);
        reported.OriginalMessage.Should().Be("bad");
        reported.TopicID.Should().Be(this.topic);
    }

    [Test]
    [Description("Deleted posts, posts in deleted topics, other forums and unflagged posts are not listed")]
    public async Task ListReported_Excludes_Test()
    {
        var deletedPost = this.db.AddMessage(this.topic, this.alice);
        await this.Reported.ReportAsync(this.Message(deletedPost), this.bob, DateTime.UtcNow, "x");
        this.SetMessageFlag(deletedPost, f => f.IsDeleted = true);

        var deletedTopic = this.db.AddTopic(this.forum, this.alice, configure: t => t.Flags = 8);
        var inDeletedTopic = this.db.AddMessage(deletedTopic, this.alice);
        await this.Reported.ReportAsync(this.Message(inDeletedTopic), this.bob, DateTime.UtcNow, "x");

        var otherTopic = this.db.AddTopic(this.db.AddForum(), this.alice);
        var otherForum = this.db.AddMessage(otherTopic, this.alice);
        await this.Reported.ReportAsync(this.Message(otherForum), this.bob, DateTime.UtcNow, "x");

        var resolved = this.db.AddMessage(this.topic, this.alice);
        await this.Reported.ReportAsync(this.Message(resolved), this.bob, DateTime.UtcNow, "x");
        this.SetMessageFlag(resolved, f => f.IsReported = false);

        (await this.Reported.ListReportedAsync(this.forum)).Should().BeEmpty();
    }

    [Test]
    [Description("CopyOver replaces the stored original text with the current message text")]
    public async Task ReportCopyOver_Test()
    {
        var messageId = this.db.AddMessage(this.topic, this.alice, "before");
        await this.Reported.ReportAsync(this.Message(messageId), this.bob, DateTime.UtcNow, "x");

        var message = this.Message(messageId);
        message.MessageText = "after";

        await this.Reported.ReportCopyOverAsync(message);

        (await this.Reported.GetByIdAsync(messageId)).Message.Should().Be("after");
    }

    [Test]
    [Description("History lists old revisions oldest first, then the current message, and prunes old revisions")]
    public void MessageHistory_List_Test()
    {
        var edited = DateTime.UtcNow;
        var messageId = this.db.AddMessage(
            this.topic,
            this.alice,
            "v3",
            configure: m =>
            {
                m.Edited = edited;
                m.EditReason = "typo";
            });

        this.AddHistory(messageId, "v2", edited.AddDays(-1));
        this.AddHistory(messageId, "v1", edited.AddDays(-2));
        this.AddHistory(messageId, "ancient", edited.AddDays(-30));

        var list = this.Repository<MessageHistory>().List(messageId, 10);

        list.Select(h => h.Message).Should().Equal("v1", "v2", "v3");
        list[^1].EditReason.Should().Be("typo");
        list[^1].TopicID.Should().Be(this.topic);
        list[0].Name.Should().Be("Bob");

        this.Repository<MessageHistory>().Count(h => h.MessageID == messageId).Should().Be(2, "revisions older than daysToClean are deleted");
    }

    [Test]
    [Description("The current version of a message edited by another user shows that user, not the author")]
    public void MessageHistory_List_Current_Editor_Test()
    {
        var messageId = this.db.AddMessage(
            this.topic,
            this.alice,
            "edited by bob",
            configure: m =>
            {
                m.Edited = DateTime.UtcNow;
                m.EditedBy = this.bob;
            });

        var current = this.Repository<MessageHistory>().List(messageId, 10).Should().ContainSingle().Subject;

        current.EditedBy.Should().Be(this.bob);
        current.Name.Should().Be("Bob");

        var unedited = this.Repository<MessageHistory>().List(this.db.AddMessage(this.topic, this.alice, "original"), 10)
            .Should().ContainSingle().Subject;

        unedited.EditedBy.Should().Be(this.alice);
        unedited.Name.Should().Be("Alice");
    }

    [Test]
    [Description("A message that was never edited has no history, only the current message")]
    public void MessageHistory_List_Unedited_Message_Test()
    {
        var messageId = this.db.AddMessage(this.topic, this.alice, "original");

        var list = this.Repository<MessageHistory>().List(messageId, 10);

        var current = list.Should().ContainSingle().Subject;
        current.Message.Should().Be("original");
        current.Edited.Should().Be(current.Posted, "the page shows an unedited post as the original message");
    }

    [Test]
    [Description("History of a message that does not exist is empty")]
    public void MessageHistory_List_Missing_Message_Test()
    {
        this.Repository<MessageHistory>().List(int.MaxValue, 10).Should().BeEmpty();
    }

    [Test]
    [Description("The event log is filtered by date range and type, newest first, with the total row count")]
    public void EventLog_ListPaged_Filters_Test()
    {
        var now = DateTime.UtcNow;

        this.AddEvent(now.AddDays(-1), EventLogTypes.Error, this.alice);
        this.AddEvent(now.AddHours(-1), EventLogTypes.Warning, this.bob);
        this.AddEvent(now.AddMinutes(-1), EventLogTypes.Error, null);
        this.AddEvent(now.AddDays(-10), EventLogTypes.Error, this.alice);

        var all = this.EventLog.ListPaged(TestDatabase.BoardId, this.board.Current.GuestUserID, 0, 10, now.AddDays(-2), now, null);
        all.Select(e => e.Type).Should().Equal((int)EventLogTypes.Error, (int)EventLogTypes.Warning, (int)EventLogTypes.Error);
        all.Should().OnlyContain(e => e.TotalRows == 3);
        all[0].Name.Should().Be("Guest", "events without a user are shown as the guest user");

        var errors = this.EventLog.ListPaged(TestDatabase.BoardId, this.board.Current.GuestUserID, 0, 10, now.AddDays(-2), now, (int)EventLogTypes.Error);
        errors.Should().HaveCount(2).And.OnlyContain(e => e.TotalRows == 2);

        var page2 = this.EventLog.ListPaged(TestDatabase.BoardId, this.board.Current.GuestUserID, 1, 2, now.AddDays(-2), now, null);
        page2.Should().ContainSingle().Which.Type.Should().Be((int)EventLogTypes.Error);

        this.EventLog.ListPaged(TestDatabase.BoardId + 1, this.board.Current.GuestUserID, 0, 10, now.AddDays(-2), now, null)
            .Should().BeEmpty("events of users on another board are not listed");
    }

    [Test]
    [Description("spamOnly keeps only the spam event types")]
    public void EventLog_Lists_The_Entries_Of_A_Deleted_User_Test()
    {
        var now = DateTime.UtcNow;

        // written after the user was deleted
        this.EventLog.Insert(
            new EventLog
            {
                BoardID = TestDatabase.BoardId, UserID = 987654, EventTime = now, Source = "Spam", Description = "A deleted bot",
                EventType = EventLogTypes.SpamBotDetected
            });

        var entry = this.EventLog.ListPaged(TestDatabase.BoardId, this.board.Current.GuestUserID, 0, 10, now.AddDays(-1), now.AddDays(1), null)
            .Should().ContainSingle(e => e.Description == "A deleted bot").Subject;

        entry.UserID.Should().Be(0, "the user does not exist anymore");
        entry.TotalRows.Should().BePositive();

        this.EventLog.CountByType(TestDatabase.BoardId, this.board.Current.GuestUserID, now.AddDays(-1), now.AddDays(1))
            .Should().ContainKey((int)EventLogTypes.SpamBotDetected);
    }

    [Test]
    public void EventLog_ListPaged_SpamOnly_Test()
    {
        var now = DateTime.UtcNow;

        this.AddEvent(now.AddMinutes(-3), EventLogTypes.Error, this.alice);
        this.AddEvent(now.AddMinutes(-2), EventLogTypes.SpamBotDetected, this.alice);
        this.AddEvent(now.AddMinutes(-1), EventLogTypes.SpamMessageDetected, this.alice);

        this.EventLog.ListPaged(TestDatabase.BoardId, this.board.Current.GuestUserID, 0, 10, now.AddDays(-1), now, null, spamOnly: true)
            .Select(e => e.Type)
            .Should().BeEquivalentTo([(int)EventLogTypes.SpamMessageDetected, (int)EventLogTypes.SpamBotDetected]);
    }

    [Test]
    [Description("The delete of the event log and the spam log only deletes the entries of the board (and the spam log only spam entries)")]
    public async Task EventLog_DeleteBoardEntries_Test()
    {
        var now = DateTime.UtcNow;
        var otherBoardUser = this.db.AddUser("Other", u => u.BoardID = TestDatabase.BoardId + 1);

        this.AddEvent(now, EventLogTypes.Error, this.alice);
        this.AddEvent(now, EventLogTypes.SpamBotDetected, this.alice);
        this.AddEvent(now, EventLogTypes.Error, null);
        this.AddEvent(now, EventLogTypes.Error, otherBoardUser);
        this.AddEvent(now, EventLogTypes.SpamBotDetected, otherBoardUser);

        var otherBoardEntry = (await this.EventLog.GetSingleAsync(e => e.UserID == otherBoardUser && e.Type == (int)EventLogTypes.Error)).ID;

        // a single entry of another board is not deleted
        (await this.EventLog.DeleteBoardEntriesAsync(TestDatabase.BoardId, otherBoardEntry)).Should().Be(0);

        // the spam log deletes only spam entries of the board
        (await this.EventLog.DeleteBoardEntriesAsync(TestDatabase.BoardId, spamOnly: true)).Should().Be(1);
        (await this.EventLog.CountAsync(e => e.Type == (int)EventLogTypes.Error)).Should().Be(3);

        // the event log deletes the entries of the board, not the ones without a board and user (listed for every board)
        (await this.EventLog.DeleteBoardEntriesAsync(TestDatabase.BoardId)).Should().Be(1);
        (await this.EventLog.CountAsync(e => e.UserID == null)).Should().Be(1);

        // a host admin deletes them too
        (await this.EventLog.DeleteBoardEntriesAsync(TestDatabase.BoardId, includeGlobal: true)).Should().Be(1);

        (await this.EventLog.GetAsync(_ => true)).Select(e => e.UserID).Should().OnlyContain(id => id == otherBoardUser).And.HaveCount(2);
    }

    [Test]
    [Description("Entries written on a board are listed and deleted only on that board, also without a user (an admin of one board deleted the entries of every board)")]
    public async Task EventLog_Entries_Of_A_Board_Test()
    {
        var now = DateTime.UtcNow;
        var otherBoard = TestDatabase.BoardId + 1;

        this.AddEvent(now.AddMinutes(-3), EventLogTypes.Error, null, TestDatabase.BoardId);
        this.AddEvent(now.AddMinutes(-2), EventLogTypes.Warning, null, otherBoard);
        this.AddEvent(now.AddMinutes(-1), EventLogTypes.Information, null);

        this.EventLog.ListPaged(TestDatabase.BoardId, this.board.Current.GuestUserID, 0, 10, now.AddDays(-1), now, null)
            .Select(e => e.Type).Should().Equal((int)EventLogTypes.Information, (int)EventLogTypes.Error);
        this.EventLog.CountByType(TestDatabase.BoardId, this.board.Current.GuestUserID, now.AddDays(-1), now).Keys
            .Should().BeEquivalentTo([(int)EventLogTypes.Information, (int)EventLogTypes.Error]);

        // a host admin of this board deletes its entries and the ones without a board, not the other board's
        (await this.EventLog.DeleteBoardEntriesAsync(TestDatabase.BoardId, includeGlobal: true)).Should().Be(2);

        (await this.EventLog.GetAsync(_ => true)).Should().ContainSingle().Which.BoardID.Should().Be(otherBoard);
    }

    [Test]
    [Description("DeleteOld removes entries older than maxDays and keeps newer ones")]
    public void EventLog_DeleteOld_By_Age_Test()
    {
        this.AddEvent(DateTime.UtcNow.AddDays(-40), EventLogTypes.Error, this.alice);
        this.AddEvent(DateTime.UtcNow.AddDays(-5), EventLogTypes.Error, this.alice);

        this.EventLog.DeleteOld(Days(30), 1050).Should().Be(1);

        this.EventLog.Count(_ => true).Should().Be(1);
    }

    [Test]
    [Description("DeleteOld keeps the entries of each board as many days as the board keeps them, the entries without a board as long as the longest of them")]
    public void EventLog_DeleteOld_Per_Board_Test()
    {
        var otherBoard = TestDatabase.BoardId + 1;
        var now = DateTime.UtcNow;

        this.AddEvent(now.AddDays(-20), EventLogTypes.Error, null, TestDatabase.BoardId);
        this.AddEvent(now.AddDays(-20), EventLogTypes.Error, null, otherBoard);
        this.AddEvent(now.AddDays(-20), EventLogTypes.Error, null);
        this.AddEvent(now.AddDays(-40), EventLogTypes.Error, null);

        this.EventLog.DeleteOld(new Dictionary<int, int> { [TestDatabase.BoardId] = 10, [otherBoard] = 30 }, 1050)
            .Should().Be(2);

        this.EventLog.Get(_ => true).Select(e => (e.BoardID, (now - e.EventTime).Days))
            .Should().BeEquivalentTo([((int?)otherBoard, 20), ((int?)null, 20)]);
    }

    [Test]
    [Description("The audit log lists only its types, the event log lists the others; the delete of the event log keeps the audit entries")]
    public async Task EventLog_Audit_Filter_Test()
    {
        var now = DateTime.UtcNow;

        this.AddEvent(now.AddMinutes(-4), EventLogTypes.Error, this.alice);
        this.AddEvent(now.AddMinutes(-3), EventLogTypes.RoleAssigned, this.alice);
        this.AddEvent(now.AddMinutes(-2), EventLogTypes.LoginFailure, this.alice);
        this.AddEvent(now.AddMinutes(-1), EventLogTypes.SpamBotDetected, this.alice);

        List<int> Types(bool? audit) =>
            [.. this.EventLog.ListPaged(TestDatabase.BoardId, this.board.Current.GuestUserID, 0, 10, now.AddDays(-1), now, null, audit: audit).Select(e => e.Type)];

        Types(true).Should().BeEquivalentTo([(int)EventLogTypes.LoginFailure, (int)EventLogTypes.RoleAssigned]);
        Types(false).Should().BeEquivalentTo([(int)EventLogTypes.SpamBotDetected, (int)EventLogTypes.Error]);
        Types(null).Should().HaveCount(4);

        this.EventLog.CountByType(TestDatabase.BoardId, this.board.Current.GuestUserID, now.AddDays(-1), now, audit: true).Keys
            .Should().BeEquivalentTo([(int)EventLogTypes.LoginFailure, (int)EventLogTypes.RoleAssigned]);

        (await this.EventLog.DeleteBoardEntriesAsync(TestDatabase.BoardId, audit: false)).Should().Be(2);

        (await this.EventLog.GetAsync(_ => true)).Select(e => e.Type).Should()
            .BeEquivalentTo([(int)EventLogTypes.LoginFailure, (int)EventLogTypes.RoleAssigned], "the audit entries are kept");

        EventLogCategories.IsAudit((int)EventLogTypes.UserDeleted).Should().BeTrue();
        EventLogCategories.IsAudit((int)EventLogTypes.IpBanDetected).Should().BeFalse("a detected ban is no action of an administrator");
    }

    [Test]
    [Description("DeleteOld keeps the audit entries for their own days, they don't count for the number of entries that are kept")]
    public void EventLog_DeleteOld_Audit_Test()
    {
        var now = DateTime.UtcNow;

        this.AddEvents(1200);
        this.AddEvent(now.AddDays(-100), EventLogTypes.UserDeleted, this.alice, TestDatabase.BoardId);
        this.AddEvent(now.AddDays(-400), EventLogTypes.UserDeleted, this.alice, TestDatabase.BoardId);
        this.AddEvent(now.AddDays(-100), EventLogTypes.RoleRemoved, this.alice);

        // the 1200 hourly entries are 50 days old at most
        this.EventLog.DeleteOld(Days(60), 1050, Days(365)).Should().Be(151);

        this.EventLog.Count(e => e.Type == (int)EventLogTypes.Information).Should().Be(1050);
        this.EventLog.Get(e => e.Type != (int)EventLogTypes.Information).Select(e => (e.Type, (now - e.EventTime).Days))
            .Should().BeEquivalentTo(
                [((int)EventLogTypes.UserDeleted, 100), ((int)EventLogTypes.RoleRemoved, 100)],
                "the audit entries are older than the days of the event log, but not of the audit log");
    }

    [Test]
    [Description("DeleteOld leaves the log alone while it is below maxRows")]
    public void EventLog_DeleteOld_Below_MaxRows_Test()
    {
        this.AddEvents(20);

        this.EventLog.DeleteOld(Days(365), 50).Should().Be(0);

        this.EventLog.Count(_ => true).Should().Be(20);
    }

    [Test]
    [Description("DeleteOld trims the oldest entries once the log grows past maxRows (default board setting 1050)")]
    public void EventLog_DeleteOld_Above_MaxRows_Test()
    {
        this.AddEvents(1200);

        this.EventLog.DeleteOld(Days(365), 1050).Should().Be(150);

        this.EventLog.Count(_ => true).Should().Be(1050, "the log is above maxRows + 50 and is trimmed back to maxRows");
        this.EventLog.Count(e => e.Description == "event 149").Should().Be(0, "the oldest entries are deleted");
        this.EventLog.Count(e => e.Description == "event 150").Should().Be(1);
    }

    private IRepository<MessageReported> Reported => this.Repository<MessageReported>();

    private IRepository<MessageReportedAudit> Audits => this.Repository<MessageReportedAudit>();

    private IRepository<EventLog> EventLog => this.Repository<EventLog>();

    private IRepository<T> Repository<T>()
        where T : class, IEntity, new()
    {
        return this.board.Current.GetRepository<T>();
    }

    private Message Message(int id)
    {
        return this.Repository<Message>().GetById(id);
    }

    private void SetMessageFlag(int messageId, Action<MessageFlags> change)
    {
        var flags = this.Message(messageId).MessageFlags;
        change(flags);
        this.Repository<Message>().UpdateOnly(() => new Message { Flags = flags.BitValue }, m => m.ID == messageId);
    }

    private void AddHistory(int messageId, string text, DateTime edited)
    {
        using var connection = this.db.Open();

        connection.Insert(
            new MessageHistory
            {
                MessageID = messageId,
                Message = text,
                IP = "127.0.0.1",
                Edited = edited,
                EditedBy = this.bob,
                Flags = 0
            });
    }

    private static Dictionary<int, int> Days(int days) => new() { [TestDatabase.BoardId] = days };

    private void AddEvent(DateTime time, EventLogTypes type, int? userId, int? boardId = null)
    {
        using var connection = this.db.Open();

        connection.Insert(
            new EventLog { EventTime = time, Type = (int)type, UserID = userId, BoardID = boardId, Source = "test", Description = "d" });
    }

    private void AddEvents(int count)
    {
        using var connection = this.db.Open();

        var start = DateTime.UtcNow.AddHours(-count);

        connection.InsertAll(
            Enumerable.Range(0, count).Select(
                i => new EventLog
                {
                    EventTime = start.AddHours(i),
                    Type = (int)EventLogTypes.Information,
                    UserID = this.alice,
                    Source = "test",
                    Description = $"event {i}"
                }));
    }
}
