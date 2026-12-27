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

namespace YAF.Core.Services;

using System;
using System.Globalization;

using FarsiLibrary.Utils;

/// <summary>
/// The YAF DateTime.
/// </summary>
public class DateTimeService : IDateTimeService, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DateTimeService"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public DateTimeService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    ///   Gets the time zone offset
    ///   for the current user.
    /// </summary>
    public TimeSpan TimeOffset
    {
        get
        {
            if (BoardContext.Current.PageData == null)
            {
                return new TimeSpan(0, this.Get<BoardSettings>().ServerTimeCorrection, 0);
            }

            var min = BoardContext.Current.TimeZoneUserOffSet;
            var hrs = min / 60;

            return new TimeSpan(
                hrs,
                min % 60 + this.Get<BoardSettings>().ServerTimeCorrection,
                0);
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
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        var dateFormat = this.FormatOrDefault("FORMAT_DATE_LONG", dateTime, "D");

        return this.FormatForUser(dateTime, dateFormat, () => PersianDateConverter.ToPersianDate(dateTime).ToString("D"));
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
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        var dateFormat = this.FormatOrDefault("FORMAT_DATE_SHORT", dateTime, "d");

        return this.FormatForUser(dateTime, dateFormat, () => PersianDateConverter.ToPersianDate(dateTime).ToString("d"));
    }

    /// <summary>
    /// Formats a DateTime value into 07.03.2003 22:32:34
    /// </summary>
    /// <param name="dateTime">
    /// The date Time.
    /// </param>
    /// <returns>
    /// Formatted  <see cref="string"/> of the formatted <see cref="DateTime"/> Object.
    /// </returns>
    public string FormatDateTime(DateTime dateTime)
    {
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        var dateFormat = this.FormatOrDefault("FORMAT_DATE_TIME_LONG", dateTime, "F");

        return this.FormatForUser(dateTime, dateFormat, () => PersianDateConverter.ToPersianDate(dateTime).ToString());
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
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        var dateFormat = this.FormatOrDefault("FORMAT_DATE_TIME_SHORT", dateTime, "G");

        return this.FormatForUser(dateTime, dateFormat, () => PersianDateConverter.ToPersianDate(dateTime).ToString("G"));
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

        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);
        var nowDateTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BoardContext.Current.TimeZoneInfoUser);

        var localization = BoardContext.Current.Get<ILocalization>();

        string dateFormat;

        if (dateTime.Date == nowDateTime.Date)
        {
            // today
            dateFormat = FormatOrDefault(() => localization.FormatString(localization.GetText("TodayAt"), dateTime), dateTime, "G");
        }
        else if (dateTime.Date == nowDateTime.AddDays(-1).Date)
        {
            // yesterday
            dateFormat = FormatOrDefault(() => localization.FormatString(localization.GetText("YesterdayAt"), dateTime), dateTime, "G");
        }
        else
        {
            dateFormat = this.FormatOrDefault("FORMAT_DATE_TIME_SHORT", dateTime, "G");
        }

        return this.FormatForUser(dateTime, dateFormat, () => PersianDateConverter.ToPersianDate(dateTime).ToString("G"));
    }

    /// <summary>
    /// Formats a DateTime value into 22:32:34
    /// </summary>
    /// <param name="dateTime">
    /// The date to be formatted
    /// </param>
    /// <returns>
    /// The format time.
    /// </returns>
    public string FormatTime(DateTime dateTime)
    {
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        var dateFormat = this.FormatOrDefault("FORMAT_TIME", dateTime, "T");

        return this.FormatForUser(dateTime, dateFormat, () => PersianDateConverter.ToPersianDate(dateTime).ToString("T"));
    }

    /// <summary>
    /// Gets the user DateTime.
    /// </summary>
    /// <param name="dateTime">The Date Time.</param>
    /// <returns>Returns the user Date Time</returns>
    public DateTime GetUserDateTime(DateTime dateTime)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);
    }

    /// <summary>
    /// Gets the user DateTime.
    /// </summary>
    /// <param name="dateTime">The Date Time.</param>
    /// <param name="timeZone">The time zone.</param>
    /// <returns>
    /// Returns the user Date Time
    /// </returns>
    public DateTime GetUserDateTime(DateTime dateTime, TimeZoneInfo timeZone)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(dateTime, timeZone);
    }

    /// <summary>
    /// Formats a date, or with a standard format if the format of the language file is not valid (the language files
    /// can be edited).
    /// </summary>
    /// <param name="format">Formats the date with the text of the language file.</param>
    /// <param name="dateTime">The date.</param>
    /// <param name="standardFormat">The .NET standard format, e.g. "D".</param>
    /// <returns>Returns the formatted date.</returns>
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
    /// Formats a date with the format of the language file, or with a standard format if that one is not valid.
    /// </summary>
    /// <param name="formatTag">The text of the language file with the format.</param>
    /// <param name="dateTime">The date.</param>
    /// <param name="standardFormat">The .NET standard format, e.g. "D".</param>
    /// <returns>Returns the formatted date.</returns>
    private string FormatOrDefault(string formatTag, DateTime dateTime, string standardFormat)
    {
        var localization = this.Get<ILocalization>();

        return FormatOrDefault(
            () => localization.FormatDateTime(localization.GetText(formatTag), dateTime),
            dateTime,
            standardFormat);
    }

    /// <summary>
    /// Returns the date of the Persian calendar (if enabled), else the formatted date (for a guest with the time zone).
    /// </summary>
    /// <param name="userDateTime">The date in the time zone of the user.</param>
    /// <param name="dateFormat">The formatted date.</param>
    /// <param name="persianDate">Formats the date of the Persian calendar.</param>
    /// <returns>Returns the formatted date for the current user.</returns>
    private string FormatForUser(DateTime userDateTime, string dateFormat, Func<string> persianDate)
    {
        if (BoardContext.Current.Get<BoardSettings>().UseFarsiCalender)
        {
            return persianDate();
        }

        return BoardContext.Current.IsGuest ? this.GuestFormat(dateFormat, userDateTime) : dateFormat;
    }

    /// <summary>
    /// The time of a guest with the offset of the time zone, e.g. " (UTC+02:00)" (the text was missing,
    /// guests saw nothing or the name of the missing text).
    /// </summary>
    /// <param name="dateFormat">The formatted date.</param>
    /// <param name="userDateTime">The date in the time zone of the user.</param>
    /// <returns>Returns the formatted date with the time zone.</returns>
    private string GuestFormat(string dateFormat, DateTime userDateTime)
    {
        // the offset of the date itself, so summer and winter time are right
        var offset = BoardContext.Current.TimeZoneInfoUser.GetUtcOffset(userDateTime);

        var sign = offset < TimeSpan.Zero ? "-" : "+";

        var offsetText = offset == TimeSpan.Zero
                             ? string.Empty
                             : $"{sign}{offset:hh\\:mm}";

        return $"{dateFormat} {string.Format(
            CultureInfo.InvariantCulture,
            this.Get<ILocalization>().GetText("TIMEZONES", "NAME_UTC"),
            offsetText)}";
    }
}