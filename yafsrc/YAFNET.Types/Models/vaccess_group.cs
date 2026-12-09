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
///     A class which represents the vaccess_group view: the access rights the users have in the forums through their groups. A value that is not <c>0</c> grants the right.
/// </summary>
[Serializable]
[Alias("vaccess_group")]
public class VaccessGroup : IEntity, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the user identifier.
    /// </summary>
    /// <value>The user identifier.</value>
    [Required]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the forum identifier.
    /// </summary>
    /// <value>The forum identifier.</value>
    [Required]
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the access mask identifier.
    /// </summary>
    /// <value>The access mask identifier.</value>
    [Required]
    public int AccessMaskID { get; set; }

    /// <summary>
    /// Gets or sets the group identifier.
    /// </summary>
    /// <value>The group identifier.</value>
    [Required]
    public int GroupID { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can read the forum.
    /// </summary>
    /// <value>The read access bit.</value>
    public int? ReadAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can start new topics.
    /// </summary>
    /// <value>The post access bit.</value>
    public int? PostAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can post replies.
    /// </summary>
    /// <value>The reply access bit.</value>
    public int? ReplyAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can set the priority of topics (sticky, announcement).
    /// </summary>
    /// <value>The priority access bit.</value>
    public int? PriorityAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can create polls.
    /// </summary>
    /// <value>The poll access bit.</value>
    public int? PollAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can vote in polls.
    /// </summary>
    /// <value>The vote access bit.</value>
    public int? VoteAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can moderate the forum.
    /// </summary>
    /// <value>The moderator access bit.</value>
    public int? ModeratorAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can edit own posts.
    /// </summary>
    /// <value>The edit access bit.</value>
    public int? EditAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the user can delete own posts.
    /// </summary>
    /// <value>The delete access bit.</value>
    public int? DeleteAccess { get; set; }

    /// <summary>
    /// Gets or sets a value that is not <c>0</c> when the access comes from an admin group.
    /// </summary>
    /// <value>The admin group bit.</value>
    public int? AdminGroup { get; set; }
}