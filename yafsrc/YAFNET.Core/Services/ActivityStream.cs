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

namespace YAF.Core.Services;

using System;

using YAF.Types.Models;

/// <summary>
/// Adds the entries of the activity stream of the users (their own posts, thanks, friends) and their
/// notifications (mentions, quotes, thanks, replies in watched topics and forums, achievements).
/// </summary>
public class ActivityStream : IActivityStream, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityStream"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public ActivityStream(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; protected set; }

    /// <summary>
    /// Adds a new topic to the activity stream of its author (no notification).
    /// </summary>
    /// <param name="user">
    /// The author of the topic.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title (not used).
    /// </param>
    /// <param name="message">
    /// The message (not used).
    /// </param>
    public void AddTopicToStream(User user, int topicId, int messageId, string topicTitle, string message)
    {
        var flags = new ActivityFlags { CreatedTopic = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = false,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));
    }

    /// <summary>
    /// Adds a reply to the activity stream of its author (no notification).
    /// </summary>
    /// <param name="user">
    /// The author of the reply.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title (not used).
    /// </param>
    /// <param name="message">
    /// The message (not used).
    /// </param>
    public void AddReplyToStream(User user, int topicId, int messageId, string topicTitle, string message)
    {
        var flags = new ActivityFlags { CreatedReply = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = false,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));
    }

    /// <summary>
    /// Adds the notification of a new topic in a forum the user watches and clears the cached lazy data
    /// (notification count) of the user.
    /// </summary>
    /// <param name="user">
    /// The user who watches the forum.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title (not used).
    /// </param>
    /// <param name="message">
    /// The message (not used).
    /// </param>
    /// <param name="fromUserId">
    /// The id of the author of the topic.
    /// </param>
    public void AddWatchTopicToStream(User user, int topicId, int messageId, string topicTitle, string message, int fromUserId)
    {
        var flags = new ActivityFlags { WatchForumReply = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        // the notification count of the user is in the cached lazy data
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, user.ID));
    }

    /// <summary>
    /// Adds the notification of a reply in a topic the user watches and clears the cached lazy data
    /// (notification count) of the user.
    /// </summary>
    /// <param name="user">
    /// The user who watches the topic.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title (not used).
    /// </param>
    /// <param name="message">
    /// The message (not used).
    /// </param>
    /// <param name="fromUserId">
    /// The id of the author of the reply.
    /// </param>
    public void AddWatchReplyToStream(User user, int topicId, int messageId, string topicTitle, string message, int fromUserId)
    {
        var flags = new ActivityFlags { WatchTopicReply = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = user.ID,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        // the notification count of the user is in the cached lazy data
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, user.ID));
    }

    /// <summary>
    /// Adds the notification of a mention of a user in a message.
    /// </summary>
    /// <param name="userId">
    /// The id of the mentioned user.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The id of the author of the message.
    /// </param>
    public void AddMentionToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        var flags = new ActivityFlags { WasMentioned = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = userId,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        var user = this.GetRepository<User>().GetById(userId);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        this.Get<IDataCache>().Remove(
            string.Format(Constants.Cache.ActiveUserLazyData, userId));
    }

    /// <summary>
    /// Adds the notification of a quote of a message of the user.
    /// </summary>
    /// <param name="userId">
    /// The id of the user whose message was quoted.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The id of the user who quoted the message.
    /// </param>
    public void AddQuotingToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        var flags = new ActivityFlags { WasQuoted = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = userId,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        var user = this.GetRepository<User>().GetById(userId);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        this.Get<IDataCache>().Remove(
            string.Format(Constants.Cache.ActiveUserLazyData, userId));
    }

    /// <summary>
    /// Adds the notification of thanks the user received for a message.
    /// </summary>
    /// <param name="userId">
    /// The id of the user who received the thanks.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The id of the user who gave the thanks.
    /// </param>
    public void AddThanksReceivedToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        var flags = new ActivityFlags { ReceivedThanks = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = userId,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        var user = this.GetRepository<User>().GetById(userId);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        this.Get<IDataCache>().Remove(
            string.Format(Constants.Cache.ActiveUserLazyData, userId));
    }

    /// <summary>
    /// Adds the thanks a user gave for a message to the activity stream of the user (no notification).
    /// </summary>
    /// <param name="userId">
    /// The id of the user who gave the thanks.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The id of the author of the thanked message.
    /// </param>
    public void AddThanksGivenToStream(int userId, int topicId, int messageId, int fromUserId)
    {
        var flags = new ActivityFlags { GivenThanks = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               FromUserID = fromUserId,
                               TopicID = topicId,
                               MessageID = messageId,
                               UserID = userId,
                               Notification = false,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);
    }

    /// <summary>
    /// Adds a new friendship to the activity stream of a user (no notification).
    /// </summary>
    /// <param name="userId">The id of the user whose stream gets the entry.</param>
    /// <param name="fromUserId">The id of the new friend.</param>
    public void AddBecomeFriendsToStream(int userId, int fromUserId)
    {
        var flags = new ActivityFlags { BecomeFriends = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               FromUserID = fromUserId,
                               UserID = userId,
                               Notification = false,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);
    }

    /// <summary>
    /// Adds the notification of an unlocked achievement.
    /// </summary>
    /// <param name="user">The user who has unlocked the achievement.</param>
    /// <param name="achievementId">The achievement id.</param>
    public void AddAchievementToStream(User user, int achievementId)
    {
        var flags = new ActivityFlags { UnlockedAchievement = true };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               AchievementID = achievementId,
                               UserID = user.ID,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, user.ID));
    }

    /// <summary>
    /// Adds the notification of a moderation action about the user, or of the decision of the appeal of the user
    /// (without the moderator: the board decides whether the members see the names of the moderators).
    /// </summary>
    /// <param name="user">The user the action concerns.</param>
    /// <param name="action">The moderation action.</param>
    /// <param name="decided">The appeal was decided (<c>false</c>: a moderator did something).</param>
    public void AddModerationToStream(User user, ModerationAction action, bool decided)
    {
        var flags = new ActivityFlags { ModerationAction = !decided, AppealDecided = decided };

        var activity = new Activity
                           {
                               Flags = flags.BitValue,
                               ModerationActionID = action.ID,
                               TopicID = action.TopicID,
                               MessageID = action.MessageID,
                               UserID = user.ID,
                               Notification = true,
                               Created = DateTime.UtcNow
                           };

        this.GetRepository<Activity>().Insert(activity);

        this.Get<IRaiseEvent>().Raise(new ActivityNotificationEvent(user.Name));

        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, user.ID));
    }
}