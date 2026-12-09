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
/// The UserWarning repository extensions: the warnings of the users and their points.
/// </summary>
public static class UserWarningRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    extension(IRepository<UserWarning> repository)
    {
        /// <summary>
        /// Gets the points of the warnings of the user that have not expired.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>The points.</returns>
        public int GetActivePoints(int userId)
        {
            var now = DateTime.UtcNow;

            return repository.Get(w => w.UserID == userId && (w.Expires == null || w.Expires > now)).Sum(w => w.Points);
        }

        /// <summary>
        /// Adds a warning.
        /// </summary>
        /// <param name="userId">The warned user.</param>
        /// <param name="messageId">The post.</param>
        /// <param name="warnedBy">The moderator.</param>
        /// <param name="reason">The reason (cut to 255 characters).</param>
        /// <param name="points">The points (at least 0).</param>
        /// <param name="expireDays">The days the points count, 0: always.</param>
        /// <returns>The active points of the user before and after the warning.</returns>
        public async Task<(int Before, int After)> AddWarningAsync(
            int userId,
            int? messageId,
            int warnedBy,
            string reason,
            int points,
            int expireDays)
        {
            var before = repository.GetActivePoints(userId);

            reason = reason.Trim();

            if (reason.Length > 255)
            {
                reason = reason[..255];
            }

            var now = DateTime.UtcNow;

            await repository.InsertAsync(
                new UserWarning
                {
                    UserID = userId,
                    MessageID = messageId,
                    WarnedBy = warnedBy,
                    Reason = reason,
                    Points = Math.Max(points, 0),
                    Created = now,
                    Expires = expireDays > 0 ? now.AddDays(Math.Min(expireDays, 36500)) : null
                });

            return (before, repository.GetActivePoints(userId));
        }

        /// <summary>
        /// Lists the warnings of the user with the moderators who gave them, the newest first.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>The warnings and moderators (the moderator is null when the user was deleted).</returns>
        public List<Tuple<UserWarning, User>> ListByUser(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserWarning>();

            expression.LeftJoin<User>((w, u) => u.ID == w.WarnedBy)
                .Where<UserWarning>(w => w.UserID == userId)
                .OrderByDescending(w => w.Created);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<UserWarning, User>(expression))
                .Select(row => Tuple.Create(row.Item1, row.Item2?.ID > 0 ? row.Item2 : null)).ToList();
        }

        /// <summary>
        /// Gets the warnings of the posts of a topic.
        /// </summary>
        /// <param name="topicId">The topic id.</param>
        /// <returns>The warnings by post.</returns>
        public Dictionary<int, List<UserWarning>> GetTopicWarnings(int topicId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserWarning>();

            expression.Join<Message>((w, m) => m.ID == w.MessageID).Where<Message>(m => m.TopicID == topicId);

            return repository.DbAccess.Execute(db => db.Connection.Select(expression))
                .GroupBy(w => w.MessageID!.Value)
                .ToDictionary(g => g.Key, g => g.OrderBy(w => w.Created).ToList());
        }
    }

    /// <summary>
    /// Checks if a warning reaches the points that suspend the user (only the warning that crosses the limit
    /// suspends, the next warnings do not suspend again until the points were below the limit).
    /// </summary>
    /// <param name="before">The active points before the warning.</param>
    /// <param name="after">The active points after the warning.</param>
    /// <param name="limit">The points that suspend, 0: never.</param>
    /// <returns><c>true</c> if the warning suspends the user.</returns>
    public static bool ReachesSuspension(int before, int after, int limit)
    {
        return limit > 0 && before < limit && after >= limit;
    }
}
