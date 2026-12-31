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

namespace YAF.Core.Services;

using System;

using FarsiLibrary.Core.Utils;

/// <summary>
/// Formats dates and times in the time zone, language and calendar of the current user (for guests with the time zone).
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="boardSettings">Gets the current settings of the board (they change when an administrator saves them).</param>
/// <param name="localization">Gets the texts in the language of the current user.</param>
public class DateTimeService(
    BoardContext boardContext,
    Func<BoardSettings> boardSettings,
    Func<ILocalization> localization) : IDateTimeService
{
    /// <summary>
    ///   Gets the time zone offset
    ///   for the current user.
    /// </summary>
    public TimeSpan TimeOffset
    {
        get
        {
            if (boardContext.PageData == null)
            {
                return new TimeSpan(0, boardSettings().ServerTimeCorrection, 0);
            }

            var min = boardContext.TimeZoneUserOffSet;
            var hrs = min / 60;

            return new TimeSpan(hrs, min % 60 + boardSettings().ServerTimeCorrection, 0);
        }
    }

    /// <summary>
    /// Formats a DateTime value into 7. february 2003
    /// </summary>
    /// <param name="dateTime">
    /// The date to be formatted
    /// </param>
    /// <returns>
    /// The format date long.
    /// </returns>
    public string FormatDateLong(DateTime dateTime)
    {
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, boardContext.TimeZoneInfoUser);

        var dateFormat = FormatOrDefault(
            () => FormatDateTimeWithText(localization(), "FORMAT_DATE_LONG", dateTime),
            dateTime,
            "D");

        return boardContext.BoardSettings.UseFarsiCalender
                   ? PersianDateConverter.ToPersianDate(dateTime).ToString("D")
                   : this.ReturnFormat(dateFormat, dateTime);
    }

    /// <summary>
    /// Formats a calendar date (e.g. a birthday) into 7. february 2003, it is no point in time:
    /// it is not converted into the time zone of the user.
    /// </summary>
    /// <param name="date">
    /// The date to be formatted
    /// </param>
    /// <returns>
    /// The format date long.
    /// </returns>
    public string FormatCalendarDate(DateTime date)
    {
        var dateFormat = FormatOrDefault(
            () => FormatDateTimeWithText(localization(), "FORMAT_DATE_LONG", date),
            date,
            "D");

        return boardContext.BoardSettings.UseFarsiCalender
                   ? PersianDateConverter.ToPersianDate(date).ToString("D")
                   : dateFormat;
    }

    /// <summary>
    /// Formats a DateTime value into 07.03.2003
    /// </summary>
    /// <param name="dateTime">
    /// The date Time.
    /// </param>
    /// <returns>
    /// Short formatted date.
    /// </returns>
    public string FormatDateShort(DateTime dateTime)
    {
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, boardContext.TimeZoneInfoUser);

        var dateFormat = FormatOrDefault(
            () => FormatDateTimeWithText(boardContext.Get<ILocalization>(), "FORMAT_DATE_SHORT", dateTime),
            dateTime,
            "d");

        return boardContext.BoardSettings.UseFarsiCalender
                   ? PersianDateConverter.ToPersianDate(dateTime).ToString("d")
                   : this.ReturnFormat(dateFormat, dateTime);
    }

    /// <summary>
    /// Formats a DateTime value into 07.03.2003 22:32:34
    /// </summary>
    /// <param name="dateTime">
    /// The date Time.
    /// </param>
    /// <returns>
    /// Formatted  <see cref="string"/> of the formatted <see cref="System.DateTime"/> Object.
    /// </returns>
    public string FormatDateTime(DateTime dateTime)
    {
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, boardContext.TimeZoneInfoUser);

        var dateFormat = FormatOrDefault(
            () => FormatDateTimeWithText(boardContext.Get<ILocalization>(), "FORMAT_DATE_TIME_LONG", dateTime),
            dateTime,
            "F");

        return boardContext.BoardSettings.UseFarsiCalender
                   ? PersianDateConverter.ToPersianDate(dateTime).ToString()
                   : this.ReturnFormat(dateFormat, dateTime);
    }

    /// <summary>
    /// This formats a DateTime into a short string
    /// </summary>
    /// <param name="dateTime">
    /// The date Time.
    /// </param>
    /// <returns>
    /// The formatted string created from the DateTime object.
    /// </returns>
    public string FormatDateTimeShort(DateTime dateTime)
    {
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, boardContext.TimeZoneInfoUser);

        var dateFormat = FormatOrDefault(
            () => FormatDateTimeWithText(boardContext.Get<ILocalization>(), "FORMAT_DATE_TIME_SHORT", dateTime),
            dateTime,
            "G");

        return boardContext.BoardSettings.UseFarsiCalender
                   ? PersianDateConverter.ToPersianDate(dateTime).ToString("G")
                   : this.ReturnFormat(dateFormat, dateTime);
    }

    /// <summary>
    /// Formats a DateTime value into 07.03.2003 00:00:00 except if
    ///   the date is yesterday or today -- in which case it says that.
    /// </summary>
    /// <param name="dateTime">
    /// The date Time.
    /// </param>
    /// <returns>
    /// Formatted string of DateTime object
    /// </returns>
    public string FormatDateTimeTopic(DateTime dateTime)
    {
        if (dateTime.Kind == DateTimeKind.Local)
        {
            dateTime = DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified);
        }

        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, boardContext.TimeZoneInfoUser);
        var nowDateTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, boardContext.TimeZoneInfoUser);

        var dateFormat = FormatOrDefault(
            () =>
            {
                if (dateTime.Date == nowDateTime.Date)
                {
                    return FormatStringWithText(boardContext.Get<ILocalization>(), "TodayAt", dateTime);
                }

                return dateTime.Date == nowDateTime.AddDays(-1).Date
                           ? FormatStringWithText(boardContext.Get<ILocalization>(), "YesterdayAt", dateTime)
                           : FormatDateTimeWithText(boardContext.Get<ILocalization>(), "FORMAT_DATE_TIME_SHORT", dateTime);
            },
            dateTime,
            "G");

        return boardContext.BoardSettings.UseFarsiCalender
                   ? PersianDateConverter.ToPersianDate(dateTime).ToString("G")
                   : this.ReturnFormat(dateFormat, dateTime);
    }

    /// <summary>
    /// Formats a DateTime value into 22:32:34
    /// </summary>
    /// <param name="dateTime">
    /// The date to be formatted
    /// </param>
    /// <returns>
    /// The formatted time.
    /// </returns>
    public string FormatTime(DateTime dateTime)
    {
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, boardContext.TimeZoneInfoUser);

        var dateFormat = FormatOrDefault(
            () => FormatDateTimeWithText(boardContext.Get<ILocalization>(), "FORMAT_TIME", dateTime),
            dateTime,
            "T");

        return boardContext.BoardSettings.UseFarsiCalender
                   ? PersianDateConverter.ToPersianDate(dateTime).ToString("T")
                   : this.ReturnFormat(dateFormat, dateTime);
    }

    /// <summary>
    /// Converts a UTC time into the time zone of the current user.
    /// </summary>
    /// <param name="dateTime">The time (UTC).</param>
    /// <returns>The time in the time zone of the user.</returns>
    public DateTime GetUserDateTime(DateTime dateTime)
    {
        return GetUserDateTime(dateTime, boardContext.TimeZoneInfoUser);
    }

    /// <summary>
    /// Converts a UTC time into a time zone.
    /// </summary>
    /// <param name="dateTime">The time (UTC).</param>
    /// <param name="timeZone">The time zone.</param>
    /// <returns>
    /// The time in the time zone.
    /// </returns>
    public DateTime GetUserDateTime(DateTime dateTime, TimeZoneInfo timeZone)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(dateTime, timeZone);
    }

    /// <summary>
    /// Formats a date with the format of the language file, or with a standard format if that one is not valid (the
    /// language files can be edited).
    /// </summary>
    /// <param name="format">Formats the date with the text of the language file.</param>
    /// <param name="dateTime">The date.</param>
    /// <param name="standardFormat">The .NET standard format, e.g. "D".</param>
    /// <returns>The formatted date.</returns>
    private static string FormatOrDefault(Func<string> format, DateTime dateTime, string standardFormat)
    {
        try
        {
            return format();
        }
        catch (Exception)
        {
            return dateTime.ToString(standardFormat);
        }
    }

    /// <summary>
    /// Returns the format, for guests with the time zone (e.g. " (UTC+02:00)") appended.
    /// </summary>
    /// <param name="dateFormat">The date format.</param>
    /// <param name="userDateTime">The formatted date in the time zone of the user.</param>
    /// <returns>The formatted date, for guests with the time zone.</returns>
    private string ReturnFormat(string dateFormat, DateTime userDateTime)
    {
        if (!boardContext.IsGuest)
        {
            return dateFormat;
        }

        // the offset of the date itself, so summer and winter time are right
        var offset = boardContext.TimeZoneInfoUser.GetUtcOffset(userDateTime);

        var sign = offset < TimeSpan.Zero ? "-" : "+";

        var offsetText = offset == TimeSpan.Zero ? string.Empty : $"{sign}{offset:hh\\:mm}";

        // the space is added here, translations would drop a leading space of the text
        return $"{dateFormat} {string.Format(
            CultureInfo.InvariantCulture,
            localization().GetText("TIMEZONES", "NAME_UTC"),
            offsetText)}";
    }

    /// <summary>
    /// Formats a date with the format of a text of the language file.
    /// </summary>
    /// <param name="localization">The localization (resolved once for the format and the text).</param>
    /// <param name="tag">The tag of the format text.</param>
    /// <param name="dateTime">The date.</param>
    /// <returns>The formatted date.</returns>
    private static string FormatDateTimeWithText(ILocalization localization, string tag, DateTime dateTime)
    {
        return localization.FormatDateTime(localization.GetText(tag), dateTime);
    }

    /// <summary>
    /// Formats a date with a text of the language file that contains the date (e.g. today at).
    /// </summary>
    /// <param name="localization">The localization (resolved once for the format and the text).</param>
    /// <param name="tag">The tag of the text.</param>
    /// <param name="dateTime">The date.</param>
    /// <returns>The formatted text.</returns>
    private static string FormatStringWithText(ILocalization localization, string tag, DateTime dateTime)
    {
        return localization.FormatString(localization.GetText(tag), dateTime);
    }
}