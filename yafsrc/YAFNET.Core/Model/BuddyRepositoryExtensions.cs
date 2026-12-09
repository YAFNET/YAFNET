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

namespace YAF.Core.Model;

using ServiceStack.OrmLite;

using System;
using System.Collections.Generic;

using YAF.Types.Models;
using YAF.Types.Objects.Model;

#pragma warning disable S1125

/// <summary>
/// The Buddy repository extensions.
/// </summary>
public static class BuddyRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Buddy> repository)
    {
        /// <summary>
        /// Adds a buddy request (to be approved by <paramref name="toUserId"/>); when the other user already sent a
        /// request to this user, both requests are approved instead. Nothing is added for the user's own id or a
        /// request that exists.
        /// </summary>
        /// <param name="fromUserId">
        /// The from User Id.
        /// </param>
        /// <param name="toUserId">
        /// The to User Id.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the users are friends now (the request was approved).
        /// </returns>
        public bool AddRequest(int fromUserId,
            int toUserId)
        {
            // nobody can be their own friend
            if (fromUserId == toUserId)
            {
                return false;
            }

            if (repository.Exists(x => x.FromUserID == fromUserId && x.ToUserID == toUserId))
            {
                return false;
            }

            if (repository.Exists(x => x.FromUserID == toUserId && x.ToUserID == fromUserId))
            {
                repository.Insert(
                    new Buddy
                    {
                        FromUserID = fromUserId, ToUserID = toUserId, Approved = true, Requested = DateTime.UtcNow
                    });

                repository.UpdateOnly(
                    () => new Buddy { Approved = true },
                    b => b.FromUserID == toUserId && b.ToUserID == fromUserId);

                return true;
            }

            repository.Insert(
                new Buddy
                {
                    FromUserID = fromUserId,
                    ToUserID = toUserId,
                    Approved = false,
                    Requested = DateTime.UtcNow
                });

            return false;
        }

        /// <summary>
        /// Approves a buddy request and adds the friendship for the other user too (with the "become friends"
        /// activity of the users who have the activity stream enabled).
        /// </summary>
        /// <param name="fromUser">
        /// The user who sent the request.
        /// </param>
        /// <param name="toUser">
        /// The user who approves the request.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the request was approved; <see langword="false"/> if there is no such request.
        /// </returns>
        public bool ApproveRequest(BuddyUser fromUser,
            User toUser)
        {
            if (!repository.Exists(x => x.FromUserID == fromUser.UserID && x.ToUserID == toUser.ID))
            {
                return false;
            }

            repository.UpdateOnly(
                () => new Buddy { Approved = true },
                b => b.FromUserID == fromUser.UserID && b.ToUserID == toUser.ID);

            if (toUser.Activity)
            {
                BoardContext.Current.Get<IActivityStream>().AddBecomeFriendsToStream(toUser.ID, fromUser.UserID);
            }

            if (repository.Exists(x => x.FromUserID == toUser.ID && x.ToUserID == fromUser.UserID))
            {
                return true;
            }

            repository.Insert(
                new Buddy
                {
                    FromUserID = toUser.ID, ToUserID = fromUser.UserID, Approved = true, Requested = DateTime.UtcNow
                });

            if (fromUser.Activity)
            {
                BoardContext.Current.Get<IActivityStream>().AddBecomeFriendsToStream(fromUser.UserID, toUser.ID);
            }

            return true;
        }

        /// <summary>
        /// Denies a friend request (deletes it).
        /// </summary>
        /// <param name="fromUserId">
        /// The from User Id.
        /// </param>
        /// <param name="toUserId">
        /// The to User Id.
        /// </param>
        public void DenyRequest(int fromUserId,
            int toUserId)
        {
            repository.Delete(b => b.FromUserID == fromUserId && b.ToUserID == toUserId);
        }

        /// <summary>
        /// Removes the friend request (or friendship entry) of the current user to the user.
        /// </summary>
        /// <param name="toUserId">
        /// The to User Id.
        /// </param>
        public void RemoveRequest(int toUserId)
        {
            repository.Delete(b => b.FromUserID == BoardContext.Current.PageUserID && b.ToUserID == toUserId);
        }

        /// <summary>
        /// Removes the "ToUserID" from "FromUserID"'s buddy list, and "FromUserID" from the list of "ToUserID" (a
        /// friendship is stored for both members).
        /// </summary>
        /// <param name="fromUserId">
        /// The from user id.
        /// </param>
        /// <param name="toUserId">
        /// The to user id.
        /// </param>
        public void Remove(int fromUserId,
            int toUserId)
        {
            // the other member listed the removed friend still as a friend
            repository.Delete(
                x => x.FromUserID == fromUserId && x.ToUserID == toUserId
                     || x.FromUserID == toUserId && x.ToUserID == fromUserId);
        }

        /// <summary>
        /// Gets the approved friends of the user (approved, not deleted users), ordered by name.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>
        /// The friends.
        /// </returns>
        public List<BuddyUser> GetAllFriends(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Buddy>();

            // Get from user friends
            expression.Join<User>((b, u) => u.ID == b.ToUserID && (u.Flags & 2) == 2 && (u.Flags & 32) != 32)
                .Where<Buddy>(b => b.FromUserID == userId && b.Approved == true)
                .Select<Buddy, User>((b, u) => new
                {
                    UserID = u.ID,
                    u.Name,
                    u.DisplayName,
                    u.Joined,
                    u.NumPosts,
                    b.Approved,
                    b.Requested,
                    u.UserStyle,
                    u.Suspended,
                    u.Avatar,
                    u.AvatarImage
                });

            return
            [
                .. repository.DbAccess.Execute(
                        db => db.Connection.Select<BuddyUser>(expression))
                    .DistinctBy(x => x.UserID).OrderBy(x => x.Name)
            ];
        }

        /// <summary>
        /// Gets the pending buddy requests the user received (from approved, not deleted users), ordered by name.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>
        /// The users who sent the requests.
        /// </returns>
        public List<BuddyUser> GetReceivedRequests(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Buddy>();

            expression.Join<User>((b, u) => u.ID == b.FromUserID && (u.Flags & 2) == 2 && (u.Flags & 32) != 32)
                .Where<Buddy>(b => b.ToUserID == userId && b.Approved == false)
                .Select<Buddy, User>((b, u) => new
                {
                    UserID = u.ID,
                    u.Name,
                    u.DisplayName,
                    u.Joined,
                    u.NumPosts,
                    b.Approved,
                    b.Requested,
                    u.UserStyle,
                    u.Suspended,
                    u.Avatar,
                    u.AvatarImage,
                    u.Activity
                });

            return
            [
                .. repository.DbAccess.Execute(db => db.Connection.Select<BuddyUser>(expression)).DistinctBy(x => x.UserID)
                    .OrderBy(x => x.Name)
            ];
        }

        /// <summary>
        /// Gets the pending buddy requests the user sent (to approved, not deleted users), ordered by name.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>
        /// The users the requests were sent to.
        /// </returns>
        public List<BuddyUser> GetSendRequests(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Buddy>();

            expression.Join<User>((b, u) => u.ID == b.ToUserID && (u.Flags & 2) == 2 && (u.Flags & 32) != 32)
                .Where<Buddy>(b => b.FromUserID == userId && b.Approved == false)
                .Select<Buddy, User>((b, u) => new
                {
                    UserID = u.ID,
                    u.Name,
                    u.DisplayName,
                    u.Joined,
                    u.NumPosts,
                    b.Approved,
                    b.Requested,
                    u.UserStyle,
                    u.Suspended,
                    u.Avatar,
                    u.AvatarImage
                });

            return
            [
                .. repository.DbAccess.Execute(db => db.Connection.Select<BuddyUser>(expression)).DistinctBy(x => x.UserID)
                    .OrderBy(x => x.Name)
            ];
        }
    }
}