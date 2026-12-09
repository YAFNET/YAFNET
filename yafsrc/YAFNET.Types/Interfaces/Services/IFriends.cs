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

namespace YAF.Types.Interfaces.Services;

using YAF.Types.Objects.Model;

/// <summary>
/// The buddies (friends) of the current user.
/// </summary>
public interface IFriends
{
    /// <summary>
    /// Adds a buddy request of the current user to the user.
    /// </summary>
    /// <param name="toUserId">
    /// The id of the user who gets the request.
    /// </param>
    /// <returns>
    /// <c>true</c> if the request is approved at once, because the other user has already sent a request to the
    /// current user; <c>false</c> if the request waits for the approval (or was not added).
    /// </returns>
    bool AddRequest(int toUserId);

    /// <summary>
    /// Approves all buddy requests for the current user.
    /// </summary>
    void ApproveAllRequests();

    /// <summary>
    /// Approves a buddy request to the current user.
    /// </summary>
    /// <param name="toUser">
    /// The user who sent the request.
    /// </param>
    /// <returns>
    /// <c>true</c> if the request was approved, <c>false</c> if there is no such request.
    /// </returns>
    bool ApproveRequest(BuddyUser toUser);

    /// <summary>
    /// Clears the cached data of the current user and of the other user.
    /// </summary>
    /// <param name="userId">
    /// The id of the other user.
    /// </param>
    void ClearCache(int userId);

    /// <summary>
    /// Denies the buddy requests to the current user that are older than 14 days.
    /// </summary>
    void DenyAllRequests();

    /// <summary>
    /// Denies a buddy request to the current user.
    /// </summary>
    /// <param name="fromUserId">
    /// The from User Id.
    /// </param>
    void DenyRequest(int fromUserId);

    /// <summary>
    /// Checks if the user <paramref name="buddyUserId"/> is in the buddy list of the current user.
    /// </summary>
    /// <param name="buddyUserId">
    /// The Buddy User Id.
    /// </param>
    /// <returns>
    /// <c>true</c> if the current user has added the user (or it is the current user), <c>false</c> if not.
    /// </returns>
    bool IsBuddy(int buddyUserId);

    /// <summary>
    /// Removes the "<paramref name="toUserId"/>" from current user's buddy list.
    /// </summary>
    /// <param name="toUserId">
    /// The to user id.
    /// </param>
    /// <returns>
    /// The name of the second user.
    /// </returns>
    string Remove(int toUserId);
}