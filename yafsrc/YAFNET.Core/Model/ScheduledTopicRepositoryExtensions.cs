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
namespace YAF.Core.Model;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// The scheduled topics (published later in the name of their user) and the end of the priority of topics.
/// </summary>
public static class ScheduledTopicRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    extension(IRepository<ScheduledTopic> repository)
    {
        /// <summary>
        /// Lists the scheduled topics of the user with their forums, the next first.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>The scheduled topics and their forums.</returns>
        public List<Tuple<ScheduledTopic, Forum>> ListByUser(int userId)
        {
            var expression = repository.DbAccess.From<ScheduledTopic>();

            expression.Join<Forum>((s, f) => f.ID == s.ForumID).Where<ScheduledTopic>(s => s.UserID == userId)
                .OrderBy(s => s.PublishAt);

            return repository.DbAccess.Execute(db => db.SelectMulti<ScheduledTopic, Forum>(expression).ToTuples());
        }
    }

    /// <param name="repository">The repository.</param>
    extension(IRepository<Topic> repository)
    {
        /// <summary>
        /// Ends the priority of the topics whose priority end has passed: they are normal topics again.
        /// </summary>
        /// <param name="now">The time (UTC).</param>
        /// <returns>The number of topics.</returns>
        public Task<int> EndPrioritiesAsync(DateTime now)
        {
            return repository.UpdateOnlyAsync(
                () => new Topic { Priority = 0, PriorityEnd = null },
                t => t.PriorityEnd != null && t.PriorityEnd <= now);
        }
    }
}
