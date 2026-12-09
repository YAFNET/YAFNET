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
using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
/// The TopicReadTracking repository extensions: the times the users last read the topics.
/// </summary>
public static class TopicReadTrackingRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<TopicReadTracking> repository)
    {
        /// <summary>
        /// Sets the read time of a topic for a user to the current time (adds it when the topic has no read time).
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        public void AddOrUpdate(int userId,
            int topicId)
        {
            var item = repository.GetSingle(x => x.TopicID == topicId && x.UserID == userId);

            if (item != null)
            {
                repository.UpdateOnly(
                    () => new TopicReadTracking { LastAccessDate = DateTime.UtcNow },
                    x => x.LastAccessDate == item.LastAccessDate && x.TopicID == topicId && x.UserID == userId);
            }
            else
            {
                repository.Insert(
                    new TopicReadTracking { UserID = userId, TopicID = topicId, LastAccessDate = DateTime.UtcNow });
            }
        }

        /// <summary>
        /// Sets the read time of a topic for a user (also an earlier one).
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="topicId">The topic.</param>
        /// <param name="readTime">The read time.</param>
        public void SetLastRead(int userId, int topicId, DateTime readTime)
        {
            if (repository.UpdateOnly(
                    () => new TopicReadTracking { LastAccessDate = readTime },
                    x => x.TopicID == topicId && x.UserID == userId) == 0)
            {
                repository.Insert(new TopicReadTracking { UserID = userId, TopicID = topicId, LastAccessDate = readTime });
            }
        }

        /// <summary>
        /// The topics stay read until the given time at least: an earlier read time is raised, a missing one is added.
        /// </summary>
        /// <param name="userId">The user.</param>
        /// <param name="topicIds">The topics.</param>
        /// <param name="readTime">The read time.</param>
        public void KeepRead(int userId, IEnumerable<int> topicIds, DateTime readTime)
        {
            foreach (var chunk in topicIds.Chunk(500))
            {
                repository.UpdateOnly(
                    () => new TopicReadTracking { LastAccessDate = readTime },
                    x => x.UserID == userId && Sql.In(x.TopicID, chunk) && x.LastAccessDate < readTime);

                var tracked = repository.Get(x => x.UserID == userId && Sql.In(x.TopicID, chunk))
                    .Select(x => x.TopicID).ToHashSet();

                var missing = chunk.Where(id => !tracked.Contains(id))
                    .Select(id => new TopicReadTracking { UserID = userId, TopicID = id, LastAccessDate = readTime })
                    .ToList();

                if (missing.Count > 0)
                {
                    repository.BulkInsert(missing);
                }
            }
        }

        /// <summary>
        /// Deletes the read times of all topics for a user.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// <c>true</c> if exactly one read time was deleted (a user with read times of several topics gets
        /// <c>false</c>).
        /// </returns>
        public bool Delete(int userId)
        {
            var success = repository.Delete(x => x.UserID == userId) == 1;

            return success;
        }

        /// <summary>
        /// Gets the time the user last read a topic.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <returns>
        /// The read time, or <c>null</c> if the user has no read time for the topic.
        /// </returns>
        public DateTime? LastRead(int userId,
            int topicId)
        {
            var topic = repository.GetSingle(t => t.UserID == userId && t.TopicID == topicId);

            return topic?.LastAccessDate;
        }
    }
}