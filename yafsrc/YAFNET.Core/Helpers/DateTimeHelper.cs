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

namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

using FarsiLibrary.Core.Utils;

using YAF.Core.Context;

/// <summary>
/// Converts and formats dates and time zones.
/// </summary>
public static partial class DateTimeHelper
{
    /// <summary>
    /// The second.
    /// </summary>
    private const int Second = 1;

    /// <summary>
    /// The minute.
    /// </summary>
    private const int Minute = 60 * Second;

    /// <summary>
    /// The hour.
    /// </summary>
    private const int Hour = 60 * Minute;

    /// <summary>
    /// The day.
    /// </summary>
    private const int Day = 24 * Hour;

    /// <summary>
    /// The month.
    /// </summary>
    private const int Month = 30 * Day;

    /// <summary>
    /// Converts the time a user entered (in the time zone of the user) to UTC.
    /// </summary>
    /// <param name="userTime">The time of the user.</param>
    /// <param name="timeZone">The time zone of the user.</param>
    /// <returns>The time in UTC.</returns>
    public static DateTime UserTimeToUtc(DateTime userTime, TimeZoneInfo timeZone)
    {
        // the time of a date field (datetime-local) has no kind, it is the time of the zone of the user
        var unspecified = DateTime.SpecifyKind(userTime, DateTimeKind.Unspecified);

        try
        {
            return TimeZoneInfo.ConvertTimeToUtc(unspecified, timeZone ?? TimeZoneInfo.Utc);
        }
        catch (ArgumentException)
        {
            // a time skipped by the change to daylight saving time
            return TimeZoneInfo.ConvertTimeToUtc(unspecified.AddHours(1), timeZone ?? TimeZoneInfo.Utc);
        }
    }

    /// <summary>
    /// Gets the smallest date that all databases can store (the year 1903).
    /// </summary>
    /// <returns>
    /// Returns the SQL compatible DateTime Min Value
    /// </returns>
    public static DateTime SqlDbMinTime()
    {
        return DateTime.MinValue.AddYears(1902);
    }

    /// <summary>
    /// Reads the value of a date field: the date field of the browser sends yyyy-MM-dd (it is read with the
    /// gregorian calendar, the persian culture read 2026-11-01 as the year 2647), with the persian calendar a
    /// persian date (e.g. 1404/09/14, also with persian digits) is read, otherwise a date of the culture.
    /// </summary>
    /// <param name="value">The value of the field.</param>
    /// <param name="persianCalendar">Whether the persian calendar is used.</param>
    /// <param name="culture">The culture of the user.</param>
    /// <param name="date">The date.</param>
    /// <returns>True if the value is a date.</returns>
    public static bool TryReadDateField(string value, bool persianCalendar, CultureInfo culture, out DateTime date)
    {
        date = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (DateTime.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return true;
        }

        if (!persianCalendar)
        {
            return DateTime.TryParse(value, culture, DateTimeStyles.None, out date);
        }

        try
        {
            date = PersianDateConverter.ToGregorianDateTime(new PersianDate(value.PersianNumberToEnglish()));

            return true;
        }
        catch (Exception)
        {
            date = default;

            return false;
        }
    }

    /// <summary>
    /// Gets the time zone by id.
    /// </summary>
    /// <param name="input">The time zone id (an old numeric offset is not a time zone).</param>
    /// <returns>The time zone, or the local time zone of the server if the id is a number or unknown.</returns>
    public static TimeZoneInfo GetTimeZoneInfo(string input)
    {
        if (LocalRegex().IsMatch(input))
        {
            return TimeZoneInfo.Local;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(input);
        }
        catch (Exception)
        {
            return TimeZoneInfo.Local;
        }
    }

    /// <summary>
    /// Gets the base offset of a time zone to UTC (without daylight saving time).
    /// </summary>
    /// <param name="input">The time zone id (the local time zone of the server if it is unknown).</param>
    /// <returns>
    /// The offset in minutes.
    /// </returns>
    public static int GetTimeZoneOffset(string input)
    {
        TimeZoneInfo timeZone;

        try
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(input);
        }
        catch (Exception)
        {
            timeZone = TimeZoneInfo.Local;
        }

