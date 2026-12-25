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

namespace YAF.Core.Services;

using System;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using YAF.Core.Helpers;
using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// Publishes the scheduled topics in the name of their users (every minute by the background task, or at once by
/// their user).
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
public class ScheduledTopicPublisher(IServiceLocator serviceLocator) : IScheduledTopicPublisher, IHaveServiceLocator
{
    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; } = serviceLocator;

    /// <summary>
    /// Publishes the scheduled topics whose time has come.
    /// </summary>
    /// <param name="now">The time (UTC).</param>
    /// <returns>The number of published topics.</returns>
    public async Task<int> PublishDueAsync(DateTime now)
    {
        var due = await this.GetRepository<ScheduledTopic>().GetAsync(s => s.PublishAt <= now);

        var count = 0;

        foreach (var scheduled in due.OrderBy(s => s.PublishAt))
        {
            var published = await this.PublishAsync(scheduled);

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
        if (await this.GetRepository<ScheduledTopic>().DeleteAsync(s => s.ID == scheduled.ID) == 0)
        {
            return null;
        }

        var logger = this.Get<ILogger<ScheduledTopicPublisher>>();

        var user = await this.GetRepository<User>().GetByIdAsync(scheduled.UserID);
        var forum = await this.GetRepository<Forum>().GetByIdAsync(scheduled.ForumID);

        var access = user is null || forum is null
                         ? null
                         : (await this.GetRepository<VAccess>().GetUserAccessAsync(user.ID)).Find(
                                v => v.ForumID == forum.ID);

        if (access is null || !(access.ReadAccess > 0) || !(access.PostAccess > 0) || forum.ForumFlags.IsLocked)
        {
            logger.ScheduledTopicNotPublished(scheduled.Subject, scheduled.UserID, scheduled.ForumID);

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

        var (topic, message) = await this.GetRepository<Topic>().SaveNewAsync(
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
            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { PriorityEnd = scheduled.PriorityEnd },
                t => t.ID == topic.ID);
        }

        if (scheduled.Version.IsSet())
        {
            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { Version = scheduled.Version },
                t => t.ID == topic.ID);
        }

        if (scheduled.Tags.IsSet())
        {
            await this.GetRepository<TopicTag>().AddTagsToTopicAsync(
                scheduled.Tags,
                topic.ID,
                this.Get<ILocalization>().GetText("COMMON", "COMMON_WORDS").StringToList(','));
            await this.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(topic.ID);
        }

        if (scheduled.Watch)
        {
            await this.GetRepository<WatchTopic>().AddAsync(user.ID, topic.ID);
        }

        if (flags.IsApproved)
        {
            await this.Get<ISendNotification>().ToWatchingUsersAsync(message, true);

            if (user.Activity)
            {
                MentionHelper.NotifyMentionedAndQuotedUsers(scheduled.MessageText, forum.ID, topic.ID, message.ID, user.ID);

                this.Get<IActivityStream>().AddTopicToStream(
                    user,
                    topic.ID,
                    message.ID,
                    topic.TopicName,
                    scheduled.MessageText);
            }
        }

        logger.ScheduledTopicPublished(scheduled.Subject, user.ID, topic.ID);

        return message;
    }
}
