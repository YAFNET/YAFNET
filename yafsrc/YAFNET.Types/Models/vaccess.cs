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
///     A class which represents the vaccess view: the access rights of each user in each forum, combined from the groups and the user access (<see cref="VAccessFull"/>). A value that is not <c>0</c> grants the right.
/// </summary>
[Serializable]
[Alias("vaccess")]
public class VAccess : IEntity
{
    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [Required]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user is in an admin group.
    /// </summary>
    public int? IsAdmin { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user is in a group with moderator privileges.
    /// </summary>
    public int? IsForumModerator { get; set; }

    /// <summary>
    /// Gets or sets the number of the access masks with moderator access of the groups of the user (not <c>0</c>: the user moderates a forum).
    /// </summary>
    public int? IsModerator { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can read the forum.
    /// </summary>
    public int? ReadAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can start new topics.
    /// </summary>
    public int? PostAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can post replies.
    /// </summary>
    public int? ReplyAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can set the priority of topics (sticky, announcement).
    /// </summary>
    public int? PriorityAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can create polls.
    /// </summary>
    public int? PollAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can vote in polls.
    /// </summary>
    public int? VoteAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can moderate the forum.
    /// </summary>
    public int? ModeratorAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can edit own posts.
    /// </summary>
    public int? EditAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can delete own posts.
    /// </summary>
    public int? DeleteAccess { get; set; }
}