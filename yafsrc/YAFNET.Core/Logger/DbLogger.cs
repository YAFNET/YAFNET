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

using Microsoft.AspNetCore.Diagnostics;

namespace YAF.Core.Logger;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Logging;

using YAF.Configuration;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Types.Constants;
using YAF.Types.Extensions;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Objects;

using EventLog = YAF.Types.Models.EventLog;

/// <summary>
///     The logger that writes the entries of the forum into the event log table (Admin &gt; Event Log).
/// </summary>
public class DbLogger : ILogger, IHaveServiceLocator
{
#if DEBUG
    /// <summary>
    ///     A value indicating whether this is a debug build (then the debug and trace entries are enabled).
    /// </summary>
    private const bool IsDebug = true;
#else
        private const bool IsDebug = false;

#endif
    /// <summary>
    /// The options of the description json: the texts are not escaped (as before with Newtonsoft.Json), the
    /// event log pages html encode them.
    /// </summary>
    private static readonly JsonSerializerOptions DescriptionJsonOptions = new() { Encoder = MinimalJsonEncoder.Instance };

    /// <summary>
    /// Instance of <see cref="DbLoggerProvider" />.
    /// </summary>
    private readonly DbLoggerProvider provider;

    /// <summary>
    ///     The enabled state of each event log type, created on first use.
    /// </summary>
    private Dictionary<EventLogTypes, bool> eventLogTypeLookup;

    /// <summary>
    /// Initializes a new instance of the <see cref="DbLogger"/> class.
    /// </summary>
    /// <param name="loggerProvider">The database logger provider.</param>
    /// <param name="type">The category name of the logger, the default source of the entries.</param>
    public DbLogger(DbLoggerProvider loggerProvider, string type)
    {
        this.provider = loggerProvider;
        this.Type = type;
    }

    /// <summary>
    /// Gets the event log repository.
    /// </summary>
    /// <value>
    /// The event log repository.
    /// </value>
    public IRepository<EventLog> EventLogRepository => this.GetRepository<EventLog>();

    /// <summary>
    /// Gets the service locator of the current board context.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    ///     Gets or sets the category name of the logger, the default source of the entries.
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// Gets a value indicating whether the category of the logger is a class of the forum (the <c>YAF</c> namespace).
    /// </summary>
    public bool IsForumCategory => this.Type?.StartsWith("YAF.", StringComparison.Ordinal) == true;

    /// <summary>
    /// Determines whether entries of an event log type are written. All types are enabled except debug and
    /// trace, which are only enabled in debug builds.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>
    /// <see langword="true"/> if entries of the type are written.
    /// </returns>
    public bool IsLogTypeEnabled(EventLogTypes type)
    {
        if (this.eventLogTypeLookup == null)
        {
            // create it...
            this.InitLookup();
        }

        return this.eventLogTypeLookup.ContainsKey(type) && this.eventLogTypeLookup[type];
    }

    /// <summary>
    /// Begins a logical operation scope.
    /// </summary>
    /// <typeparam name="TState">The type of the state to begin scope for.</typeparam>
    /// <param name="state">The identifier for the scope.</param>
    /// <returns>An <see cref="T:System.IDisposable" /> that ends the logical operation scope on dispose.</returns>
    public IDisposable BeginScope<TState>(TState state)
    {
        return this.provider.ScopeProvider.Push(state);
    }

