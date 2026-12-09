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

/// <summary>
/// The statistics of a board (shown on the admin pages): the numbers of categories, forums, topics, posts and users.
/// </summary>
public class BoardStat
{
    /// <summary>
    /// Gets or sets the number of categories.
    /// </summary>
    /// <value>The number of categories.</value>
    public int Categories { get; set; }

    /// <summary>
    /// Gets or sets the number of posts.
    /// </summary>
    /// <value>The number of posts.</value>
    public int Posts { get; set; }

    /// <summary>
    /// Gets or sets the number of topics.
    /// </summary>
    /// <value>The number of topics.</value>
    public int Topics { get; set; }

    /// <summary>
    /// Gets or sets the number of forums.
    /// </summary>
    /// <value>The number of forums.</value>
    public int Forums { get; set; }

    /// <summary>
    /// Gets or sets the number of users.
    /// </summary>
    /// <value>The number of users.</value>
    public int Users { get; set; }

    /// <summary>
    /// Gets or sets the date the board was started (the join date of its first user).
    /// </summary>
    /// <value>The start date of the board.</value>
    public DateTime BoardStart { get; set; }
}