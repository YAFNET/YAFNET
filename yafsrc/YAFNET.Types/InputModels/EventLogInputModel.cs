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

namespace YAF.Types.InputModels;

/// <summary>
/// The filter of the Admin &gt; Event Log page.
/// </summary>
public class EventLogInputModel
{
    /// <summary>
    /// Gets or sets the first day of the entries that are shown (a date field value).
    /// </summary>
    public string SinceDate { get; set; }

    /// <summary>
    /// Gets or sets the last day of the entries that are shown (a date field value).
    /// </summary>
    public string ToDate { get; set; }

    /// <summary>
    /// Gets or sets the type of the entries that are shown (an <see cref="YAF.Types.Constants.EventLogTypes"/> value, <c>-1</c>: all types).
    /// </summary>
    public int Type { get; set; } = -1;

    /// <summary>
    /// Gets or sets the trace id of the request whose entries are shown (the reference of the error page), or
    /// <see langword="null"/> for all entries.
    /// </summary>
    public string TraceId { get; set; }
}