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
/// The data of the current user that is loaded for each page: the access rights in the current forum
/// (from the active access table) and some data of the user.
/// </summary>
public class PageLoad
{
    /// <summary>
    /// Gets or sets a value indicating whether the list of active users changed (the cached online status is
    /// cleared).
    /// </summary>
    public bool ActiveUpdate { get; set; }

    /// <summary>
    /// Gets or sets the date of the previous visit of the user.
    /// </summary>
    public DateTime? PreviousVisit { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user has moderator access in any forum.
    /// </summary>
    public bool IsModeratorAny { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request comes from a crawler (search engine).
    /// </summary>
    public bool IsCrawler { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can delete own posts in the forum.
    /// </summary>
    public bool DeleteAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can download attachments (a group of the user allows it).
    /// </summary>
    public bool DownloadAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can edit own posts in the forum.
    /// </summary>
    public bool EditAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is an administrator.
    /// </summary>
    public bool IsAdmin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is a moderator of the forum.
    /// </summary>
    public bool IsForumModerator { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is a guest.
    /// </summary>
    public bool IsGuestX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is a moderator.
    /// </summary>
    public bool IsModerator { get; set; }

    /// <summary>
    /// Gets or sets the time of the last activity of the user.
    /// </summary>
    public DateTime? LastActive { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can moderate the forum.
    /// </summary>
    public bool ModeratorAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can create polls in the forum.
    /// </summary>
    public bool PollAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can start topics in the forum.
    /// </summary>
    public bool PostAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can set the priority of topics (sticky, announcement) in the
    /// forum.
    /// </summary>
    public bool PriorityAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can read the forum.
    /// </summary>
    public bool ReadAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can reply in the forum.
    /// </summary>
    public bool ReplyAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can upload attachments (a group of the user allows it).
    /// </summary>
    public bool UploadAccess { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can vote in polls in the forum.
    /// </summary>
    public bool VoteAccess { get; set; }

    /// <summary>
    /// Gets or sets the id of the guest user of the board.
    /// </summary>
    public int GuestUserID { get; set; }

    /// <summary>
    /// Gets or sets the date of the last post of the user.
    /// </summary>
    /// <value>The date of the last post, or <see langword="null"/>.</value>
    public DateTime? LastPosted { get; set; }
}