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

using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.InputModels;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// The events of topics: saving the input, the members who go, the calendar list, the iCalendar file and the cleanup.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TopicEventTests
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    private TestBoardContext board;

    private int alice;

    private int bob;

    private int forum;

    [SetUp]
    public void SetUp()
    {
        var dateTime = Substitute.For<IDateTimeService>();

        dateTime.FormatCalendarDate(Arg.Any<DateTime>())
            .Returns(call => call.Arg<DateTime>().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        this.board = new TestBoardContext(b => b.RegisterInstance(dateTime).As<IDateTimeService>(), useDatabase: true);

        this.alice = this.board.Database.AddUser("Alice");
        this.bob = this.board.Database.AddUser("Bob");
        this.forum = this.board.Database.AddForum();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    private IRepository<TopicEvent> Events => this.board.Current.GetRepository<TopicEvent>();

    private int AddTopic(string subject = "Meetup", Action<Topic> configure = null)
    {
        return this.board.Database.AddTopic(
            this.forum,
            this.alice,
            subject,
            t =>
            {
                t.LastPosted = DateTime.UtcNow;
                configure?.Invoke(t);
            });
    }

    [Test]
    [Description("The input is checked: a start is needed, the end must not be before the start (all day: the days)")]
    public void Validate_Test()
    {
        TopicEventHelper.Validate(new TopicEventInputModel()).Should().BeNull("without the switch nothing is checked");
        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true }).Should().Be("NEED_START");

        var start = new DateTime(2026, 12, 18, 19, 0, 0, DateTimeKind.Unspecified);

        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true, Start = start, End = start.AddHours(-1) })
            .Should().Be("END_BEFORE_START");
        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true, Start = start, End = start.AddHours(-1), AllDay = true })
            .Should().BeNull("all day: the same day");
        TopicEventHelper.Validate(new TopicEventInputModel { AddEvent = true, Start = start, End = start.AddHours(3) })
            .Should().BeNull();
    }

    [Test]
    [Description("Times are saved in UTC (from the time zone of the user), all-day events as their days; the edit page gets the user times back")]
    public async Task Save_And_Load_Test()
    {
        var topic = this.AddTopic();

        await TopicEventHelper.SaveAsync(
            topic,
            new TopicEventInputModel
            {
                AddEvent = true,
                Start = new DateTime(2026, 12, 18, 19, 0, 30, DateTimeKind.Unspecified),
                End = new DateTime(2026, 12, 18, 22, 30, 0, DateTimeKind.Unspecified),
                Location = " <b>Town hall</b> "
            },
            Berlin);

        var saved = this.Events.GetByTopic(topic);

        saved.StartDate.Should().Be(new DateTime(2026, 12, 18, 18, 0, 0, DateTimeKind.Utc), "19:00 in Berlin is 18:00 UTC (seconds dropped)");
        saved.EndDate.Should().Be(new DateTime(2026, 12, 18, 21, 30, 0, DateTimeKind.Utc));
        saved.AllDay.Should().BeFalse();
        saved.Location.Should().Be("Town hall", "no html");

        var input = TopicEventHelper.ToInput(saved, Berlin);

        input.AddEvent.Should().BeTrue();
        input.Start.Should().Be(new DateTime(2026, 12, 18, 19, 0, 0, DateTimeKind.Unspecified));
        input.End.Should().Be(new DateTime(2026, 12, 18, 22, 30, 0, DateTimeKind.Unspecified));

        // all day: the days, an end on the same day is no end
        await TopicEventHelper.SaveAsync(
            topic,
            new TopicEventInputModel { AddEvent = true, AllDay = true, Start = new DateTime(2026, 12, 24, 15, 0, 0, DateTimeKind.Unspecified), End = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Unspecified) },
            Berlin);

        saved = this.Events.GetByTopic(topic);

        saved.AllDay.Should().BeTrue();
        saved.StartDate.Should().Be(new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc));
        saved.EndDate.Should().BeNull();
        saved.Location.Should().BeNull();
        (await this.Events.CountAsync(e => e.TopicID == topic)).Should().Be(1, "the event is changed, not added again");

        // the switch off: the event is deleted with its attendees
        await this.Events.ToggleAttendeeAsync(saved.ID, this.bob);
        await TopicEventHelper.SaveAsync(topic, new TopicEventInputModel(), Berlin);

        this.Events.GetByTopic(topic).Should().BeNull();
        (await this.board.Current.GetRepository<EventAttendee>().CountAsync(a => a.TopicEventID == saved.ID)).Should().Be(0);
    }

    [Test]
    [Description("A member goes to the event and not anymore; the list is in the order of the members")]
    public async Task Attendees_Test()
    {
        var topic = this.AddTopic();
        var topicEvent = await this.Events.SaveEventAsync(topic, DateTime.UtcNow.AddDays(3), null, false, null);

        (await this.Events.ToggleAttendeeAsync(topicEvent.ID, this.bob)).Should().BeTrue();
        (await this.Events.ToggleAttendeeAsync(topicEvent.ID, this.alice)).Should().BeTrue();

        this.Events.ListAttendees(topicEvent.ID).Select(u => u.ID).Should().Equal(this.bob, this.alice);

        (await this.Events.ToggleAttendeeAsync(topicEvent.ID, this.bob)).Should().BeFalse();

        this.Events.ListAttendees(topicEvent.ID).Select(u => u.ID).Should().Equal(this.alice);

        // a deleted member is removed from the list (Alice is the first user: the guest user of the test board)
        await this.Events.ToggleAttendeeAsync(topicEvent.ID, this.bob);
        await this.board.Current.GetRepository<User>().DeleteAsync(await this.board.Current.GetRepository<User>().GetByIdAsync(this.bob));

        (await this.board.Current.GetRepository<EventAttendee>().CountAsync(a => a.UserID == this.bob)).Should().Be(0);
    }

    [Test]
    [Description("The calendar lists the events of the time from forums the user can read, not deleted topics or events of other times")]
    public async Task List_In_Range_Test()
    {
        this.board.GrantAccess(this.bob, this.forum);

        var hidden = this.board.Database.AddForum();
        var december = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        var meeting = this.AddTopic("Meeting");
        var long_ = this.AddTopic("Holidays");
        var deleted = this.AddTopic("Deleted", t => t.Flags = 8);
        var later = this.AddTopic("Later");
        var other = this.board.Database.AddTopic(hidden, this.alice, "Hidden", t => t.LastPosted = DateTime.UtcNow);

        await this.Events.SaveEventAsync(meeting, december.AddDays(17).AddHours(18), null, false, null);
        await this.Events.SaveEventAsync(long_, december.AddDays(-3), december.AddDays(2), true, null);
        await this.Events.SaveEventAsync(deleted, december.AddDays(5), null, false, null);
        await this.Events.SaveEventAsync(later, december.AddMonths(2), null, false, null);
        await this.Events.SaveEventAsync(other, december.AddDays(5), null, false, null);

        var list = this.Events.ListInRange(this.bob, 1, december, december.AddMonths(1));

        list.Select(e => e.Item2.ID).Should().Equal([long_, meeting], "ordered by the start, the event that started before is in it");
        list[0].Item3.ID.Should().Be(this.forum);

        this.Events.ListInRange(this.alice, 1, december, december.AddMonths(1)).Should().BeEmpty("Alice has no access rows");
    }

    [Test]
    [Description("An end before the start is no end, the location is cut to the column (255 characters)")]
    public async Task Save_End_Before_Start_And_Long_Location_Test()
    {
        var topic = this.AddTopic();

        await TopicEventHelper.SaveAsync(
            topic,
            new TopicEventInputModel
            {
                AddEvent = true,
                Start = new DateTime(2026, 12, 18, 19, 0, 0, DateTimeKind.Unspecified),
                End = new DateTime(2026, 12, 18, 18, 0, 0, DateTimeKind.Unspecified),
                Location = new string('x', 300)
            },
            TimeZoneInfo.Utc);

        var saved = this.Events.GetByTopic(topic);

        saved.EndDate.Should().BeNull("the end before the start is no end");
        saved.Location.Should().HaveLength(255);

        TopicEventHelper.GetUserDays(saved, Berlin).Should().Be((new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Unspecified)), "an event without end has one day");
    }

    [Test]
    [Description("The days of an event in the time zone of the user and its end")]
    public void User_Days_And_End_Test()
    {
        var late = new TopicEvent { StartDate = new DateTime(2026, 12, 18, 23, 30, 0, DateTimeKind.Utc), EndDate = new DateTime(2026, 12, 19, 23, 0, 0, DateTimeKind.Utc) };

        TopicEventHelper.GetUserDays(late, Berlin).Should().Be((new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Unspecified)),
            "23:30 UTC is the next day in Berlin, the end at midnight belongs to the day before");
        TopicEventHelper.GetUserDays(late, TimeZoneInfo.Utc).Should().Be((new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Unspecified)));

        var allDay = new TopicEvent { AllDay = true, StartDate = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc), EndDate = new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Utc) };

        TopicEventHelper.GetUserDays(allDay, Berlin).Should().Be((new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Unspecified)), "the days do not move");
        TopicEventHelper.GetEnd(allDay).Should().Be(new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc));
        TopicEventHelper.GetEnd(new TopicEvent { StartDate = late.StartDate }).Should().Be(late.StartDate.AddHours(1), "no end: one hour");
    }

    [Test]
    [Description("The text of the date: the days of an all-day event, the end of the same day as a time, of another day with its date")]
    public void FormatWhen_Test()
    {
        static DateTime Utc(int day, int hour) => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

        var start = Utc(18, 18);

        TopicEventHelper.FormatWhen(new TopicEvent { AllDay = true, StartDate = Utc(24, 0) }).Should().Be("2026-12-24");
        TopicEventHelper.FormatWhen(new TopicEvent { AllDay = true, StartDate = Utc(24, 0), EndDate = Utc(26, 0) })
            .Should().Be("2026-12-24 – 2026-12-26");

        TopicEventHelper.FormatWhen(new TopicEvent { StartDate = start }).Should().Be("2026-12-18, 18:00");
        TopicEventHelper.FormatWhen(new TopicEvent { StartDate = start, EndDate = Utc(18, 20) }).Should().Be("2026-12-18, 18:00 – 20:00");
        TopicEventHelper.FormatWhen(new TopicEvent { StartDate = start, EndDate = Utc(20, 12) })
            .Should().Be("2026-12-18, 18:00 – 2026-12-20, 12:00");
    }

    [Test]
    [Description("The iCalendar file: UTC times, all-day dates with the day after the last day, escaped text, folded lines")]
    public void ICalendar_Test()
    {
        var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var timed = new TopicEvent
        {
            TopicID = 5,
            StartDate = new DateTime(2026, 12, 18, 18, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2026, 12, 18, 21, 30, 0, DateTimeKind.Utc),
            Location = "Town hall; room 1, floor 2"
        };

        var file = TopicEventHelper.ToICalendar(timed, "Meetup", "https://forum.example/topic/5/meetup", "forum.example", now);

        file.Should().StartWith("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n");
        file.Should().Contain("UID:topic-5@forum.example\r\n");
        file.Should().Contain("DTSTAMP:20261203T100000Z\r\n");
        file.Should().Contain("DTSTART:20261218T180000Z\r\nDTEND:20261218T213000Z\r\n");
        file.Should().Contain(@"LOCATION:Town hall\; room 1\, floor 2" + "\r\n");
        file.Should().EndWith("END:VEVENT\r\nEND:VCALENDAR\r\n");

        var allDay = new TopicEvent { TopicID = 6, AllDay = true, StartDate = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc) };

        file = TopicEventHelper.ToICalendar(allDay, new string('x', 100), "u", "h", now);

        file.Should().Contain("DTSTART;VALUE=DATE:20261224\r\nDTEND;VALUE=DATE:20261225\r\n");
        file.Should().NotContain("LOCATION");
        file.Split("\r\n").Should().OnlyContain(line => line.Length <= 75, "long lines are folded");
        file.Should().Contain("SUMMARY:" + new string('x', 67) + "\r\n " + new string('x', 33) + "\r\n");
    }

    [Test]
    [Description("Lines with non-ASCII characters are folded at 75 octets and an emoji is not split (it was folded at 75 characters)")]
    public void ICalendar_Folds_Octets_Test()
    {
        var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var allDay = new TopicEvent { TopicID = 6, AllDay = true, StartDate = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc) };
        var summary = "Weihnachtsfeier " + string.Concat(Enumerable.Repeat("äöü😀", 30));

        var file = TopicEventHelper.ToICalendar(allDay, summary, "u", "h", now);

        file.Split("\r\n").Should().OnlyContain(line => Encoding.UTF8.GetByteCount(line) <= 75, "lines have at most 75 octets");
        file.Should().NotContain("�");
        Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(file)).Should().Be(file, "no surrogate pair is split");

        // unfolded the text is complete
        file.Replace("\r\n ", string.Empty).Should().Contain($"SUMMARY:{summary}\r\n");
    }

    [Test]
    [Description("Erasing a topic deletes its event; merging moves it to the other topic when that has none")]
    public async Task Erase_And_Merge_Test()
    {
        var erased = this.AddTopic("Erased");
        var erasedEvent = await this.Events.SaveEventAsync(erased, DateTime.UtcNow.AddDays(1), null, false, null);
        await this.Events.ToggleAttendeeAsync(erasedEvent.ID, this.bob);

        await this.board.Current.GetRepository<Topic>().DeleteAsync(this.forum, erased, true);

        this.Events.GetByTopic(erased).Should().BeNull();
        (await this.board.Current.GetRepository<EventAttendee>().CountAsync(a => a.TopicEventID == erasedEvent.ID)).Should().Be(0);

        var source = this.AddTopic("Source");
        var target = this.AddTopic("Target");
        var withEvent = this.AddTopic("With event");

        await this.Events.SaveEventAsync(source, DateTime.UtcNow.AddDays(2), null, false, "Here");

        await this.Events.MoveEventAsync(source, target);

        this.Events.GetByTopic(target).Location.Should().Be("Here");
        this.Events.GetByTopic(source).Should().BeNull();

        await this.Events.SaveEventAsync(withEvent, DateTime.UtcNow.AddDays(5), null, false, "Kept");
        await this.Events.MoveEventAsync(target, withEvent);

        this.Events.GetByTopic(withEvent).Location.Should().Be("Kept", "the topic keeps its own event");
        this.Events.GetByTopic(target).Should().BeNull("the event of the merged topic is deleted");
    }
}
