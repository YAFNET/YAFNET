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
namespace YAF.Core.Helpers;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// The notes of the moderators about users: only the admins and the moderators see and write them.
/// </summary>
public static class UserNoteHelper
{
    /// <summary>
    /// The longest note.
    /// </summary>
    public const int MaxLength = 1000;

    /// <summary>
    /// Gets a value indicating whether the current user sees and writes the notes (an admin or a moderator).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>Whether the user can use the notes.</returns>
    public static bool CanUse(BoardContext context)
    {
        return !context.IsGuest && (context.IsAdmin || context.IsModeratorInAnyForum);
    }

    /// <summary>
    /// Gets a value indicating whether the current user can delete the note: the own note, an admin every note.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="note">The note.</param>
    /// <returns>Whether the note can be deleted.</returns>
    public static bool CanDelete(BoardContext context, UserNote note)
    {
        return CanUse(context) && (context.IsAdmin || note.AuthorID == context.PageUserID);
    }

    /// <summary>
    /// Gets the notes about a user with their authors (null when the author is deleted), the newest first.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The notes.</returns>
    public static async Task<List<(UserNote Note, User Author)>> ListAsync(int userId)
    {
        var notes = await BoardContext.Current.GetRepository<UserNote>().GetAsync(n => n.UserID == userId);

        var authorIds = notes.Select(n => n.AuthorID).Distinct().ToList();

        var authors = authorIds.Count == 0
            ? []
            : (await BoardContext.Current.GetRepository<User>().GetAsync(u => authorIds.Contains(u.ID)))
            .ToDictionary(u => u.ID);

        return [.. notes.OrderByDescending(n => n.Created).ThenByDescending(n => n.ID)
            .Select(n => (n, authors.GetValueOrDefault(n.AuthorID)))];
    }

    /// <summary>
    /// Counts the notes about a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The number of notes.</returns>
    public static int Count(int userId)
    {
        return (int)BoardContext.Current.GetRepository<UserNote>().Count(n => n.UserID == userId);
    }
}
