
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

using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// The access rights of a user per forum (the view <see cref="VAccess"/>).
/// </summary>
public static class VAccessRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<VAccess> repository)
    {
        /// <summary>
        /// Gets the access rights of a user per forum, the rows of the view <see cref="VAccess"/> of the user (ordered
        /// by forum). The view is grouped by user and forum over the rights of all users, the databases (SQLite)
        /// computed it for all users and took the rows of the user afterwards: the rights of the user are read from
        /// <see cref="VAccessFull"/> and the groups of the user, each with the index of the user.
        /// </summary>
        /// <param name="userId">
        /// The user.
        /// </param>
        /// <returns>
        /// The access rights, empty if the user is in no group.
        /// </returns>
        public List<VAccess> GetUserAccess(int userId)
        {
            return repository.DbAccess.Execute(
                db =>
                    {
                        var groupFlags = db.Connection.Column<int>(GroupFlagsExpression(db.Connection, userId));

                        if (groupFlags.Count == 0)
                        {
                            return [];
                        }

                        return ToAccess(
                            userId,
                            groupFlags,
                            db.Connection.Select<VAccessFull>(x => x.UserID == userId),
                            db.Connection.Count(ModeratorExpression(db.Connection, userId)));
                    });
        }

        /// <summary>
        /// Gets the access rights of a user per forum, see <see cref="GetUserAccess"/>.
        /// </summary>
        /// <param name="userId">
        /// The user.
        /// </param>
        /// <returns>
        /// The access rights, empty if the user is in no group.
        /// </returns>
        public Task<List<VAccess>> GetUserAccessAsync(int userId)
        {
            return repository.DbAccess.ExecuteAsync(
                async db =>
                    {
                        var groupFlags = await db.ColumnAsync<int>(GroupFlagsExpression(db, userId));

                        if (groupFlags.Count == 0)
                        {
                            return [];
                        }

                        return ToAccess(
                            userId,
                            groupFlags,
                            await db.SelectAsync<VAccessFull>(x => x.UserID == userId),
                            await db.CountAsync(ModeratorExpression(db, userId)));
                    });
        }
    }

    /// <summary>
    /// The flags of the groups of the user.
    /// </summary>
    /// <param name="db">The connection.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The query.</returns>
    private static SqlExpression<UserGroup> GroupFlagsExpression(IDbConnection db, int userId)
    {
        return db.From<UserGroup>().Join<Group>((u, g) => g.ID == u.GroupID).Where(u => u.UserID == userId)
            .Select<Group>(g => g.Flags);
    }

    /// <summary>
    /// The forum access rights with the moderator flag of the groups of the user (IsModerator of the view: their
    /// count).
    /// </summary>
    /// <param name="db">The connection.</param>
    /// <param name="userId">The user.</param>
    /// <returns>The query.</returns>
    private static SqlExpression<UserGroup> ModeratorExpression(IDbConnection db, int userId)
    {
        return db.From<UserGroup>().Join<Group>((u, g) => g.ID == u.GroupID)
            .Join<Group, ForumAccess>((g, f) => f.GroupID == g.ID)
            .Join<ForumAccess, AccessMask>((f, m) => m.ID == f.AccessMaskID)
            .Where<UserGroup, AccessMask>((u, m) => u.UserID == userId && (m.Flags & 64) != 0);
    }

    /// <summary>
    /// Groups the access rights of the user by forum like the view: the highest value of each right, the admin and
    /// forum moderator flags of all groups of the user.
    /// </summary>
    /// <param name="userId">The user.</param>
    /// <param name="groupFlags">The flags of the groups of the user.</param>
    /// <param name="rows">The access rights of the user (all rows of the forums).</param>
    /// <param name="moderator">The count of forum access rights with the moderator flag of the groups of the user.</param>
    /// <returns>The access rights per forum.</returns>
    private static List<VAccess> ToAccess(int userId, List<int> groupFlags, List<VAccessFull> rows, long moderator)
    {
        var isAdmin = groupFlags.Max(f => f & 1);
        var isForumModerator = groupFlags.Max(f => f & 8);

        return [
            .. rows.GroupBy(r => r.ForumID ?? 0).OrderBy(g => g.Key).Select(
                g => new VAccess
                         {
                             UserID = userId,
                             ForumID = g.Key,
                             IsAdmin = isAdmin,
                             IsForumModerator = isForumModerator,
                             IsModerator = (int)moderator,
                             ReadAccess = g.Max(r => r.ReadAccess),
                             PostAccess = g.Max(r => r.PostAccess),
                             ReplyAccess = g.Max(r => r.ReplyAccess),
                             PriorityAccess = g.Max(r => r.PriorityAccess),
                             PollAccess = g.Max(r => r.PollAccess),
                             VoteAccess = g.Max(r => r.VoteAccess),
                             ModeratorAccess = g.Max(r => r.ModeratorAccess),
                             EditAccess = g.Max(r => r.EditAccess),
                             DeleteAccess = g.Max(r => r.DeleteAccess)
                         })
        ];
    }
}
