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

namespace YAF.Types.Interfaces.Services;

/// <summary>
/// Formats dates for the current user. The methods that take a point in time expect UTC and convert it into the
/// time zone of the user; the formats are the texts <c>FORMAT_...</c> of the language file, guests get the UTC offset
/// appended.
/// </summary>
public interface IDateTimeService
{
    /// <summary>
    ///   Gets the time zone offset of the current user, including the board setting <c>ServerTimeCorrection</c>.
    /// </summary>
    TimeSpan TimeOffset { get; }

    /// <summary>
    /// Formats a DateTime value into 7. february 2003 (the text <c>FORMAT_DATE_LONG</c>).
    /// </summary>
    /// <param name="dateTime">
    /// The date to be formatted (UTC).
    /// </param>
    /// <returns>
    /// The formatted date.
    /// </returns>
    string FormatDateLong(DateTime dateTime);

    /// <summary>
    /// Formats a calendar date (e.g. a birthday) into 7. february 2003, it is no point in time:
    /// it is not converted into the time zone of the user.
    /// </summary>
    /// <param name="date">
    /// The date to be formatted
    /// </param>
    /// <returns>
    /// The formatted date.
    /// </returns>
    string FormatCalendarDate(DateTime date);

    /// <summary>
    /// Formats a DateTime value into 07.03.2003 (the text <c>FORMAT_DATE_SHORT</c>).
    /// </summary>
    /// <param name="dateTime">
    /// The date Time (UTC).
    /// </param>
    /// <returns>
    /// Short formatted date.
    /// </returns>
    string FormatDateShort(DateTime dateTime);

    /// <summary>
    /// Formats a DateTime value into 07.03.2003 22:32:34 (the text <c>FORMAT_DATE_TIME_LONG</c>).
    /// </summary>
    /// <param name="dateTime">
    /// The date Time (UTC).
    /// </param>
    /// <returns>
    /// The formatted date and time.
    /// </returns>
    string FormatDateTime(DateTime dateTime);

    /// <summary>
    /// Formats a DateTime value into a short date and time (the text <c>FORMAT_DATE_TIME_SHORT</c>).
    /// </summary>
    /// <param name="dateTime">
    /// The date Time (UTC).
    /// </param>
    /// <returns>
    /// The formatted date and time.
    /// </returns>
    string FormatDateTimeShort(DateTime dateTime);

    /// <summary>
    /// Formats a DateTime value into a short date and time, except if
    ///   the date is yesterday or today -- in which case it says that (the texts <c>TodayAt</c> and <c>YesterdayAt</c>).
    /// </summary>
    /// <param name="dateTime">
    /// The Date Time (UTC).
    /// </param>
    /// <returns>
    /// The formatted date and time.
    /// </returns>
    string FormatDateTimeTopic(DateTime dateTime);

    /// <summary>
    /// Formats a DateTime value into 22:32:34 (the text <c>FORMAT_TIME</c>).
    /// </summary>
    /// <param name="dateTime">
    /// The date to be formatted (UTC).
    /// </param>
    /// <returns>
    /// The formatted time.
    /// </returns>
    string FormatTime(DateTime dateTime);

    /// <summary>
    /// Converts a UTC time into the time zone of the current user.
    /// </summary>
    /// <param name="dateTime">The Date Time (UTC).</param>
    /// <returns>The time in the time zone of the user.</returns>
    DateTime GetUserDateTime(DateTime dateTime);

    /// <summary>
    /// Converts a UTC time into the time zone.
    /// </summary>
    /// <param name="dateTime">The Date Time (UTC).</param>
    /// <param name="timeZone">The time zone.</param>
    /// <returns>
    /// The time in the time zone.
    /// </returns>
    DateTime GetUserDateTime(DateTime dateTime, TimeZoneInfo timeZone);
}