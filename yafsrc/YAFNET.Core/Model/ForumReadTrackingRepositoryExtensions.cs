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

using System;

using YAF.Types.Models;

/// <summary>
/// The ForumReadTracking Repository Extensions
/// </summary>
public static class ForumReadTrackingRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<ForumReadTracking> repository)
    {
        /// <summary>
        /// Sets the read time of the forum for the user to now (adds the row if there is none).
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        public void AddOrUpdate(int userId,
            int forumId)
        {
            var item = repository.GetSingle(x => x.ForumID == forumId && x.UserID == userId);

            if (item != null)
            {
                repository.UpdateOnly(
                    () => new ForumReadTracking { LastAccessDate = DateTime.UtcNow },
                    x => x.LastAccessDate == item.LastAccessDate && x.ForumID == forumId && x.UserID == userId);
            }
            else
            {
                repository.Insert(
                    new ForumReadTracking { UserID = userId, ForumID = forumId, LastAccessDate = DateTime.UtcNow });
            }

            // -- Delete TopicReadTracking for forum...
            // Remark : not needed ?!
            // BoardContext.Current.GetRepository<TopicReadTracking>().Delete(x => x.UserID == userId)
        }

        /// <summary>
        /// Sets the read time of a forum for a user (also an earlier one).
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="forumId">The forum.</param>
        /// <param name="readTime">The read time.</param>
        public void SetLastRead(int userId, int forumId, DateTime readTime)
        {
            if (repository.UpdateOnly(
                    () => new ForumReadTracking { LastAccessDate = readTime },
                    x => x.ForumID == forumId && x.UserID == userId) == 0)
            {
                repository.Insert(new ForumReadTracking { UserID = userId, ForumID = forumId, LastAccessDate = readTime });
            }
        }

        /// <summary>
        /// Deletes the read times of all forums for a user.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if exactly one read time was deleted.
        /// </returns>
        public bool Delete(int userId)
        {
            var success = repository.Delete(x => x.UserID == userId) == 1;

            return success;
        }

        /// <summary>
        /// Gets the time the user last read the forum.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <returns>
        /// The read time, or <see langword="null"/> if the user has no read time for the forum.
        /// </returns>
        public DateTime? LastRead(int userId,
            int forumId)
        {
            var forum = repository.GetSingle(t => t.UserID == userId && t.ForumID == forumId);

            return forum?.LastAccessDate;
        }
    }
}