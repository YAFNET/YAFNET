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

using YAF.Types.Models;

/// <summary>
/// The Activity repository extensions.
/// </summary>
public static class ActivityRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Activity> repository)
    {
        /// <summary>
        /// Gets the notifications of the user (activities of other users and unlocked achievements), the newest
        /// first, with the other user and the topic; notifications of topics the user can't read (anymore) and of
        /// achievements that were deleted are left out.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// The notifications with the user who caused them and their topic.
        /// </returns>
        public List<Tuple<Activity, User, Topic>> Notifications(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            // the notifications of another user (the user is shown) and of the unlocked achievements (no other user)
            expression.LeftJoin<User>((a, u) => u.ID == a.FromUserID).LeftJoin<Topic>((a, t) => t.ID == a.TopicID.Value)
                .Where<Activity>(a => a.UserID == userId && (a.FromUserID.HasValue || (a.Flags & 65536) == 65536
                                                             || (a.Flags & 131072) == 131072 || (a.Flags & 262144) == 262144))
                .OrderByDescending(a => a.Created);

            var notifications = repository.DbAccess.Execute(db => db.Connection.SelectMulti<Activity, User, Topic>(expression));

            // the topic name is shown: only topics the user can (still) read, the topic could have been
            // moved to another forum or deleted
            var readableForums = BoardContext.Current.GetRepository<VAccess>()
                .GetUserAccess(userId).Where(v => v.ReadAccess > 0).Select(v => v.ForumID).ToHashSet();

            // (not the notifications of moderation actions: they show the deleted topics of the user too)
            notifications.RemoveAll(
                n => n.Item1.TopicID.HasValue && !n.Item1.ActivityFlags.ModerationAction
                                              && !n.Item1.ActivityFlags.AppealDecided && (n.Item3 is null || n.Item3.ID == 0 || n.Item3.TopicFlags.IsDeleted
                                                  || !readableForums.Contains(n.Item3.ForumID)));

            // the achievement is shown: only achievements that (still) exist
            if (notifications.Exists(n => n.Item1.ActivityFlags.UnlockedAchievement))
            {
                var achievements = BoardContext.Current.GetRepository<Achievement>()
                    .Get(a => a.BoardID == BoardContext.Current.PageBoardID).Select(a => a.ID).ToHashSet();

                notifications.RemoveAll(
                    n => n.Item1.ActivityFlags.UnlockedAchievement
                         && (!n.Item1.AchievementID.HasValue || !achievements.Contains(n.Item1.AchievementID.Value)));
            }

            return notifications;
        }

        /// <summary>
        /// Gets the timeline of the user: the activities of the user, the newest first, without received thanks,
        /// quotes, replies in watched forums and topics and unlocked achievements.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// The activities with their topic.
        /// </returns>
        public List<Tuple<Activity, Topic>> Timeline(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            expression.LeftJoin<Topic>((a, t) => t.ID == a.TopicID).Where<Activity>(
                a => a.UserID == userId && (a.Flags & 1024) != 1024 && (a.Flags & 4096) != 4096
                     && (a.Flags & 8192) != 8192 && (a.Flags & 16384) != 16384 && (a.Flags & 65536) != 65536
                     && (a.Flags & 131072) != 131072 && (a.Flags & 262144) != 262144)
            .OrderByDescending(a => a.Created);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Activity, Topic>(expression));
        }

        /// <summary>
        /// Sets the notifications of a message as read for the user.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        public void UpdateNotification(int userId,
            int messageId)
        {
            repository.UpdateOnly(
                () => new Activity { Notification = false },
                a => a.UserID == userId && a.MessageID == messageId && a.Notification);

            // clear the cached unread counts after the update
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
        }

        /// <summary>
        /// Sets the notification of an achievement (trophy) as read for the user.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="achievementId">
        /// The achievement id.
        /// </param>
        public void UpdateAchievementNotification(int userId,
            int achievementId)
        {
            repository.UpdateOnly(
                () => new Activity { Notification = false },
                a => a.UserID == userId && a.AchievementID == achievementId && a.Notification);

            // clear the cached unread counts after the update
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
        }

        /// <summary>
        /// Sets the notifications of moderation actions and decided appeals as read for the user (all of them, or the
        /// ones of an action).
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="actionId">
        /// The moderation action, <c>null</c> for all.
        /// </param>
        public void UpdateModerationNotification(int userId,
            int? actionId = null)
        {
            var updated = actionId.HasValue
                              ? repository.UpdateOnly(
                                  () => new Activity { Notification = false },
                                  a => a.UserID == userId && a.ModerationActionID == actionId.Value && a.Notification)
                              : repository.UpdateOnly(
                                  () => new Activity { Notification = false },
                                  a => a.UserID == userId && a.Notification && ((a.Flags & 131072) == 131072
                                       || (a.Flags & 262144) == 262144));

            if (updated > 0)
            {
                // clear the cached unread counts after the update
                BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
            }
        }

        /// <summary>
        /// Sets all notifications of a topic as read for the user (e.g. when the user opens the topic).
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        public void UpdateTopicNotification(int userId,
            int topicId)
        {
            repository.UpdateOnly(
                () => new Activity { Notification = false },
                a => a.UserID == userId && a.TopicID == topicId && a.Notification);

            // clear the cached unread counts after the update
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
        }

        /// <summary>
        /// Sets all notifications of the user as read (the cached unread counts are not cleared, the caller raises
        /// the <see cref="UpdateUserEvent"/>).
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        public void MarkAllAsRead(int userId)
        {
            repository.UpdateOnly(
                () => new Activity { Notification = false },
                a => a.UserID == userId && a.Notification);
        }

        /// <summary>
        /// Gets the number of unread notifications of the user about replies in watched forums and topics.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// The number of unread notifications.
        /// </returns>
        public int GetUnreadWatchTopics(int userId)
        {
            // -- count Watch Topics
            var countWatchTopicsExpression = OrmLiteConfig.DialectProvider.SqlExpression<Activity>();

            countWatchTopicsExpression.Where(a => a.UserID == userId && a.Notification &&
                                                  ((a.Flags & 8192) == 8192 || (a.Flags & 16384) == 16384)).Select(Sql.Count("1"));

            return repository.DbAccess
                .Execute(db => db.Connection.Single<int>(countWatchTopicsExpression));
        }
    }
}