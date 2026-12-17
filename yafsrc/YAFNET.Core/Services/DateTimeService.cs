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

namespace YAF.Core.Services;

using System;

using FarsiLibrary.Core.Utils;

/// <summary>
/// Formats dates and times in the time zone, language and calendar of the current user (for guests with the time zone).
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
    /// Gets or sets the service locator.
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

            return new TimeSpan(hrs, min % 60 + this.Get<BoardSettings>().ServerTimeCorrection, 0);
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
        string dateFormat;
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        try
        {
            dateFormat =
                FormatDateTimeWithText(this.Get<ILocalization>(), "FORMAT_DATE_LONG", dateTime);
        }
        catch (Exception)
        {
            dateFormat = dateTime.ToString("D");
        }

        return BoardContext.Current.BoardSettings.UseFarsiCalender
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
        string dateFormat;

        try
        {
            dateFormat =
                FormatDateTimeWithText(this.Get<ILocalization>(), "FORMAT_DATE_LONG", date);
        }
        catch (Exception)
        {
            dateFormat = date.ToString("D");
        }

        return BoardContext.Current.BoardSettings.UseFarsiCalender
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
        string dateFormat;
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        try
        {
            dateFormat =
                FormatDateTimeWithText(BoardContext.Current.Get<ILocalization>(), "FORMAT_DATE_SHORT", dateTime);
        }
        catch (Exception)
        {
            dateFormat = dateTime.ToString("d");
        }

        return BoardContext.Current.BoardSettings.UseFarsiCalender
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
        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        string dateFormat;

        try
        {
            dateFormat =
                FormatDateTimeWithText(BoardContext.Current.Get<ILocalization>(), "FORMAT_DATE_TIME_LONG", dateTime);
        }
        catch (Exception)
        {
            dateFormat = dateTime.ToString("F");
        }

        return BoardContext.Current.BoardSettings.UseFarsiCalender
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
        string dateFormat;

        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        try
        {
            dateFormat =
                FormatDateTimeWithText(BoardContext.Current.Get<ILocalization>(), "FORMAT_DATE_TIME_SHORT", dateTime);
        }
        catch (Exception)
        {
            dateFormat = dateTime.ToString("G");
        }

        return BoardContext.Current.BoardSettings.UseFarsiCalender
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

        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);
        var nowDateTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BoardContext.Current.TimeZoneInfoUser);

        string dateFormat;
        try
        {
            if (dateTime.Date == nowDateTime.Date)
            {
                // today
                dateFormat =
                    FormatStringWithText(BoardContext.Current.Get<ILocalization>(), "TodayAt", dateTime);
            }
            else if (dateTime.Date == nowDateTime.AddDays(-1).Date)
            {
                // yesterday
                dateFormat =
                    FormatStringWithText(BoardContext.Current.Get<ILocalization>(), "YesterdayAt", dateTime);
            }
            else
            {
                dateFormat =
                    FormatDateTimeWithText(BoardContext.Current.Get<ILocalization>(), "FORMAT_DATE_TIME_SHORT", dateTime);
            }
        }
        catch (Exception)
        {
            dateFormat = dateTime.ToString("G");
        }

        return BoardContext.Current.BoardSettings.UseFarsiCalender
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
        string dateFormat;

        dateTime = TimeZoneInfo.ConvertTimeFromUtc(dateTime, BoardContext.Current.TimeZoneInfoUser);

        try
        {
            dateFormat =
                FormatDateTimeWithText(BoardContext.Current.Get<ILocalization>(), "FORMAT_TIME", dateTime);
        }
        catch (Exception)
        {
            dateFormat = dateTime.ToString("T");
        }

        return BoardContext.Current.BoardSettings.UseFarsiCalender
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
        return GetUserDateTime(dateTime, BoardContext.Current.TimeZoneInfoUser);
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
    /// Returns the format, for guests with the time zone (e.g. " (UTC+02:00)") appended.
    /// </summary>
    /// <param name="dateFormat">The date format.</param>
    /// <param name="userDateTime">The formatted date in the time zone of the user.</param>
    /// <returns>The formatted date, for guests with the time zone.</returns>
    private string ReturnFormat(string dateFormat, DateTime userDateTime)
    {
        if (!BoardContext.Current.IsGuest)
        {
            return dateFormat;
        }

        // the offset of the date itself, so summer and winter time are right
        var offset = BoardContext.Current.TimeZoneInfoUser.GetUtcOffset(userDateTime);

        var sign = offset < TimeSpan.Zero ? "-" : "+";

        var offsetText = offset == TimeSpan.Zero ? string.Empty : $"{sign}{offset:hh\\:mm}";

        // the space is added here, translations would drop a leading space of the text
        return $"{dateFormat} {string.Format(
            CultureInfo.InvariantCulture,
            this.Get<ILocalization>().GetText("TIMEZONES", "NAME_UTC"),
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