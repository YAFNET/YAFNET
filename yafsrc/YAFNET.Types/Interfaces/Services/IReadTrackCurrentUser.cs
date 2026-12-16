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

namespace YAF.Types.Interfaces.Services;

using System.Threading.Tasks;

/// <summary>
/// The read tracking of the current user: when forums and topics were read (in the database when the board setting
/// <c>UseReadTrackingByDatabase</c> is on and the user is no guest, otherwise in the session).
/// </summary>
public interface IReadTrackCurrentUser
{
    /// <summary>
    /// Gets the last time the current user read a topic or marked a forum as read.
    /// </summary>
    /// <value>
    /// The last read.
    /// </value>
    DateTime LastRead { get; }

    /// <summary>
    /// Gets the last time that the forum was read or marked as read.
    /// </summary>
    /// <param name="forumId">The forum Id of the Forum</param>
    /// <param name="readTimeOverride">The read time already loaded from the database (e.g. with the forum list); used
    /// instead of a database query when the read tracking is in the database.</param>
    /// <returns>
    /// The read time, or the minimum SQL date when the forum was never read.
    /// </returns>
    DateTime GetForumRead(int forumId, DateTime? readTimeOverride);

    /// <summary>
    /// Gets the last time that the topic was read.
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <param name="readTimeOverride">The read time already loaded from the database (e.g. with the topic list); used
    /// instead of a database query when the read tracking is in the database.</param>
    /// <returns>
    /// The read time, or the minimum SQL date when the topic was never read.
    /// </returns>
    DateTime GetTopicRead(int topicId, DateTime? readTimeOverride);

    /// <summary>
    /// Gets the time the user last opened the topic itself (not the read time of its forum or of the last visit).
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <returns>
    /// The read time, <see langword="null"/> when the user is a guest or never opened the topic.
    /// </returns>
    DateTime? GetTopicVisit(int topicId);

    /// <summary>
    /// Marks the forum as read now.
    /// </summary>
    /// <param name="forumId">
    /// The forum Id of the Forum.
    /// </param>
    void SetForumRead(int forumId);

    /// <summary>
    /// Marks the topic as read now.
    /// </summary>
    /// <param name="topicId">
    /// The topic id to mark read.
    /// </param>
    void SetTopicRead(int topicId);

    /// <summary>
    /// Marks a topic as unread from a post on: the topic counts as read until the given time only. When the forum was
    /// marked as read later, the forum gets the earlier time and its other topics stay read.
    /// </summary>
    /// <param name="forumId">
    /// The forum of the topic.
    /// </param>
    /// <param name="topicId">
    /// The topic.
    /// </param>
    /// <param name="readTime">
    /// The time until the topic is read (the posts after it are unread).
    /// </param>
    void SetTopicUnread(int forumId, int topicId, DateTime readTime);

    /// <summary>
    /// Marks a topic as unread: from a post on (the posts before it stay read) or the whole topic.
    /// </summary>
    /// <param name="forumId">
    /// The forum of the topic.
    /// </param>
    /// <param name="topicId">
    /// The topic.
    /// </param>
    /// <param name="messageId">
    /// The first unread post, without it all posts are unread.
    /// </param>
    /// <returns>
    /// <c>false</c> when the post is not a post of the topic (nothing is changed).
    /// </returns>
    Task<bool> MarkTopicUnreadAsync(int forumId, int topicId, int? messageId);
}