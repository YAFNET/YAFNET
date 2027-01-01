/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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
/// <param name="logger">The logger.</param>
/// <param name="boardSettings">Gets the current settings of the board.</param>
/// <param name="localization">Gets the texts in the language of the current user.</param>
/// <param name="sendNotification">The send notification.</param>
/// <param name="activityStream">The activity stream.</param>
/// <param name="scheduledTopicRepository">The scheduled topic repository.</param>
/// <param name="userRepository">The user repository.</param>
/// <param name="forumRepository">The forum repository.</param>
/// <param name="vAccessRepository">The vaccess repository.</param>
/// <param name="topicRepository">The topic repository.</param>
/// <param name="topicTagRepository">The topic tag repository.</param>
/// <param name="messageRepository">The message repository.</param>
/// <param name="watchTopicRepository">The watch topic repository.</param>
public class ScheduledTopicPublisher(
    ILogger<ScheduledTopicPublisher> logger,
    Func<BoardSettings> boardSettings,
    Func<ILocalization> localization,
    ISendNotification sendNotification,
    IActivityStream activityStream,
    IRepository<ScheduledTopic> scheduledTopicRepository,
    IRepository<User> userRepository,
    IRepository<Forum> forumRepository,
    IRepository<VAccess> vAccessRepository,
    IRepository<Topic> topicRepository,
    IRepository<TopicTag> topicTagRepository,
    IRepository<Message> messageRepository,
    IRepository<WatchTopic> watchTopicRepository) : IScheduledTopicPublisher
{
    /// <summary>
    /// Publishes the scheduled topics whose time has come.
    /// </summary>
    /// <param name="now">The time (UTC).</param>
    /// <returns>The number of published topics.</returns>
    public async Task<int> PublishDueAsync(DateTime now)
    {
        var due = await scheduledTopicRepository.GetAsync(s => s.PublishAt <= now);

        var count = 0;

        foreach (var scheduled in due.OrderBy(s => s.PublishAt))
        {
            // the topic of a suspended user waits until the suspension is over
            var user = await userRepository.GetByIdAsync(scheduled.UserID);

            if (user?.Suspended > now)
            {
                continue;
            }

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
        if (await scheduledTopicRepository.DeleteAsync(s => s.ID == scheduled.ID) == 0)
        {
            return null;
        }

        var user = await userRepository.GetByIdAsync(scheduled.UserID);
        var forum = await forumRepository.GetByIdAsync(scheduled.ForumID);

        var access = user is null || user.UserFlags.IsDeleted || forum is null
                         ? null
                         : (await vAccessRepository.GetUserAccessAsync(user.ID)).Find(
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

        var (topic, message) = await topicRepository.SaveNewAsync(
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
            await topicRepository.UpdateOnlyAsync(
                () => new Topic { PriorityEnd = scheduled.PriorityEnd },
                t => t.ID == topic.ID);
        }

        if (scheduled.Version.IsSet())
        {
            await topicRepository.UpdateOnlyAsync(
                () => new Topic { Version = scheduled.Version },
                t => t.ID == topic.ID);
        }

        if (scheduled.Tags.IsSet())
        {
            await topicTagRepository.AddTagsToTopicAsync(
                scheduled.Tags,
                topic.ID,
                localization().GetText("COMMON", "COMMON_WORDS").StringToList(','));
            await messageRepository.UpdateSearchIndexOfTopicAsync(topic.ID);
        }

        if (scheduled.Watch)
        {
            await watchTopicRepository.AddAsync(user.ID, topic.ID);
        }

        if (flags.IsApproved)
        {
            await sendNotification.ToWatchingUsersAsync(message, true);

            if (user.Activity)
            {
                MentionHelper.NotifyMentionedAndQuotedUsers(scheduled.MessageText, forum.ID, topic.ID, message.ID, user.ID);

                activityStream.AddTopicToStream(
                    user,
                    topic.ID,
                    message.ID,
                    topic.TopicName,
                    scheduled.MessageText);
            }
        }
        else if (boardSettings().EmailModeratorsOnModeratedPost)
        {
            await sendNotification.ToModeratorsThatMessageNeedsApprovalAsync(forum.ID, message.ID, false);
        }

        logger.ScheduledTopicPublished(scheduled.Subject, user.ID, topic.ID);

        return message;
    }
}
