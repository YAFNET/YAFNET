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
/// The canned replies: answers the admins and the moderators use often, shared by all of them.
/// </summary>
public static class CannedReplyHelper
{
    /// <summary>
    /// The most canned replies of a board.
    /// </summary>
    public const int MaxCount = 100;

    /// <summary>
    /// Gets a value indicating whether the current user uses the canned replies (an admin or a moderator).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>Whether the user can use them.</returns>
    public static bool CanUse(BoardContext context)
    {
        return UserNoteHelper.CanUse(context);
    }

    /// <summary>
    /// Gets the canned replies of the board, by title.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>The canned replies.</returns>
    public static async Task<List<CannedReply>> ListAsync(int boardId)
    {
        var list = await BoardContext.Current.GetRepository<CannedReply>().GetAsync(c => c.BoardID == boardId);

        return [.. list.OrderBy(c => c.Title, System.StringComparer.CurrentCultureIgnoreCase)];
    }
}
