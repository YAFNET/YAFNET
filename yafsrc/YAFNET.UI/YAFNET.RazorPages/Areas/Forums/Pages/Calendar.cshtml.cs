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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
namespace YAF.Pages;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Models;

/// <summary>
/// The calendar: the events of the topics of a month (only topics of forums the user can read).
/// </summary>
public class CalendarModel : ForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CalendarModel"/> class.
    /// </summary>
    public CalendarModel()
        : base("CALENDAR", ForumPages.Calendar)
    {
    }

    /// <summary>
    /// Gets the first day of the month.
    /// </summary>
    public DateTime Month { get; private set; }

    /// <summary>
    /// Gets the today of the user.
    /// </summary>
    public DateTime Today { get; private set; }

    /// <summary>
    /// Gets the days of the grid (whole weeks, starting with the first day of the week of the culture).
    /// </summary>
    public List<DateTime> Days { get; private set; } = [];

    /// <summary>
    /// Gets the events of the month (and the days of the grid), ordered by the start.
    /// </summary>
    public List<CalendarEvent> Events { get; private set; } = [];

    /// <summary>
    /// Gets the culture of the user (month and day names).
    /// </summary>
    public CultureInfo Culture => this.Get<ILocalization>().Culture;

    /// <summary>
    /// Gets the events of a day of the grid.
    /// </summary>
    /// <param name="day">The day.</param>
    /// <returns>The events.</returns>
    public IEnumerable<CalendarEvent> EventsOn(DateTime day)
    {
        return this.Events.Where(e => e.First <= day && e.Last >= day);
    }

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("CALENDAR", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Shows the month (y and m of the address, default: the month of today).
    /// </summary>
    /// <param name="y">The year.</param>
    /// <param name="m">The month.</param>
    /// <returns>The page.</returns>
    public IActionResult OnGet(int? y = null, int? m = null)
    {
        if (!this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.ShowCalendarTo))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var timeZone = this.PageBoardContext.TimeZoneInfoUser;

        this.Today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone).Date;

        this.Month = y is >= 1900 and <= 2200 && m is >= 1 and <= 12
                         ? new DateTime(y.Value, m.Value, 1, 0, 0, 0, DateTimeKind.Unspecified)
                         : new DateTime(this.Today.Year, this.Today.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var firstDayOfWeek = (int)this.Culture.DateTimeFormat.FirstDayOfWeek;
        var gridStart = this.Month.AddDays(-(((int)this.Month.DayOfWeek - firstDayOfWeek + 7) % 7));
        var monthEnd = this.Month.AddMonths(1);
        var gridEnd = monthEnd.AddDays((7 - ((int)monthEnd.DayOfWeek - firstDayOfWeek + 7) % 7) % 7);

        for (var day = gridStart; day < gridEnd; day = day.AddDays(1))
        {
            this.Days.Add(day);
        }

        // a day more on both sides: the days of the user are not the UTC days
        var events = this.GetRepository<TopicEvent>().ListInRange(
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.PageBoardID,
            DateTime.SpecifyKind(gridStart.AddDays(-1), DateTimeKind.Utc),
            DateTime.SpecifyKind(gridEnd.AddDays(1), DateTimeKind.Utc));

        foreach (var (topicEvent, topic, forum) in events)
        {
            var (first, last) = TopicEventHelper.GetUserDays(topicEvent, timeZone);

            if (last < gridStart || first >= gridEnd)
            {
                continue;
            }

            this.Events.Add(new CalendarEvent(topicEvent, topic, forum, first, last));
        }

        return this.Page();
    }

    /// <summary>
    /// An event of the calendar with its days in the time zone of the user.
    /// </summary>
    /// <param name="Event">The event.</param>
    /// <param name="Topic">The topic.</param>
    /// <param name="Forum">The forum of the topic.</param>
    /// <param name="First">The first day.</param>
    /// <param name="Last">The last day.</param>
    public record CalendarEvent(TopicEvent Event, Topic Topic, Forum Forum, DateTime First, DateTime Last);
}
