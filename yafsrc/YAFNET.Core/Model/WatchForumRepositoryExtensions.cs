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
/// The WatchForum repository extensions: the forums the users watch (they get notifications of new topics and
/// posts).
/// </summary>
public static class WatchForumRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<WatchForum> repository)
    {
        /// <summary>
        /// Adds a forum to the watched forums of a user (no check if the user already watches it).
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation.
        /// </returns>
        public async Task AddAsync(int userId, int forumId)
        {
            var watchForum = new WatchForum { ForumID = forumId, UserID = userId, Created = DateTime.UtcNow };

            await repository.InsertAsync(watchForum);
        }

        /// <summary>
        /// Checks if a user watches a forum.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <returns>
        /// The id of the watch, or <c>null</c> if the user does not watch the forum.
        /// </returns>
        public async Task<int?> CheckAsync(int userId, int forumId)
        {
            var forum = await repository.GetSingleAsync(w => w.UserID == userId && w.ForumID == forumId);

            return forum?.ID;
        }

        /// <summary>
        /// Gets a page of the forums a user watches (with their forums loaded), the newest first.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index (0 based).
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <returns>
        /// The watched forums of the page.
        /// </returns>
        public Task<List<WatchForum>> ListAsync(int userId,
            int pageIndex = 0,
            int pageSize = 10000000)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<WatchForum>();

            expression.Join<Forum>((a, b) => b.ID == a.ForumID).Where<WatchForum>(b => b.UserID == userId)
                .OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);

            return repository.DbAccess.ExecuteAsync(db => db.LoadSelectAsync(expression));
        }
    }
}