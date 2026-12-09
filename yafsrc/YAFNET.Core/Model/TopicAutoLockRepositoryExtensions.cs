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
using System.Linq;
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// Locks the topics of the forums with an auto-lock setting (see <see cref="Forum.AutoLockDays"/> and
/// <see cref="Forum.AutoLockSolvedDays"/>).
/// </summary>
public static class TopicAutoLockRepositoryExtensions
{
    /// <summary>
    /// The flags of a locked or deleted topic (they are not locked again).
    /// </summary>
    private const int LockedOrDeleted = 1 | 8;

    /// <summary>
    /// The number of topics updated with one statement.
    /// </summary>
    private const int ChunkSize = 500;

    /// <param name="repository">The repository.</param>
    extension(IRepository<Topic> repository)
    {
        /// <summary>
        /// Locks the topics of all forums with an auto-lock setting: the topics without a new post for the days of
        /// the forum (not sticky topics and announcements) and the solved topics whose last post is older than the
        /// days of the forum for solved topics.
        /// </summary>
        /// <param name="now">The current time (UTC).</param>
        /// <returns>The number of locked topics.</returns>
        public async Task<int> AutoLockAsync(DateTime now)
        {
            var forums = await BoardContext.Current.GetRepository<Forum>().GetAsync(
                f => f.AutoLockDays > 0 || f.AutoLockSolvedDays > 0);

            var locked = 0;

            foreach (var forum in forums)
            {
                var topics = new List<Topic>();

                if (forum.AutoLockDays > 0)
                {
                    var limit = now.AddDays(-forum.AutoLockDays.Value);

                    topics.AddRange(
                        await repository.GetAsync(
                            t => t.ForumID == forum.ID && t.TopicMovedID == null && t.Priority == 0
                                 && (t.Flags & LockedOrDeleted) == 0
                                 && (t.LastPosted == null ? t.Posted : t.LastPosted) < limit));
                }

                if (forum.AutoLockSolvedDays > 0)
                {
                    var limit = now.AddDays(-forum.AutoLockSolvedDays.Value);

                    topics.AddRange(
                        await repository.GetAsync(
                            t => t.ForumID == forum.ID && t.TopicMovedID == null && t.AnswerMessageId != null
                                 && (t.Flags & LockedOrDeleted) == 0
                                 && (t.LastPosted == null ? t.Posted : t.LastPosted) < limit));
                }

                locked += await repository.LockAllAsync(topics.DistinctBy(t => t.ID).ToList());
            }

            return locked;
        }

        /// <summary>
        /// Sets the locked flag of the topics (their other flags stay).
        /// </summary>
        /// <param name="topics">The topics.</param>
        /// <returns>The number of locked topics.</returns>
        public async Task<int> LockAllAsync(List<Topic> topics)
        {
            var locked = 0;

            foreach (var group in topics.GroupBy(t => t.Flags))
            {
                var flags = group.Key | 1;

                foreach (var chunk in group.Select(t => t.ID).Chunk(ChunkSize))
                {
                    locked += await repository.UpdateOnlyAsync(
                                  () => new Topic { Flags = flags },
                                  t => chunk.Contains(t.ID));
                }
            }

            return locked;
        }
    }
}
