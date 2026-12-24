/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Types.Constants;

/// <summary>
/// What a moderator did (<see cref="YAF.Types.Models.ModerationAction.Action"/>): the entries of the moderation log.
/// </summary>
public enum ModerationActionType
{
    /// <summary>
    /// A post of the member was deleted.
    /// </summary>
    DeletePost = 1,

    /// <summary>
    /// A deleted post of the member was restored.
    /// </summary>
    RestorePost = 2,

    /// <summary>
    /// A topic of the member was deleted.
    /// </summary>
    DeleteTopic = 3,

    /// <summary>
    /// A topic of the member was locked (no new replies).
    /// </summary>
    LockTopic = 4,

    /// <summary>
    /// A topic of the member was unlocked.
    /// </summary>
    UnlockTopic = 5,

    /// <summary>
    /// A topic of the member was moved to another forum (<see cref="YAF.Types.Models.ModerationAction.Details"/>:
    /// the new forum).
    /// </summary>
    MoveTopic = 6,

    /// <summary>
    /// A post of the member was moved to another topic (Details: the new topic).
    /// </summary>
    MovePost = 7,

    /// <summary>
    /// A topic of the member was merged into another topic (Details: the other topic).
    /// </summary>
    MergeTopic = 8,

    /// <summary>
    /// Posts were split from a topic of the member into another topic (Details: the other topic).
    /// </summary>
    SplitTopic = 9,

    /// <summary>
    /// A post of the member was edited by a moderator.
    /// </summary>
    EditPost = 10,

    /// <summary>
    /// The member was warned for a post (<see cref="YAF.Types.Models.ModerationAction.ItemID"/>: the warning).
    /// </summary>
    Warn = 11,

    /// <summary>
    /// The member was suspended (Details: the end of the suspension).
    /// </summary>
    Suspend = 12,

    /// <summary>
    /// The suspension of the member was ended.
    /// </summary>
    Unsuspend = 13,

    /// <summary>
    /// The title or the options of a topic of the member were edited by a moderator.
    /// </summary>
    EditTopic = 14
}
