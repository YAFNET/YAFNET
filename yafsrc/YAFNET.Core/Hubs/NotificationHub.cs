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

namespace YAF.Core.Hubs;

using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;

using System.Security.Claims;
using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// The Notification Hub: the activity notifications of a user and the real-time updates of the pages
/// (guests connect too, for the real-time updates).
/// </summary>
/// <remarks>
/// The board context and the services that use it are functions: the hub is created before the request of the connection
/// is set (<see cref="HubHttpContextFilter"/>, e.g. with long polling), they must not be created with the hub.
/// </remarks>
/// <seealso cref="Hub" />
/// <param name="boardContext">Gets the current board context.</param>
/// <param name="boardSettings">Gets the current settings of the board (they change when an administrator saves them).</param>
/// <param name="userManager">Gets the user manager.</param>
/// <param name="vAccessRepository">The vaccess repository.</param>
/// <param name="userRepository">The user repository.</param>
public class NotificationHub(
    Func<BoardContext> boardContext,
    Func<BoardSettings> boardSettings,
    Func<UserManager<AspNetUsers>> userManager,
    IRepository<VAccess> vAccessRepository,
    IRepository<User> userRepository) : Hub<INotificationClient>
{
    /// <summary>
    /// Gets the name of the group with the connections that can read a forum.
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <returns>The group name.</returns>
    public static string ForumGroup(int forumId) => $"forum-{forumId}";

    /// <summary>
    /// Sends the new activity notification back to the calling connection.
    /// </summary>
    /// <param name="alerts">The number of new alerts.</param>
    /// <returns>A task that represents the send.</returns>
    public Task SendNewActivityAsync(int alerts)
    {
        return this.Clients
            .Client(this.Context.ConnectionId)
            .NewActivityAsync(alerts);
    }

    /// <summary>
    /// Subscribes the connection to the real-time updates (new topics and posts) of all forums the user can read.
    /// Nothing is done if live updates are disabled.
    /// </summary>
    /// <returns>A task that represents the subscription.</returns>
    public async Task SubscribeAsync()
    {
        if (!boardSettings().EnableLiveUpdates)
        {
            return;
        }

        // not boardContext().PageUserID: that loads the page of the request and would set the
        // location of the user (who is online) to the hub
        var userId = await this.GetUserIdAsync();

        if (!userId.HasValue)
        {
            return;
        }

        var forums = (await vAccessRepository.GetUserAccessAsync(userId.Value)).Where(v => v.ReadAccess > 0)
            .Select(v => v.ForumID).Distinct();

        foreach (var forumId in forums)
        {
            await this.Groups.AddToGroupAsync(this.Context.ConnectionId, ForumGroup(forumId));
        }
    }

    /// <summary>
    /// Gets the forum user of the connection, the guest user if not signed in.
    /// </summary>
    /// <returns>The user id, null if the signed-in user is not a user of this board.</returns>
    private async Task<int?> GetUserIdAsync()
    {
        // only repositories and the user manager here: a hub method has no web request scope, the
        // services of the request (e.g. IAspNetUsersHelper) can't be resolved
        var boardId = boardContext().PageBoardID;
        var principal = this.Context.User;

        if (principal?.Identity is not { IsAuthenticated: true })
        {
            var guest = await userRepository.GetSingleAsync(u => u.BoardID == boardId && (u.Flags & 4) == 4);

            return guest?.ID;
        }

        var providerUserKey = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (providerUserKey.IsNotSet() && principal.Identity.Name.IsSet())
        {
            providerUserKey = (await userManager().FindByNameAsync(principal.Identity.Name))?.Id;
        }

        if (providerUserKey.IsNotSet())
        {
            return null;
        }

        return (await userRepository.GetUserByProviderKeyAsync(boardId, providerUserKey))?.ID;
    }
}
