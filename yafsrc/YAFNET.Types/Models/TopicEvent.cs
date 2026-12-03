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

/// <summary>
/// A class which represents the TopicEvent table: the event of a topic (a meeting, a release, ...) with its time and
/// place, shown in the topic and in the calendar.
/// </summary>
[Serializable]
public class TopicEvent : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("TopicEventID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the topic id (a topic has one event).
    /// </summary>
    [References(typeof(Topic))]
    [Required]
    [Index(Unique = true)]
    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the start (UTC; an all-day event: the day at midnight, without time zone).
    /// </summary>
    [Required]
    [Index]
    public DateTime StartDate { get; set; }

    /// <summary>
    /// Gets or sets the optional end (like the start).
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the event takes whole days (no time).
    /// </summary>
    [Required]
    [Default(typeof(bool), "0")]
    public bool AllDay { get; set; }

    /// <summary>
    /// Gets or sets the optional place (an address or a link).
    /// </summary>
    [StringLength(255)]
    public string Location { get; set; }
}
