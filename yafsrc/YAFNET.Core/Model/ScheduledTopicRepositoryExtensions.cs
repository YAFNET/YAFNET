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

using Microsoft.Extensions.Logging;

using YAF.Core.Helpers;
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
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<ScheduledTopic>();

            expression.Join<Forum>((s, f) => f.ID == s.ForumID).Where<ScheduledTopic>(s => s.UserID == userId)
                .OrderBy(s => s.PublishAt);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<ScheduledTopic, Forum>(expression));
        }

        /// <summary>
        /// Publishes the scheduled topics whose time has come.
        /// </summary>
        /// <param name="now">The time (UTC).</param>
        /// <returns>The number of published topics.</returns>
        public async Task<int> PublishDueAsync(DateTime now)
        {
            var due = await repository.GetAsync(s => s.PublishAt <= now);

            var count = 0;

            foreach (var scheduled in due.OrderBy(s => s.PublishAt))
            {
                var published = await repository.PublishAsync(scheduled);

                count += published is null ? 0 : 1;
            }

            return count;
        }

        /// <summary>
        /// Publishes the scheduled topic now in the name of its user (like the user posted it): the user must still be
        /// allowed to post in the forum (otherwise the topic is removed), the priority needs the priority access, a
        /// moderated forum gets an unapproved topic unless the user moderates it.
        /// </summary>
        /// <param name="scheduled">The scheduled topic.</param>
        /// <returns>The first post of the new topic, null when it was not published.</returns>
        public async Task<Message> PublishAsync(ScheduledTopic scheduled)
        {
            // the row is removed first: only one task publishes it
            if (await repository.DeleteAsync(s => s.ID == scheduled.ID) == 0)
            {
                return null;
            }

            var logger = BoardContext.Current.Get<ILogger<ScheduledTopic>>();

            var user = await BoardContext.Current.GetRepository<User>().GetByIdAsync(scheduled.UserID);
            var forum = await BoardContext.Current.GetRepository<Forum>().GetByIdAsync(scheduled.ForumID);

            var access = user is null || forum is null
                             ? null
                             : (await BoardContext.Current.GetRepository<VAccess>().GetAsync(
                                    v => v.UserID == user.ID && v.ForumID == forum.ID)).FirstOrDefault();

            if (access is null || !(access.ReadAccess > 0) || !(access.PostAccess > 0) || forum.ForumFlags.IsLocked)
            {
                logger.Warn(
                    "{0}",
                    $"The scheduled topic \"{scheduled.Subject}\" of the user {scheduled.UserID} was not published: the user can't post in the forum {scheduled.ForumID} (anymore).");

                return null;
            }

            var isModerator = access.IsAdmin > 0 || access.ModeratorAccess > 0;

            var moderated = user.UserFlags.Moderated || forum.ForumFlags.IsModerated
                            && (!forum.ModeratedPostCount.HasValue || user.NumPosts < forum.ModeratedPostCount);

            var flags = new MessageFlags
            {
                IsHtml = false,
                IsBBCode = true,
                IsPersistent = scheduled.Persistent,
                IsApproved = !moderated || isModerator
            };

            // the address the topic was scheduled from (a post needs one)
            var ip = scheduled.IP.IsSet() ? scheduled.IP : user.IP;

            if (ip.IsNotSet())
            {
                ip = "127.0.0.1";
            }

            var (topic, message) = await BoardContext.Current.GetRepository<Topic>().SaveNewAsync(
                forum,
                scheduled.Subject,
                string.Empty,
                isModerator ? scheduled.Styles : string.Empty,
                scheduled.Description,
                scheduled.MessageText,
                user,
                access.PriorityAccess > 0 ? scheduled.Priority : (short)0,
                user.Name,
                user.DisplayName,
                ip,
                DateTime.UtcNow,
                flags);

            message.Topic = topic;

            if (topic.Priority > 0 && scheduled.PriorityEnd.HasValue)
            {
                await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                    () => new Topic { PriorityEnd = scheduled.PriorityEnd },
                    t => t.ID == topic.ID);
            }

            if (scheduled.Version.IsSet())
            {
                await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                    () => new Topic { Version = scheduled.Version },
                    t => t.ID == topic.ID);
            }

            if (scheduled.Tags.IsSet())
            {
                await BoardContext.Current.GetRepository<TopicTag>().AddTagsToTopicAsync(scheduled.Tags, topic.ID);
                await BoardContext.Current.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(topic.ID);
            }

            if (scheduled.Watch)
            {
                await BoardContext.Current.GetRepository<WatchTopic>().AddAsync(user.ID, topic.ID);
            }

            if (flags.IsApproved)
            {
                await BoardContext.Current.Get<ISendNotification>().ToWatchingUsersAsync(message, true);

                if (user.Activity)
                {
                    MentionHelper.NotifyMentionedAndQuotedUsers(scheduled.MessageText, forum.ID, topic.ID, message.ID, user.ID);

                    BoardContext.Current.Get<IActivityStream>().AddTopicToStream(
                        user,
                        topic.ID,
                        message.ID,
                        topic.TopicName,
                        scheduled.MessageText);
                }
            }

            logger.Info($"The scheduled topic \"{scheduled.Subject}\" of the user {user.ID} was published (topic {topic.ID}).");

            return message;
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
