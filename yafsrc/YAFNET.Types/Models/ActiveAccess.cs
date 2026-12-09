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
///     A class which represents the ActiveAccess table: the access rights per forum of the active users, copied from <see cref="VAccess"/> so they are not computed on every request.
/// </summary>
[Serializable]
[CompositePrimaryKey(nameof(UserID), nameof(ForumID))]
public class ActiveAccess : IEntity, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [Required]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can delete own posts.
    /// </summary>
    [Required]
    public bool DeleteAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can edit own posts.
    /// </summary>
    public bool EditAccess { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    [Required]
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is an administrator.
    /// </summary>
    [Required]
    public bool IsAdmin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is in a group with moderator privileges.
    /// </summary>
    [Required]
    public bool IsForumModerator { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is a guest.
    /// </summary>
    [Required]
    [Default(typeof(bool), "1")]
    public bool IsGuestX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user moderates a forum (has moderator access somewhere).
    /// </summary>
    [Required]
    public bool IsModerator { get; set; }

    /// <summary>
    /// Gets or sets the time the rows were created.
    /// </summary>
    public DateTime? LastActive { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can moderate the forum.
    /// </summary>
    [Required]
    public bool ModeratorAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can create polls.
    /// </summary>
    [Required]
    public bool PollAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can start new topics.
    /// </summary>
    [Required]
    public bool PostAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can set the priority of topics (sticky, announcement).
    /// </summary>
    [Required]
    public bool PriorityAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can read the forum.
    /// </summary>
    [Required]
    public bool ReadAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can reply to topics.
    /// </summary>
    [Required]
    public bool ReplyAccess { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [Required]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can vote in polls.
    /// </summary>
    [Required]
    public bool VoteAccess { get; set; }
}