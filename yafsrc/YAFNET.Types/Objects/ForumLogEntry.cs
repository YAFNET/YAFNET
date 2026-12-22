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

namespace YAF.Types.Objects;

using System.Collections;
using System.Collections.Generic;

using YAF.Types.Constants;

/// <summary>
/// The structured state of an entry of the logger extensions of the forum (Info, Log, SpamBotDetected, ...): the
/// message with the event log type, the user and the source. The event log of the forum reads these values, the other
/// loggers (console, Application Insights, ...) get them as named values of a structured entry.
/// </summary>
public readonly struct ForumLogEntry : IReadOnlyList<KeyValuePair<string, object>>
{
    /// <summary>
    /// The name of the event log type (an <see cref="EventLogTypes"/> value). An entry of another logger call with a
    /// value of this name is written with this type.
    /// </summary>
    public const string EventTypeKey = "EventLogType";

    /// <summary>
    /// The name of the user id. An entry of another logger call with an <see cref="int"/> value of this name (e.g.
    /// <c>{UserId}</c> in the message of a <c>[LoggerMessage]</c>) is written with this user.
    /// </summary>
    public const string UserIdKey = "UserId";

    /// <summary>
    /// The name of the source. An entry of another logger call with a text value of this name is written with this
    /// source (instead of the category of the logger).
    /// </summary>
    public const string SourceKey = "Source";

    /// <summary>
    /// The name of the message.
    /// </summary>
    public const string MessageKey = "Message";

    /// <summary>
    /// The name of the message template of a structured entry.
    /// </summary>
    private const string OriginalFormatKey = "{OriginalFormat}";

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumLogEntry"/> struct.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="eventType">The event log type.</param>
    /// <param name="userId">The user id, or <see langword="null"/>.</param>
    /// <param name="source">The source, or <see langword="null"/> for the category of the logger.</param>
    public ForumLogEntry(string message, EventLogTypes eventType, int? userId = null, string source = null)
    {
        this.Message = message;
        this.EventType = eventType;
        this.UserId = userId;
        this.Source = source;
    }

    /// <summary>
    /// Gets the message.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Gets the event log type.
    /// </summary>
    public EventLogTypes EventType { get; }

    /// <summary>
    /// Gets the user id, or <see langword="null"/>.
    /// </summary>
    public int? UserId { get; }

    /// <summary>
    /// Gets the source, or <see langword="null"/> for the category of the logger.
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// Gets the number of the named values.
    /// </summary>
    public int Count => 5;

    /// <summary>
    /// Gets the named value at the index.
    /// </summary>
    /// <param name="index">The index.</param>
    /// <returns>The name and the value.</returns>
    public KeyValuePair<string, object> this[int index] =>
        index switch
        {
            0 => new KeyValuePair<string, object>(MessageKey, this.Message),
            1 => new KeyValuePair<string, object>(EventTypeKey, this.EventType),
            2 => new KeyValuePair<string, object>(UserIdKey, this.UserId),
            3 => new KeyValuePair<string, object>(SourceKey, this.Source),
            4 => new KeyValuePair<string, object>(OriginalFormatKey, "{Message}"),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

    /// <summary>
    /// The formatter of the logger calls: the message.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="exception">The exception (not part of the message).</param>
    /// <returns>The message.</returns>
    public static string Format(ForumLogEntry entry, Exception exception)
    {
        return entry.Message;
    }

    /// <summary>
    /// Returns an enumerator of the named values.
    /// </summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
    {
        for (var i = 0; i < this.Count; i++)
        {
            yield return this[i];
        }
    }

    /// <summary>
    /// Returns an enumerator of the named values.
    /// </summary>
    /// <returns>The enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }

    /// <summary>
    /// Returns the message.
    /// </summary>
    /// <returns>The message.</returns>
    public override string ToString()
    {
        return this.Message;
    }
}
