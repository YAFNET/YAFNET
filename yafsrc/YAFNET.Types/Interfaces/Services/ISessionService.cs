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

using System.Collections;
using System.Collections.Generic;

using Objects;
using Objects.Model;

/// <summary>
/// The data of the current user that is kept in the session.
/// </summary>
public interface ISessionService
{
    /// <summary>
    /// Gets or sets how many times more forums were loaded on the board index ("show more").
    /// </summary>
    /// <value>The index of the board forums.</value>
    public int BoardForumsIndex { get; set; }

    /// <summary>
    /// Gets or sets the forums of the board index that are loaded step by step ("show more").
    /// </summary>
    /// <value>The forums.</value>
    public List<ForumRead> Forums { get; set; }

    /// <summary>
    /// Gets or sets the messages the user selected to quote together (multi quote).
    /// </summary>
    /// <value>
    /// The multi quote ids.
    /// </value>
    List<MultiQuote> MultiQuoteIds { get; set; }

    /// <summary>
    ///   Gets or sets the read times of the forums (forum id to <see cref="DateTime"/>), when the read tracking is in the
    ///   session.
    /// </summary>
    Hashtable ForumRead { get; set; }

    /// <summary>
    ///   Gets or sets the date of the newest pending buddy request the user was told about.
    /// </summary>
    DateTime LastPendingBuddies { get; set; }

    /// <summary>
    ///   Gets or sets the date of the newest unread private message the user was told about.
    /// </summary>
    DateTime LastUnreadPrivate { get; set; }

    /// <summary>
    ///   Gets or sets the time of the previous visit of the user; setting the minimum SQL date removes it.
    /// </summary>
    DateTime? LastVisit { get; set; }

    /// <summary>
    ///   Gets the collapsed or expanded state of the panels.
    /// </summary>
    IPanelSessionState PanelState { get; }

    /// <summary>
    /// Gets the page data of the current user (e.g. the messages of the paged list a page loaded).
    /// </summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <returns>The data, or the default of <typeparamref name="T"/> when there is none.</returns>
    public T GetPageData<T>();

    /// <summary>
    /// Sets the page data of the current user.
    /// </summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <param name="newData">The new data.</param>
    public void SetPageData<T>(T newData);

    /// <summary>
    /// Clears the page data of the current user.
    /// </summary>
    public void ClearPageData();

    /// <summary>
    ///   Gets or sets the read times of the topics (topic id to <see cref="DateTime"/>), when the read tracking is in the
    ///   session.
    /// </summary>
    Hashtable TopicRead { get; set; }

    /// <summary>
    /// Gets or sets the info message.
    /// </summary>
    string InfoMessage { get; set; }

    /// <summary>
    /// Gets the last time the forum was read.
    /// </summary>
    /// <param name="forumId">
    /// This is the ID of the forum you wish to get the last read date from.
    /// </param>
    /// <returns>
    /// The time the forum was last read, else the last visit, else the minimum SQL date.
    /// </returns>
    DateTime GetForumRead(int forumId);

    /// <summary>
    /// Returns the last time that the topic Id was read.
    /// </summary>
    /// <param name="topicId">
    /// The topicID you wish to find the DateTime object for.
    /// </param>
    /// <returns>
    /// The time the topic was last read, else the last visit, else the minimum SQL date.
    /// </returns>
    DateTime GetTopicRead(int topicId);

    /// <summary>
    /// Sets the time that the forum was read.
    /// </summary>
    /// <param name="forumId">
    /// The forum Id that was read.
    /// </param>
    /// <param name="date">
    /// The DateTime you wish to set the read to.
    /// </param>
    void SetForumRead(int forumId, DateTime date);

    /// <summary>
    /// Sets the time that the <paramref name="topicId"/> was read.
    /// </summary>
    /// <param name="topicId">
    /// The topic Id that was read.
    /// </param>
    /// <param name="date">
    /// The DateTime you wish to set the read to.
    /// </param>
    void SetTopicRead(int topicId, DateTime date);
}