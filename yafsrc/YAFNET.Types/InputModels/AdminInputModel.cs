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
/// The data of the admin start page (Admin &gt; Dashboard): the statistics of the board and the list of the unverified users.
/// </summary>
public class AdminInputModel
{
    /// <summary>
    /// Gets or sets the size of the database, formatted for display (or an error text).
    /// </summary>
    public string DBSize { get; set; }

    /// <summary>
    /// Gets or sets the age in days from which on the unapproved users are deleted by "delete all".
    /// </summary>
    public int DaysOld { get; set; } = 14;

    /// <summary>
    /// Gets or sets the number of categories of the board.
    /// </summary>
    public int NumCategories { get; set; }

    /// <summary>
    /// Gets or sets the number of forums of the board.
    /// </summary>
    public int NumForums { get; set; }

    /// <summary>
    /// Gets or sets the number of topics of the board, formatted for display.
    /// </summary>
    public string NumTopics { get; set; }

    /// <summary>
    /// Gets or sets the number of posts of the board, formatted for display.
    /// </summary>
    public string NumPosts { get; set; }

    /// <summary>
    /// Gets or sets the number of users of the board, formatted for display.
    /// </summary>
    public string NumUsers { get; set; }

    /// <summary>
    /// Gets or sets when the board was started, formatted for display.
    /// </summary>
    public string BoardStart { get; set; }

    /// <summary>
    /// Gets or sets when the board was started.
    /// </summary>
    public DateTime BoardStartAgo { get; set; }

    /// <summary>
    /// Gets or sets the average number of posts per day, formatted for display.
    /// </summary>
    public string DayPosts { get; set; }

    /// <summary>
    /// Gets or sets the average number of topics per day, formatted for display.
    /// </summary>
    public string DayTopics { get; set; }

    /// <summary>
    /// Gets or sets the average number of new users per day, formatted for display.
    /// </summary>
    public string DayUsers { get; set; }

    /// <summary>
    /// Gets or sets the page size of the list of the unverified users.
    /// </summary>
    public int UnverifiedPageSize { get; set; }

    /// <summary>
    /// Gets or sets the number of unverified users.
    /// </summary>
    public int UnverifiedCount { get; set; }
}