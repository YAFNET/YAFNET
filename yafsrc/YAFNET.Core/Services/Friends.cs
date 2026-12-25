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

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;

using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The friends (buddies) of the current user and the friend requests.
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="buddyRepository">The buddy repository.</param>
/// <param name="userDisplayName">The names of the users.</param>
/// <param name="activityStream">The activity stream.</param>
/// <param name="raiseEvent">The event raiser.</param>
public class Friends(
    BoardContext boardContext,
    IRepository<Buddy> buddyRepository,
    IUserDisplayName userDisplayName,
    IActivityStream activityStream,
    IRaiseEvent raiseEvent) : IFriends
{
    /// <summary>
    /// The users of the buddy list of the page user, see <see cref="IsBuddy"/>.
    /// </summary>
    private (int UserId, HashSet<int> BuddyIds)? buddyUserIds;

    /// <summary>
    /// Adds a buddy request.
    /// </summary>
    /// <param name="toUserId">
    /// the to user id.
    /// </param>
    /// <returns>
    /// The name of the second user + whether this request is approved or not. (This request
    ///   is approved without the target user's approval if the target user has sent a buddy request
    ///   to current user too or if the current user is already in the target user's buddy list.
    /// </returns>
    public bool AddRequest(int toUserId)
    {
        this.ClearCache(toUserId);

        return buddyRepository.AddRequest(
            boardContext.PageUserID,
            toUserId);
    }

    /// <summary>
    /// Approves all buddy requests for the current user.
    /// </summary>
    public void ApproveAllRequests()
    {
        var users = buddyRepository.GetReceivedRequests(boardContext.PageUserID);

        users.ForEach(user => this.ApproveRequest(user));
    }

    /// <summary>
    /// Approves the friend request of a user to the current user.
    /// </summary>
    /// <param name="toUser">
    /// The user who sent the request.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the request was approved; <see langword="false"/> if there is no such request.
    /// </returns>
    public bool ApproveRequest(BuddyUser toUser)
    {
        this.ClearCache(toUser.UserID);

        var currentUser = boardContext.PageUser;

        // the other user is already a friend of the current user: only the approval is new
        var isFriend = buddyRepository.Exists(
            x => x.FromUserID == currentUser.ID && x.ToUserID == toUser.UserID);

        if (!buddyRepository.ApproveRequest(toUser, currentUser))
        {
            return false;
        }

        if (currentUser.Activity)
        {
            activityStream.AddBecomeFriendsToStream(currentUser.ID, toUser.UserID);
        }

        if (!isFriend && toUser.Activity)
        {
            activityStream.AddBecomeFriendsToStream(toUser.UserID, currentUser.ID);
        }

        return true;
    }

    /// <summary>
    /// Clears the buddies cache for the current user.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    public void ClearCache(int userId)
    {
        this.buddyUserIds = null;

        raiseEvent.Raise(new UpdateUserEvent(boardContext.PageUserID));
        raiseEvent.Raise(new UpdateUserEvent(userId));
    }

    /// <summary>
    /// Denies all buddy requests for the current user.
    /// </summary>
    public void DenyAllRequests()
    {
        var users = buddyRepository.GetReceivedRequests(boardContext.PageUserID)
            .Where(x => Convert.ToDateTime(x.Requested).AddDays(14) < DateTime.UtcNow);

        users.ForEach(user => this.DenyRequest(user.UserID));
    }

    /// <summary>
    /// Denies a buddy request.
    /// </summary>
    /// <param name="fromUserId">
    /// The from PageUser Id.
    /// </param>
    public void DenyRequest(int fromUserId)
    {
        this.ClearCache(fromUserId);

        buddyRepository.DenyRequest(
            fromUserId,
            boardContext.PageUserID);
    }

    /// <summary>
    /// determines if the "<paramref name="buddyUserId"/>" and current user are buddies.
    /// </summary>
    /// <param name="buddyUserId">
    /// The Buddy PageUser ID.
    /// </param>
    /// <returns>
    /// true if they are buddies, <see langword="false"/> if not.
    /// </returns>
    public bool IsBuddy(int buddyUserId)
    {
        if (buddyUserId == boardContext.PageUserID)
        {
            return true;
        }

        // the users of the buddy list (also the requests), loaded once: a topic page asks for every post twice
        var userId = boardContext.PageUserID;

        if (this.buddyUserIds?.UserId != userId)
        {
            this.buddyUserIds = (userId,
                [.. buddyRepository.Get(x => x.FromUserID == userId).Select(x => x.ToUserID)]);
        }

        return this.buddyUserIds.Value.BuddyIds.Contains(buddyUserId);
    }

    /// <summary>
    /// Removes the "<paramref name="toUserId"/>" from current user's buddy list.
    /// </summary>
    /// <param name="toUserId">
    /// The to user id.
    /// </param>
    /// <returns>
    /// The name of the second user.
    /// </returns>
    public string Remove(int toUserId)
    {
        this.ClearCache(toUserId);

        buddyRepository.Remove(boardContext.PageUserID, toUserId);

        return userDisplayName.GetNameById(toUserId);
    }
}