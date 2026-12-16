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

namespace YAF.Types.Interfaces;

using YAF.Types.Models;

/// <summary>
/// Adds the activities and notifications of the users (the activity stream of the profile and the notification menu).
/// </summary>
public interface IActivityStream
{
    /// <summary>
    /// Adds a new topic of the user to the activity stream of the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title (not stored).
    /// </param>
    /// <param name="message">
    /// The message (not stored).
    /// </param>
    void AddTopicToStream(User user, int topicId, int messageId, string topicTitle, string message);

    /// <summary>
    /// Adds the notification of a reply in a watched topic.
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
    /// The topic title (not stored).
    /// </param>
    /// <param name="message">
    /// The message (not stored).
    /// </param>
    /// <param name="fromUserId">
    /// The id of the author of the reply.
    /// </param>
    void AddWatchReplyToStream(User user, int topicId, int messageId, string topicTitle, string message, int fromUserId);

    /// <summary>
    /// Adds the notification of a new topic in a watched forum.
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
    /// The topic title (not stored).
    /// </param>
    /// <param name="message">
    /// The message (not stored).
    /// </param>
    /// <param name="fromUserId">
    /// The id of the author of the topic.
    /// </param>
    void AddWatchTopicToStream(User user, int topicId, int messageId, string topicTitle, string message, int fromUserId);

    /// <summary>
    /// Adds a reply of the user to the activity stream of the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="topicId">
    /// The topic unique identifier.
    /// </param>
    /// <param name="messageId">
    /// The message unique identifier.
    /// </param>
    /// <param name="topicTitle">
    /// The topic title (not stored).
    /// </param>
    /// <param name="message">
    /// The message (not stored).
    /// </param>
    void AddReplyToStream(User user, int topicId, int messageId, string topicTitle, string message);

    /// <summary>
    /// Adds the notification that the user was mentioned in a message.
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
    void AddMentionToStream(int userId, int topicId, int messageId, int fromUserId);

    /// <summary>
    /// Adds the notification that a message of the user was quoted.
    /// </summary>
    /// <param name="userId">
    /// The id of the quoted user.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The id of the message with the quote.
    /// </param>
    /// <param name="fromUserId">
    /// The id of the user who quoted.
    /// </param>
    void AddQuotingToStream(int userId, int topicId, int messageId, int fromUserId);

    /// <summary>
    /// Adds the notification that the user received a reaction (thanks) to a message.
    /// </summary>
    /// <param name="userId">
    /// The id of the author of the message.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="fromUserId">
    /// The id of the user who reacted.
    /// </param>
    void AddThanksReceivedToStream(int userId, int topicId, int messageId, int fromUserId);

    /// <summary>
    /// Adds a given reaction (thanks) to the activity stream of the user (no notification).
    /// </summary>
    /// <param name="userId">
    /// The id of the user who reacted.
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
    void AddThanksGivenToStream(int userId, int topicId, int messageId, int fromUserId);

    /// <summary>
    /// Adds to the activity stream of the user that the user and the other user became buddies.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="fromUserId">The id of the other user.</param>
    void AddBecomeFriendsToStream(int userId, int fromUserId);

    /// <summary>
    /// Adds the notification of an unlocked achievement.
    /// </summary>
    /// <param name="user">The user who has unlocked the achievement.</param>
    /// <param name="achievementId">The achievement id.</param>
    void AddAchievementToStream(User user, int achievementId);

    /// <summary>
    /// Adds the notification of a moderation action about the user, or of the decision of the appeal of the user.
    /// </summary>
    /// <param name="user">The user the action concerns.</param>
    /// <param name="action">The moderation action.</param>
    /// <param name="decided">The appeal was decided (<c>false</c>: a moderator did something).</param>
    void AddModerationToStream(User user, ModerationAction action, bool decided);
}