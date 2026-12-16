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
using System.Threading.Tasks;

using YAF.Types.Constants;
using YAF.Types.Models;

namespace YAF.Types.Interfaces.Services;

/// <summary>
/// The moderation log: what the moderators did with the posts, topics and accounts of the members, and the appeals of
/// the members against it (another moderator decides).
/// </summary>
public interface IModerationLog
{
    /// <summary>
    /// Adds an action of the current user (the moderator) to the log and tells the member about it. An action of a
    /// moderator on the own post or topic is no moderation and is not added.
    /// </summary>
    /// <param name="action">What the moderator did.</param>
    /// <param name="userId">The member the action concerns (the author, the warned or suspended member).</param>
    /// <param name="topic">The topic (its forum and name are saved with the action).</param>
    /// <param name="messageId">The post.</param>
    /// <param name="reason">The reason the moderator gave.</param>
    /// <param name="details">The details: the new forum or topic of a move, the end of a suspension.</param>
    /// <param name="itemId">The item the action created (the warning).</param>
    /// <returns>The new entry, or <c>null</c> when nothing was added.</returns>
    Task<ModerationAction> AddAsync(
        ModerationActionType action,
        int? userId,
        Topic topic = null,
        int? messageId = null,
        string reason = null,
        string details = null,
        int? itemId = null);

    /// <summary>
    /// Gets the entries of the log a user sees, the newest first: an administrator sees all entries of the board,
    /// a moderator the entries of the forums the moderator moderates, every user the entries about the own posts and
    /// account and the entries about posts and topics in the forums the user can read (no warnings and suspensions
    /// of other members).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="userId">The user who reads the log.</param>
    /// <param name="isAdmin">Whether the user is an administrator.</param>
    /// <param name="mine">Only the entries about the user.</param>
    /// <param name="openAppeals">Only the entries with an open appeal.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The entries of the page and the number of all entries.</returns>
    Task<(List<ModerationAction> Actions, long Total)> GetLogAsync(
        int boardId,
        int userId,
        bool isAdmin,
        bool mine,
        bool openAppeals,
        int pageIndex,
        int pageSize);

    /// <summary>
    /// Checks whether the user can appeal against the action: the action concerns the user, it can be appealed, the
    /// user has not appealed yet and the days of the appeal (board setting) have not passed.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="userId">The user.</param>
    /// <returns><c>true</c> if the user can appeal.</returns>
    bool CanAppeal(ModerationAction action, int userId);

    /// <summary>
    /// Saves the appeal of the user against the action.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="userId">The user (the member the action concerns).</param>
    /// <param name="text">Why the decision was wrong.</param>
    /// <returns><c>true</c> if the appeal was saved.</returns>
    Task<bool> AppealAsync(ModerationAction action, int userId, string text);

    /// <summary>
    /// Checks whether the user can decide the open appeal: an administrator, or another moderator of the forum (not
    /// the moderator who made the decision, not the member who appealed; a suspension only administrators).
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="userId">The user.</param>
    /// <param name="isAdmin">Whether the user is an administrator.</param>
    /// <returns><c>true</c> if the user can decide the appeal.</returns>
    Task<bool> CanDecideAsync(ModerationAction action, int userId, bool isAdmin);

    /// <summary>
    /// Decides the open appeal and tells the member. An accepted appeal undoes the action where it can be undone (the
    /// post or the topic is restored, the topic unlocked, the warning removed, the suspension ended).
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="userId">The moderator who decides.</param>
    /// <param name="accept">Accept (<c>true</c>) or reject the appeal.</param>
    /// <param name="answer">The answer to the member.</param>
    /// <returns><c>true</c> if the appeal was decided (it was still open).</returns>
    Task<bool> DecideAsync(ModerationAction action, int userId, bool accept, string answer);
}