        return GetTimeZoneOffset(timeZone);
    }

    /// <summary>
    /// Gets the base offset of a time zone to UTC (without daylight saving time).
    /// </summary>
    /// <param name="timeZoneInfo">The time zone information.</param>
    /// <returns>The offset in minutes.</returns>
    public static int GetTimeZoneOffset(TimeZoneInfo timeZoneInfo)
    {
        // TotalMinutes preserves both the sign and the minutes component of the offset,
        // unlike formatting BaseUtcOffset with the "hh" custom format (which drops minutes
        // entirely, truncating half/quarter-hour offsets such as +05:30 or +05:45 to whole hours).
        return (int)timeZoneInfo.BaseUtcOffset.TotalMinutes;
    }

    /// <summary>
    /// Counts the days between two dates (the times of day are ignored).
    /// </summary>
    /// <param name="startDate">
    /// The start date.
    /// </param>
    /// <param name="endDate">
    /// The end date.
    /// </param>
    /// <returns>
    /// The number of days, negative if the end date is before the start date.
    /// </returns>
    public static int DateDiffDay(DateTime startDate, DateTime endDate)
    {
        return (endDate.Date - startDate.Date).Days;
    }

    /// <summary>
    /// Returns the relative version of the provided DateTime, relative to now. E.g.: "2 days ago", or "in 6 months".
    /// References: <see href="https://stackoverflow.com/a/5427203"/>
    /// </summary>
    /// <param name="dateTime">The date (UTC) to compare to now.</param>
    /// <returns>The localized relative time.</returns>
    public static string ToRelativeTime(this DateTime dateTime)
    {
        var localizer = BoardContext.Current.Get<ILocalization>();

        if (DateTime.UtcNow.Ticks == dateTime.Ticks)
        {
            return localizer.GetText("RELATIVE_TIME", "NOW");
        }

        var isFuture = DateTime.UtcNow.Ticks < dateTime.Ticks;
        var ts = DateTime.UtcNow.Ticks < dateTime.Ticks
                     ? new TimeSpan(dateTime.Ticks - DateTime.UtcNow.Ticks)
                     : new TimeSpan(DateTime.UtcNow.Ticks - dateTime.Ticks);

        // the texts are always read from RELATIVE_TIME, a tag without the page is searched on all pages,
        // e.g. "SS" (seconds) is also the country South Sudan
        string Text(string tag, object value = null) =>
            value is null ? localizer.GetText("RELATIVE_TIME", tag) : localizer.GetText("RELATIVE_TIME", tag).FormatWith(value);

        var text = ts.TotalSeconds switch
        {
            < 1 * Minute => ts.Seconds == 1 ? Text("S") : Text("SS", ts.Seconds),
            < 2 * Minute => Text("M"),
            < 45 * Minute => Text("MM", ts.Minutes),
            < 90 * Minute => Text("H"),
            < 24 * Hour => Text("HH", ts.Hours),
            < 48 * Hour => Text("D"),
            < 30 * Day => Text("DD", ts.Days),
            < 12 * Month => ts.Days / 30 <= 1 ? Text("MO") : Text("MOMO", ts.Days / 30),
            _ => ts.Days / 365 <= 1 ? Text("Y") : Text("YY", ts.Days / 365)
        };

        return Text(isFuture ? "FUTURE" : "PAST", text);
    }

    /// <summary>
    /// Formats the date (UTC) as ISO 8601 UTC time for the browser, e.g. <c>2026-12-10T14:03:00.000Z</c>.
    /// </summary>
    /// <param name="dateTime">The date (UTC; a local time is converted).</param>
    /// <returns>The ISO 8601 time.</returns>
    public static string ToIsoUtc(this DateTime dateTime)
    {
        var utc = dateTime.Kind == DateTimeKind.Local ? dateTime.ToUniversalTime() : dateTime;

        return utc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Renders the date as <c>&lt;abbr class="timeago"&gt;</c> with the formatted date in the tooltip and the time
    /// (UTC) in <c>data-time</c>; the text is the relative time (e.g. <c>5 minutes ago</c>) if
    /// <paramref name="relative"/> is set, otherwise the formatted date. The browser updates relative times
    /// (relativeTime.ts) without reloading the page.
    /// </summary>
    /// <param name="dateTime">The date (UTC).</param>
    /// <param name="formatted">The formatted date (html).</param>
    /// <param name="relative">Whether the text is the relative time.</param>
    /// <returns>The <c>abbr</c> tag.</returns>
    public static string ToTimeAgoHtml(this DateTime dateTime, string formatted, bool relative)
    {
        var text = relative ? dateTime.ToRelativeTime() : formatted;

        return $"""<abbr class="timeago" data-time="{dateTime.ToIsoUtc()}" title="{WebUtility.HtmlEncode(formatted)}" data-bs-toggle="tooltip" data-bs-html="true">{text}</abbr>""";
    }

    /// <summary>
    /// Gets the texts of the relative times (<c>RELATIVE_TIME</c>) for the browser (relativeTime.ts), with the
    /// current server time, the browser calculates the times with it (its clock can be wrong).
    /// </summary>
    /// <returns>The texts and the server time as JSON.</returns>
    public static string GetRelativeTimeTextsJson()
    {
        var localizer = BoardContext.Current.Get<ILocalization>();

        var texts = new Dictionary<string, string>
                        {
                            ["now"] = DateTime.UtcNow.ToIsoUtc()
                        };

        foreach (var tag in (string[])["NOW", "PAST", "FUTURE", "S", "SS", "M", "MM", "H", "HH", "D", "DD", "MO", "MOMO", "Y", "YY"])
        {
            texts[tag] = localizer.GetText("RELATIVE_TIME", tag);
        }

        return System.Text.Json.JsonSerializer.Serialize(texts);
    }

    [GeneratedRegex(@"^[\-?\+?\d]*$")]
    private static partial Regex LocalRegex();
}