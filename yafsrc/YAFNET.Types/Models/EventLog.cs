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

using ServiceStack.DataAnnotations;

namespace YAF.Types.Models;

using YAF.Types.Constants;
using YAF.Types.Extensions;

/// <summary>
/// A class which represents the EventLog table: the entries of the event log.
/// </summary>
[Serializable]
public class EventLog : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("EventLogID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the time of the event.
    /// </summary>
    [Required]
    public DateTime EventTime { get; set; }

    /// <summary>
    /// Gets or sets the id of the user the event belongs to.
    /// </summary>
    public int? UserID { get; set; }

    /// <summary>
    /// Gets or sets the board the entry was written on (null: written outside of a board, e.g. by a background
    /// task or at the start of the application; those entries are listed for every board).
    /// </summary>
    public int? BoardID { get; set; }

    /// <summary>
    /// Gets or sets the source of the event (e.g. the class that wrote the entry).
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Source { get; set; }

    /// <summary>
    /// Gets or sets the text of the entry.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the type of the event (an <see cref="EventLogTypes"/> value).
    /// </summary>
    [Required]
    [Default(0)]
    public int Type { get; set; }

    /// <summary>
    /// Gets or sets the trace id of the request that wrote the entry (the reference the error page shows), or
    /// <see langword="null"/> outside of a request.
    /// </summary>
    [StringLength(64)]
    [Index]
    public string TraceId { get; set; }

    /// <summary>
    /// Gets or sets how often the entry was written: the same error (or warning) within an hour is saved once, with
    /// the time, the request details and the trace id of its last occurrence.
    /// </summary>
    [Required]
    [Default(1)]
    public int Occurrences { get; set; } = 1;

    /// <summary>
    /// Gets or sets the time of the first occurrence of a repeated entry (<see cref="EventTime"/> is the last one), or
    /// <see langword="null"/> for an entry that was written once.
    /// </summary>
    public DateTime? FirstEventTime { get; set; }

    /// <summary>
    /// Gets or sets the type of the <see cref="Type"/> column.
    /// </summary>
    [Ignore]
    public EventLogTypes EventType
    {
        get => this.Type.ToEnum<EventLogTypes>();

        set => this.Type = value.ToInt();
    }
}