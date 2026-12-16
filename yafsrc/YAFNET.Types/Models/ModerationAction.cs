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
/// A class which represents the ModerationAction table: an entry of the moderation log, what a moderator did with a
/// post, a topic or the account of a member, and the appeal of the member against it.
/// </summary>
[Serializable]
public class ModerationAction : IEntity, IHaveID, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("ModerationActionID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    [Index]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets what the moderator did (<see cref="Constants.ModerationActionType"/>).
    /// </summary>
    [Required]
    public int Action { get; set; }

    /// <summary>
    /// Gets or sets the id of the moderator (no reference: the entry stays when the moderator is deleted).
    /// </summary>
    [Required]
    public int ModeratorID { get; set; }

    /// <summary>
    /// Gets or sets the id of the member the action concerns: the author of the post or the topic, the warned or
    /// suspended member.
    /// </summary>
    [Index]
    public int? UserID { get; set; }

    /// <summary>
    /// Gets or sets the forum of the topic or the post (at the time of the action, for a move the old forum).
    /// </summary>
    public int? ForumID { get; set; }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    public int? TopicID { get; set; }

    /// <summary>
    /// Gets or sets the message id.
    /// </summary>
    public int? MessageID { get; set; }

    /// <summary>
    /// Gets or sets the id of the item the action created, e.g. the warning.
    /// </summary>
    public int? ItemID { get; set; }

    /// <summary>
    /// Gets or sets the name of the topic at the time of the action (the topic can be deleted or renamed later).
    /// </summary>
    [StringLength(255)]
    public string Subject { get; set; }

    /// <summary>
    /// Gets or sets the reason the moderator gave.
    /// </summary>
    [StringLength(255)]
    public string Reason { get; set; }

    /// <summary>
    /// Gets or sets details of the action: the new forum or topic of a move, the end of a suspension.
    /// </summary>
    [StringLength(255)]
    public string Details { get; set; }

    /// <summary>
    /// Gets or sets the time of the action.
    /// </summary>
    [Required]
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the state of the appeal of the member (<see cref="Constants.AppealStatus"/>).
    /// </summary>
    [Required]
    [Default(0)]
    public int AppealStatus { get; set; }

    /// <summary>
    /// Gets or sets the text of the appeal.
    /// </summary>
    [StringLength(1000)]
    public string AppealText { get; set; }

    /// <summary>
    /// Gets or sets the time of the appeal.
    /// </summary>
    public DateTime? Appealed { get; set; }

    /// <summary>
    /// Gets or sets the id of the moderator who decided the appeal.
    /// </summary>
    public int? DecidedBy { get; set; }

    /// <summary>
    /// Gets or sets the time of the decision.
    /// </summary>
    public DateTime? Decided { get; set; }

    /// <summary>
    /// Gets or sets the answer of the moderator who decided the appeal.
    /// </summary>
    [StringLength(1000)]
    public string Answer { get; set; }
}
