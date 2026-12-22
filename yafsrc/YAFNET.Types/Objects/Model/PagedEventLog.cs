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

namespace YAF.Types.Objects.Model;

/// <summary>
/// An entry of the event log, as it is listed on the event log page (with the user and the total number of rows).
/// </summary>
public class PagedEventLog
{
   /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the time of the event.
    /// </summary>
    public DateTime EventTime { get; set; }

    /// <summary>
    /// Gets or sets the source of the event (e.g. the class that logged it).
    /// </summary>
    public string Source { get; set; }

    /// <summary>
    /// Gets or sets the description of the event.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the type of the event (see <see cref="YAF.Types.Constants.EventLogTypes"/>).
    /// </summary>
    public int Type { get; set; }

    /// <summary>
    /// Gets or sets the name of the user.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user.
    /// </summary>
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the date until the user is suspended, or <see langword="null"/>.
    /// </summary>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the user style.
    /// </summary>
    public string UserStyle { get; set; }

    /// <summary>
    /// Gets or sets the flags of the user (see <see cref="YAF.Types.Flags.UserFlags"/>).
    /// </summary>
    /// <value>The flags.</value>
    public int Flags { get; set; }

    /// <summary>
    /// Gets the user flags.
    /// </summary>
    /// <value>The user flags.</value>
    public UserFlags UserFlags {
        get => new(this.Flags);
    }

    /// <summary>
    /// Gets or sets the trace id of the request that wrote the entry, or <see langword="null"/>.
    /// </summary>
    public string TraceId { get; set; }

    /// <summary>
    /// Gets or sets how often the entry was written (the same error within an hour is saved once).
    /// </summary>
    public int Occurrences { get; set; }

    /// <summary>
    /// Gets or sets the time of the first occurrence of a repeated entry, or <see langword="null"/>.
    /// </summary>
    public DateTime? FirstEventTime { get; set; }

    /// <summary>
    /// Gets or sets the total number of rows of the list (for the paging).
    /// </summary>
    public int TotalRows { get; set; }
}