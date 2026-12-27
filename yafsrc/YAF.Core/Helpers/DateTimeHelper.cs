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

namespace YAF.Core.Helpers;

using System;
using System.Globalization;
using System.Text.RegularExpressions;

using FarsiLibrary.Utils;

/// <summary>
/// DateTime Helper
/// </summary>
public static class DateTimeHelper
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
    /// the SQL compatible DateTime Min Value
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
    /// gregorian calendar, the persian culture read 1990-05-17 as the year 2611), otherwise a date of the culture.
    /// </summary>
    /// <param name="value">The value of the field.</param>
    /// <param name="culture">The culture of the user.</param>
    /// <param name="date">The date.</param>
    /// <returns>True if the value is a date.</returns>
    public static bool TryReadDateField(string value, CultureInfo culture, out DateTime date)
    {
        date = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return DateTime.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
               || DateTime.TryParse(value, culture, DateTimeStyles.None, out date);
    }

    /// <summary>
    /// Reads the value of a date field with the persian calendar.
    /// </summary>
    /// <param name="value">The value, also with persian digits.</param>
    /// <param name="date">The (gregorian) date, the default if the value is no date.</param>
    /// <returns>Returns if the value is a date.</returns>
    public static bool TryReadPersianDateField(string value, out DateTime date)
    {
        date = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            date = PersianDateConverter.ToGregorianDateTime(new PersianDate(value.PersianNumberToEnglish()));

            return true;
        }
        catch (Exception)
        {
            // the library can only read a date or throw an error
            return false;
        }
    }

    /// <summary>
    /// Gets the time zone by id
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>Returns the Time Zone Info</returns>
    public static TimeZoneInfo GetTimeZoneInfo(string input)
    {
        if (Regex.IsMatch(input, @"^[\-?\+?\d]*$", RegexOptions.None, RegexHelper.Timeout))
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
    /// Gets the time zone offset.
    /// </summary>
    /// <param name="input">The input.</param>
    /// <returns>
    /// Returns the Offset
    /// </returns>
    public static int GetTimeZoneOffset(string input)
    {
        return GetTimeZoneOffset(GetTimeZoneInfo(input ?? string.Empty));
    }

    /// <summary>
    /// Gets the time zone offset.
    /// </summary>
    /// <param name="timeZoneInfo">The time zone information.</param>
    /// <returns>Returns the Offset</returns>
    public static int GetTimeZoneOffset(TimeZoneInfo timeZoneInfo)
    {
        // TotalMinutes preserves both the sign and the minutes component of the offset,
        // unlike formatting BaseUtcOffset with the "hh" custom format (which drops minutes
        // entirely, truncating half/quarter-hour offsets such as +05:30 or +05:45 to whole hours).
        return (int)timeZoneInfo.BaseUtcOffset.TotalMinutes;
    }

    /// <summary>
    /// The date diff day.
    /// </summary>
    /// <param name="startDate">
    /// The start date.
    /// </param>
    /// <param name="endDate">
    /// The end date.
    /// </param>
    /// <returns>
    /// The <see cref="int"/>.
    /// </returns>
    public static int DateDiffDay(DateTime startDate, DateTime endDate) => (endDate.Date - startDate.Date).Days;

    /// <summary>
    /// Returns the relative version of the provided DateTime, relative to now. E.g.: "2 days ago", or "in 6 months".
    /// References: https://stackoverflow.com/a/5427203
    /// </summary>
    /// <param name="dateTime">The DateTime to compare to Now</param>
    /// <returns>A friendly string</returns>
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

        var delta = ts.TotalSeconds;

        switch (delta)
        {
            case < 1 * Minute:
                {
                    var seconds = ts.Seconds == 1
                                      ? localizer.GetText("RELATIVE_TIME", "S")
                                      : localizer.GetTextFormatted("SS", ts.Seconds);

                    return localizer.GetTextFormatted(isFuture ? "FUTURE" : "PAST", seconds);
                }
            case < 2 * Minute:
                return isFuture
                           ? localizer.GetTextFormatted("FUTURE", localizer.GetText("RELATIVE_TIME", "M"))
                           : localizer.GetTextFormatted("PAST", localizer.GetText("RELATIVE_TIME", "M"));
            case < 45 * Minute:
                return isFuture
                           ? localizer.GetTextFormatted(
                               "FUTURE",
                               localizer.GetText("RELATIVE_TIME", "MM").FormatWith(ts.Minutes))
                           : localizer.GetTextFormatted(
                               "PAST",
                               localizer.GetText("RELATIVE_TIME", "MM").FormatWith(ts.Minutes));
            case < 90 * Minute:
                return isFuture
                           ? localizer.GetTextFormatted("FUTURE", localizer.GetText("RELATIVE_TIME", "H"))
                           : localizer.GetTextFormatted("PAST", localizer.GetText("RELATIVE_TIME", "H"));
            case < 24 * Hour:
                return isFuture
                           ? localizer.GetTextFormatted("FUTURE", localizer.GetTextFormatted("HH", ts.Hours))
                           : localizer.GetTextFormatted("PAST", localizer.GetTextFormatted("HH", ts.Hours));
            case < 48 * Hour:
                return isFuture
                           ? localizer.GetTextFormatted("FUTURE", localizer.GetText("RELATIVE_TIME", "D"))
                           : localizer.GetTextFormatted("PAST", localizer.GetText("RELATIVE_TIME", "D"));
            case < 30 * Day:
                return isFuture
                           ? localizer.GetTextFormatted("FUTURE", localizer.GetTextFormatted("DD", ts.Days))
                           : localizer.GetTextFormatted("PAST", localizer.GetTextFormatted("DD", ts.Days));
            case < 12 * Month:
                {
                    var months = Convert.ToInt32(Math.Floor((double) ts.Days / 30));
                    var monthsText = months <= 1
                                         ? localizer.GetText("RELATIVE_TIME", "MO")
                                         : localizer.GetTextFormatted("MOMO", months);

                    return localizer.GetTextFormatted(isFuture ? "FUTURE" : "PAST", monthsText);
                }
            default:
                {
                    var years = Convert.ToInt32(Math.Floor((double) ts.Days / 365));
                    var yearsText = years <= 1
                                        ? localizer.GetText("RELATIVE_TIME", "Y")
                                        : localizer.GetTextFormatted("YY", years);

                    return localizer.GetTextFormatted(isFuture ? "FUTURE" : "PAST", yearsText);
                }
        }
    }
}