    /// <summary>
    /// Determines whether entries of a log level are logged (all levels except <see cref="LogLevel.None"/>).
    /// </summary>
    /// <param name="logLevel">Level to be checked.</param>
    /// <returns><c>true</c> if enabled.</returns>
    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel != LogLevel.None;
    }

    /// <summary>
    /// Writes a log entry into the event log: the entries of the logger extensions and <c>[LoggerMessage]</c> methods
    /// of the forum (the categories in the <c>YAF</c> namespace) and every entry with an event log type
    /// (<see cref="ForumLogEntry.EventTypeKey"/>). The entries of the framework and other libraries (e.g.
    /// <c>Microsoft.AspNetCore</c>) are only written by the other loggers.
    /// </summary>
    /// <typeparam name="TState">The type of the object to be written.</typeparam>
    /// <param name="logLevel">Entry will be written on this level.</param>
    /// <param name="eventId">Id of the event.</param>
    /// <param name="state">The entry to be written. Can be also an object.</param>
    /// <param name="exception">The exception related to this entry.</param>
    /// <param name="formatter">Function to create a <see cref="T:System.String" /> message of the <paramref name="state" /> and <paramref name="exception" />.</param>
    /// <remarks>
    /// The event log type, user and source are read from the named values of the entry
    /// (<see cref="ForumLogEntry.EventTypeKey"/>, <see cref="ForumLogEntry.UserIdKey"/> and
    /// <see cref="ForumLogEntry.SourceKey"/>); without a type the log level gives it.
    /// </remarks>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        if (!this.IsEnabled(logLevel))
        {
            // Don't log the entry if it's not enabled.
            return;
        }

        EventLogTypes? eventType = null;
        int? userId = null;
        string source = null;

        if (state is IEnumerable<KeyValuePair<string, object>> values)
        {
            foreach (var (key, value) in values)
            {
                switch (key)
                {
                    case ForumLogEntry.EventTypeKey when value is EventLogTypes type:
                        eventType = type;
                        break;
                    case ForumLogEntry.UserIdKey when value is int id:
                        userId = id;
                        break;
                    case ForumLogEntry.SourceKey when value is string text:
                        source = text;
                        break;
                }
            }
        }

        if (eventType is null && !this.IsForumCategory)
        {
            return;
        }

        try
        {
            // line breaks would start a new line in a log file: an entry could fake another one
            var message = (formatter(state, exception) ?? string.Empty).Replace('\n', '_').Replace('\r', '_');

            this.WriteLog(message, eventType ?? ToEventLogType(logLevel), userId, source, exception);
        }
        catch (Exception ex)
        {
            // a logger must not fail the request: without the database (e.g. the server is not
            // reachable) the entry is only written by the other loggers
            Debug.WriteLine($"The event log entry could not be written: {ex.Message}", nameof(DbLogger));
        }
    }

    /// <summary>
    /// Gets the event log type of an entry without one by its log level.
    /// </summary>
    /// <param name="logLevel">The log level.</param>
    /// <returns>The event log type.</returns>
    public static EventLogTypes ToEventLogType(LogLevel logLevel)
    {
        return logLevel switch
        {
            LogLevel.Critical or LogLevel.Error => EventLogTypes.Error,
            LogLevel.Warning => EventLogTypes.Warning,
            LogLevel.Debug => EventLogTypes.Debug,
            LogLevel.Trace => EventLogTypes.Trace,
            _ => EventLogTypes.Information
        };
    }

    /// <summary>
    /// Writes an entry into the event log, with the IP address, URL and user agent of the current request. Debug entries
    /// are only written to the debug output; information, warning and error entries only if the board settings
    /// log them.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="eventType">
    /// The event type.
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
    public void WriteLog(
        string message,
        EventLogTypes eventType = EventLogTypes.Error,
        int? userId = null,
        string source = null,
        Exception exception = null)
    {
        if (!this.IsLogTypeEnabled(eventType))
        {
            return;
        }

        var url = string.Empty;
        var userIp = string.Empty;
        var userAgent = string.Empty;
        var httpContext = this.Get<IHttpContextAccessor>().HttpContext;

        // the board of the request (an entry without a board, e.g. of a background task, is listed for every board)
        int? boardId = null;

        if (httpContext is not null)
        {
            try
            {
                boardId = this.Get<ControlSettings>().BoardID;
            }
            catch (Exception)
            {
                boardId = null;
            }
        }

        if (httpContext is not null)
        {
            try
            {
                userIp = httpContext.Request.GetUserRealIPAddress();
            }
            catch (Exception)
            {
                userIp = string.Empty;
            }

            var exceptionHandlerPathFeature =
                httpContext.Features.Get<IExceptionHandlerPathFeature>();

            if (exceptionHandlerPathFeature is not null)
            {
                url = HtmlTagHelper.StripHtml(
                    $"{httpContext.Request.Host}{exceptionHandlerPathFeature.Path}{httpContext.Request.QueryString}");

                source = exceptionHandlerPathFeature.Path;
            }
            else
            {
                url = HtmlTagHelper.StripHtml(
                    httpContext.Request.GetDisplayUrl());
            }

            userAgent = httpContext.Request.Headers.UserAgent.ToString();
        }

        // all values are written, missing ones as null (Admin > Event Log and Spam Log read them); the stack trace
        // is the whole text of the exception, with the inner exceptions (often the real cause, e.g. the SQL error)
        var values = new JsonObject
                         {
                             ["Message"] = message,
                             ["UserIP"] = userIp,
                             ["Url"] = url,
                             ["UserAgent"] = userAgent,
                             ["ExceptionMessage"] = exception?.Message,
                             ["ExceptionStackTrace"] = exception?.ToString(),
                             ["ExceptionSource"] = exception?.Source
                         };

        var formattedDescription = values.ToJsonString(DescriptionJsonOptions);

        if (source.IsNotSet())
        {
            source = this.Type.IsSet() ? this.Type : string.Empty;
        }

        if (source.IsSet() && source!.Length > 50)
        {
            source = source.Truncate(47);
        }

        switch (eventType)
        {
            case EventLogTypes.Debug:
                Debug.WriteLine(formattedDescription, source);
                break;
            case EventLogTypes.Information:
                if (this.Get<BoardSettings>().LogInformation)
                {
                    this.EventLogRepository.Insert(
                        new EventLog
                            {
                                EventType = eventType,
                                UserID = userId,
                                BoardID = boardId,
                                Description = formattedDescription,
                                Source = source,
                                EventTime = DateTime.UtcNow
                            });
                }

                break;
            case EventLogTypes.Warning:
                if (this.Get<BoardSettings>().LogWarning)
                {
                    this.EventLogRepository.Insert(
                        new EventLog
                            {
                                EventType = eventType,
                                UserID = userId,
                                BoardID = boardId,
                                Description = formattedDescription,
                                Source = source,
                                EventTime = DateTime.UtcNow
                            });
                }

                break;
            case EventLogTypes.Error:
                if (this.Get<BoardSettings>().LogError)
                {
                    this.EventLogRepository.Insert(
                        new EventLog
                            {
                                EventType = eventType,
                                UserID = userId,
                                BoardID = boardId,
                                Description = formattedDescription,
                                Source = source,
                                EventTime = DateTime.UtcNow
                            });
                }

                break;
            default:
                {
                    var log = new EventLog
                                  {
                                      EventType = eventType,
                                      UserID = userId,
                                      BoardID = boardId,
                                      Description = formattedDescription,
                                      Source = source,
                                      EventTime = DateTime.UtcNow
                                  };

                    this.EventLogRepository.Insert(log);
                }

                break;
        }
    }

    /// <summary>
    /// Creates the lookup of the enabled event log types.
    /// </summary>
    private void InitLookup()
    {
        if (this.eventLogTypeLookup != null)
        {
            return;
        }

        var logTypes = EnumHelper.EnumToList<EventLogTypes>().ToDictionary(t => t, _ => true);

        new[] { EventLogTypes.Debug, EventLogTypes.Trace }.ForEach(
            debugTypes => logTypes.AddOrUpdate(debugTypes, IsDebug));

        this.eventLogTypeLookup = logTypes;
    }
}