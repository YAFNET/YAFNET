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

namespace YAF.Core.Extensions;

using System;

/// <summary>
/// Extensions for the <see cref="IDateTimeService"/>.
/// </summary>
public static class IDateTimeServiceExtensions
{
    /// <param name="dateTimeInstance">
    /// The date time service.
    /// </param>
    extension(IDateTimeService dateTimeInstance)
    {
        /// <summary>
        /// Formats a date time value in the format of <paramref name="format"/>.
        /// </summary>
        /// <param name="format">
        /// The format.
        /// </param>
        /// <param name="objectDateTime">
        /// The object date time.
        /// </param>
        /// <returns>
        /// The formatted date time, or <c>[error]</c> if the value is no date time.
        /// </returns>
        public string Format(DateTimeFormat format,
            object objectDateTime)
        {
            ArgumentNullException.ThrowIfNull(dateTimeInstance);
            ArgumentNullException.ThrowIfNull(objectDateTime);

            try
            {
                var dateTime = Convert.ToDateTime(objectDateTime);

                return format switch
                {
                    DateTimeFormat.BothDateShort => dateTimeInstance.FormatDateTimeShort(dateTime),
                    DateTimeFormat.BothTopic => dateTimeInstance.FormatDateTimeTopic(dateTime),
                    DateTimeFormat.DateLong => dateTimeInstance.FormatDateLong(dateTime),
                    DateTimeFormat.DateShort => dateTimeInstance.FormatDateShort(dateTime),
                    DateTimeFormat.Time => dateTimeInstance.FormatTime(dateTime),
                    _ => dateTimeInstance.FormatDateTime(dateTime)
                };
            }
            catch
            {
                // failed convert...
                return "[error]";
            }
        }

        /// <summary>
        /// Formats a date time value (converted with the invariant culture) in the topic format.
        /// </summary>
        /// <param name="objectDateTime">
        /// The object date time.
        /// </param>
        /// <returns>
        /// The formatted date time, or <c>[error]</c> if the value is no date time.
        /// </returns>
        public string FormatDateTimeTopic(object objectDateTime)
        {
            ArgumentNullException.ThrowIfNull(dateTimeInstance);
            ArgumentNullException.ThrowIfNull(objectDateTime);

            try
            {
                var dateTime = Convert.ToDateTime(objectDateTime, CultureInfo.InvariantCulture);
                return dateTimeInstance.FormatDateTimeTopic(dateTime);
            }
            catch
            {
                // failed convert...
                return "[error]";
            }
        }
    }
}