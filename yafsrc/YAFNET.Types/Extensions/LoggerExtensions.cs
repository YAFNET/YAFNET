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

#pragma warning disable CA2254
namespace YAF.Types.Extensions;

using Microsoft.Extensions.Logging;

using YAF.Types.Constants;
using YAF.Types.Models;

/// <summary>
///     Extension methods to write entries of the forum event log. The event log type, user and source are passed
///     to the logger as an <see cref="EventLog"/> scope; line breaks in the messages are replaced by underscores
///     (except in <c>Warn</c>).
/// </summary>
public static class LoggerExtensions
{
    /// <param name="logger">
    /// The logger.
    /// </param>
    extension(ILogger logger)
    {
        /// <summary>
        /// Writes a debug entry (<see cref="EventLogTypes.Debug"/>).
        /// </summary>
        /// <param name="message">
        /// The message.
        /// </param>
        public void Debug(string message)
        {
            var logEntry = new EventLog { Type = EventLogTypes.Debug.ToInt() };

            message = message.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(LogLevel.Debug, message);
            }
        }

        /// <summary>
        /// Writes an error entry (<see cref="EventLogTypes.Error"/>) with the exception.
        /// </summary>
        /// <param name="ex">
        /// The exception.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        public void Error(Exception ex, string message)
        {
            var logEntry = new EventLog { Type = EventLogTypes.Error.ToInt(), Description = ex.ToString(), Exception = ex };

            message = message.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(LogLevel.Error, ex, message);
            }
        }

        /// <summary>
        /// Writes an information entry (<see cref="EventLogTypes.Information"/>).
        /// </summary>
        /// <param name="message">
        /// The message.
        /// </param>
        public void Info(string message)
        {
            var logEntry = new EventLog { Type = EventLogTypes.Information.ToInt() };

            message = message.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(LogLevel.Information, message);
            }
        }

        /// <summary>
        /// Writes a <see cref="EventLogTypes.UserDeleted"/> entry.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        public void UserDeleted(int? userId, string description)
        {
            var logEntry = new EventLog
            {
                Type = EventLogTypes.UserDeleted.ToInt(), Source = "User Deleted", UserID = userId
            };

            description = description.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(LogLevel.Information, description);
            }
        }

        /// <summary>
        /// Writes a <see cref="EventLogTypes.SpamMessageDetected"/> entry.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        public void SpamMessageDetected(int? userId,
            string description)
        {
            var logEntry = new EventLog
            {
                Type = EventLogTypes.SpamMessageDetected.ToInt(),
                Source = "Spam Message Detected",
                UserID = userId
            };

            description = description.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(LogLevel.Information, description);
            }
        }

        /// <summary>
        /// Writes a <see cref="EventLogTypes.SpamBotDetected"/> entry.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        public void SpamBotDetected(int? userId,
            string description)
        {
            var logEntry = new EventLog
            {
                Type = EventLogTypes.SpamBotDetected.ToInt(), Source = "Bot Detected", UserID = userId
            };

            description = description.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(LogLevel.Information, description);
            }
        }

        /// <summary>
        /// Writes an event log entry of the given type.
        /// </summary>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="eventType">
        /// The event log type, <see cref="EventLogTypes.Error"/> by default.
        /// </param>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="source">
        /// The source.
        /// </param>
        /// <param name="exception">
        /// The exception.
        /// </param>
        public void Log(string message,
            EventLogTypes eventType = EventLogTypes.Error,
            int? userId = null,
            string source = null,
            Exception exception = null)
        {
            var logEntry = new EventLog
            {
                Type = eventType.ToInt(), Source = source, UserID = userId, Exception = exception
            };

            message = message.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(eventType.ToLogLevel(), exception, message);
            }
        }

        /// <summary>
        /// Writes an event log entry of the given type.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="source">
        /// The source: a <see cref="Type"/> (its full name is logged) or any other object (its text is logged); <c>unknown</c> if <see langword="null"/>.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        /// <param name="eventType">
        /// The event log type, <see cref="EventLogTypes.Error"/> by default.
        /// </param>
        public void Log(int? userId,
            object source,
            string description,
            EventLogTypes eventType = EventLogTypes.Error)
        {
            var sourceDescription = "unknown";

            if (source is Type type)
            {
                sourceDescription = type.FullName;
            }
            else if (source is not null)
            {
                sourceDescription = source.ToString();
            }

            var logEntry = new EventLog { Type = eventType.ToInt(), Source = sourceDescription, UserID = userId };

            description = description.Replace('\n', '_').Replace('\r', '_');

            using (logger.BeginScope(logEntry))
            {
                logger.Log(eventType.ToLogLevel(), description);
            }
        }

        /// <summary>
        /// Writes a warning entry (<see cref="EventLogTypes.Warning"/>) with a message built by <see cref="string.Format(string, object[])"/>.
        /// </summary>
        /// <param name="format">
        /// The composite format string.
        /// </param>
        /// <param name="args">
        /// The values for the format string.
        /// </param>
        public void Warn(string format, params object[] args)
        {
            var logEntry = new EventLog { Type = EventLogTypes.Warning.ToInt() };
            var message = string.Format(format, args);

            using (logger.BeginScope(logEntry))
            {
                logger.Log(LogLevel.Warning, message);
            }
        }
    }

    /// <param name="eventType">
    /// The event log type.
    /// </param>
    extension(EventLogTypes eventType)
    {
        /// <summary>
        /// Gets the log level an entry of the event log type is passed to the loggers with (the other loggers of
        /// ASP.NET Core, e.g. the console or the Windows event log, filter by it): errors as
        /// <see cref="LogLevel.Error"/>, warnings as <see cref="LogLevel.Warning"/>, debug and trace entries as
        /// <see cref="LogLevel.Debug"/> and <see cref="LogLevel.Trace"/>, all other events (e.g. a failed login, a
        /// banned IP address or a suspended user) as <see cref="LogLevel.Information"/>.
        /// </summary>
        /// <returns>
        /// The log level.
        /// </returns>
        public LogLevel ToLogLevel()
        {
            return eventType switch
            {
                EventLogTypes.Error or EventLogTypes.SqlError => LogLevel.Error,
                EventLogTypes.Warning => LogLevel.Warning,
                EventLogTypes.Debug => LogLevel.Debug,
                EventLogTypes.Trace => LogLevel.Trace,
                _ => LogLevel.Information
            };
        }
    }
}