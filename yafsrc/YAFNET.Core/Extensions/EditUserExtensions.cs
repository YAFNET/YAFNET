/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Core.Extensions;

using System;
using System.Threading.Tasks;

using YAF.Core.BasePages;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// The user of the editor (Admin &gt; Edit User) for its tabs.
/// </summary>
public static class EditUserExtensions
{
    /// <summary>
    /// Gets the edited user with the checks of the editor: the user id is sent by the client, and the tabs are saved on their
    /// own (the editor kept the user in the cache, the changes were lost when it had expired).
    /// </summary>
    /// <param name="page">The page of the tab.</param>
    /// <param name="userId">The user (sent by the client).</param>
    /// <returns>The user, <see langword="null"/> if there is none in the board or the admin can't edit the user.</returns>
    public static async Task<Tuple<User, AspNetUsers, Rank, VAccess>> GetEditUserAsync(this AdminPage page, int userId)
    {
        var user = await page.Get<IAspNetUsersHelper>().GetBoardUserAsync(userId, includeNonApproved: true);

        // only a host admin can edit a host admin
        if (user is null || user.Item1.UserFlags.IsHostAdmin && !page.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            return null;
        }

        return user;
    }
}
