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

using System.Collections.Generic;

namespace YAF.Types.Objects;

/// <summary>
/// The statistics of the users and posts of a board, shown as charts.
/// </summary>
public class UserStats
{
    /// <summary>
    /// Gets or sets the user browser stats.
    /// </summary>
    /// <value>The browsers.</value>
    public IEnumerable<StatsData> Browsers { get; set; } = [];

    /// <summary>
    /// Gets or sets the user platform stats.
    /// </summary>
    /// <value>The platform.</value>
    public IEnumerable<StatsData> Platforms { get; set; } = [];

    /// <summary>
    /// Gets or sets the user country stats.
    /// </summary>
    /// <value>The countries.</value>
    public IEnumerable<StatsData> Countries { get; set; } = [];

    /// <summary>
    /// Gets or sets the new user registrations by month.
    /// </summary>
    /// <value>The new user registrations.</value>
    public IEnumerable<StatsData> Registrations { get; set; }

    /// <summary>
    /// Gets or sets the posts of the last 30 days (by day).
    /// </summary>
    public IEnumerable<StatsData> Posts { get; set; } = [];

    /// <summary>
    /// Gets or sets the new topics of the last 30 days (by day).
    /// </summary>
    public IEnumerable<StatsData> Topics { get; set; } = [];

    /// <summary>
    /// Gets or sets the forums with the most posts of the last 30 days.
    /// </summary>
    public IEnumerable<StatsData> TopForums { get; set; } = [];
}