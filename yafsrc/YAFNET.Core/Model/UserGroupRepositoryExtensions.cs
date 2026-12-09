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

using System.Threading.Tasks;

namespace YAF.Core.Model;

using System;
using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
///     The UserGroup repository extensions.
/// </summary>
public static class UserGroupRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<UserGroup> repository)
    {
        /// <summary>
        /// Gets the groups of a user.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <returns>
        /// The groups.
        /// </returns>
        public List<Group> List(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserGroup>();

            expression.Join<Group>((a, b) => b.ID == a.GroupID).Where<UserGroup>((a) => a.UserID == userId)
                .Select<Group>(b => b);

            return repository.DbAccess.Execute(db => db.Connection.Select<Group>(expression));
        }

        /// <summary>
        /// Removes a user from a group.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="groupId">
        /// The group Id.
        /// </param>
        public void Remove(int userId, int groupId)
        {
            repository.Delete(x => x.GroupID == groupId && x.UserID == userId);
        }

        /// <summary>
        /// Adds a user to a group or removes the user from the group.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="groupId">
        /// The group Id.
        /// </param>
        /// <param name="isMember">
        /// <c>true</c> to add the user (if not already a member), <c>false</c> to remove the user.
        /// </param>
        public void AddOrRemove(int userId,
            int groupId,
            bool isMember)
        {
            if (!isMember)
            {
                repository.Remove(userId, groupId);
                return;
            }

            if (!repository.Exists(x => x.UserID == userId && x.GroupID == groupId))
            {
                repository.Insert(new UserGroup { UserID = userId, GroupID = groupId });
            }
        }

        /// <summary>
        /// Adds a user to the group with the name of the role; a missing group is created with the forum access of
        /// the start groups. An empty role removes the user from all groups.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <param name="role">
        /// The role (the group name).
        /// </param>
        public void SetRole(int boardId,
            int userId,
            string role)
        {
            if (role.IsNotSet())
            {
                repository.Delete(x => x.UserID == userId);
            }
            else
            {
                var group = BoardContext.Current.GetRepository<Group>()
                    .GetSingle(x => x.BoardID == boardId && x.Name == role);

                int? groupId;

                if (group == null)
                {
                    groupId = BoardContext.Current.GetRepository<Group>()
                        .Insert(new Group { Name = role, BoardID = boardId, Flags = 0 });

                    try
                    {
                        var expression = OrmLiteConfig.DialectProvider.SqlExpression<ForumAccess>();

                        expression.Join<Group>((a, b) => b.ID == a.GroupID)
                            .Where<ForumAccess, Group>((a, b) => b.BoardID == boardId && (b.Flags & 4) == 4)
                            .GroupBy(a => a.ForumID).Select<ForumAccess>(
                                a => new { a.ForumID, AccessMaskID = Sql.Min(a.AccessMaskID) });

                        var list = repository.DbAccess.Execute(
                            db => db.Connection.Select(expression));

                        // -- the new group gets the access of the start group(s)
                        var forumAccessList = list.Select(
                            access => new ForumAccess
                            {
                                GroupID = groupId.Value, ForumID = access.ForumID, AccessMaskID = access.AccessMaskID
                            }).ToList();

                        BoardContext.Current.GetRepository<ForumAccess>().BulkInsert(forumAccessList);
                    }
                    catch (Exception)
                    {
                        var guestAccessMask = BoardContext.Current.GetRepository<AccessMask>()
                            .GetSingle(a => a.BoardID == boardId && (a.Flags & 4) == 4);

                        var forums = BoardContext.Current.GetRepository<Forum>().ListAll(boardId);

                        var forumAccessList = new List<ForumAccess>();

                        forums.ForEach(
                            forum => forumAccessList.Add(
                                new ForumAccess {
                                    AccessMaskID = guestAccessMask.ID,
                                    ForumID = forum.Item1.ID,
                                    GroupID = groupId.Value
                                }));

                        BoardContext.Current.GetRepository<ForumAccess>().BulkInsert(forumAccessList);
                    }
                }
                else
                {
                    groupId = group.ID;
                }

                // -- user already can be in the group even if Role isn't null, an extra check is required
                if (!repository.Exists(x => x.UserID == userId && x.GroupID == groupId.Value))
                {
                    repository.Insert(new UserGroup { UserID = userId, GroupID = groupId.Value });
                }
            }
        }

        /// <summary>
        /// Gets the style of the first group of the user (by sort order) that has a style.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// The style, or <c>null</c> if no group of the user has a style.
        /// </returns>
        public async Task<string> GetGroupStyleForUserAsync(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserGroup>();

            expression.Join<Group>((userGroup, group) => group.ID == userGroup.GroupID)
                .Where<UserGroup, Group>((userGroup, group) => group.Style != null && userGroup.UserID == userId)
                .OrderBy<Group>(group => group.SortOrder).Take(1);

            var groups = await repository.DbAccess.ExecuteAsync(db => db.SingleAsync<Group>(expression));

            return groups?.Style;
        }
    }
}