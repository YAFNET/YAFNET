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
using System.Collections;
using System.Collections.Generic;
using System.Text.Json;

using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
/// The values the forum keeps in the session of the current user (read times, multi quotes, the messages of the
/// current page, the last notifications shown...).
/// </summary>
public class SessionService : ISessionService
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SessionService"/> class.
    /// </summary>
    /// <param name="contextAccessor">
    /// The HTTP context accessor (the session of the current request is used).
    /// </param>
    public SessionService(IHttpContextAccessor contextAccessor)
    {
        this.SessionState = contextAccessor.HttpContext.Session;
    }

    /// <summary>
    /// Gets or sets the stored index of the board forums (session value <c>BoardForumsIndex</c>).
    /// </summary>
    /// <value>The index of the board forums.</value>
    public int BoardForumsIndex
    {
        get => this.SessionState.GetData<int>("BoardForumsIndex");

        set => this.SessionState.SetData("BoardForumsIndex", value);
    }

    /// <summary>
    /// Gets or sets the stored forums (session value <c>Forums</c>).
    /// </summary>
    /// <value>The forums.</value>
    public List<ForumRead> Forums
    {
        get => this.SessionState.GetData<List<ForumRead>>("Forums");

        set => this.SessionState.SetData("Forums", value);
    }

    /// <summary>
    /// Gets or sets the messages the user selected for a multi quote.
    /// </summary>
    /// <value>
    /// The multi quote ids.
    /// </value>
    public List<MultiQuote> MultiQuoteIds
    {
        get => this.SessionState.GetData<List<MultiQuote>>("MultiQuoteIds");

        set => this.SessionState.SetData("MultiQuoteIds", value);
    }

    /// <summary>
    ///   Gets or sets the times the user read the forums, by forum id (empty if none are stored).
    /// </summary>
    public Hashtable ForumRead
    {
        get => ReadTimes(this.SessionState.GetData<Hashtable>("forumread"));

        set => this.SessionState.SetData("forumread", value);
    }

    /// <summary>
    ///   Gets or sets the date of the newest pending friend request the user was told about.
    /// </summary>
    public DateTime LastPendingBuddies
    {
        get => this.SessionState.GetString("lastpendingbuddies").IsSet() ? this.SessionState.GetData<DateTime>("lastpendingbuddies") : DateTimeHelper.SqlDbMinTime();

        set => this.SessionState.SetData("lastpendingbuddies", value);
    }

    /// <summary>
    ///   Gets or sets the date of the newest unread private message the user was told about.
    /// </summary>
    public DateTime LastUnreadPrivate
    {
        get => this.SessionState.GetString("lastunreadprivate").IsSet() ? this.SessionState.GetData<DateTime>("lastunreadprivate") : DateTimeHelper.SqlDbMinTime();

        set => this.SessionState.SetData("lastunreadprivate", value);
    }

    /// <summary>
    ///   Gets or sets the date of the last visit of the user (setting the minimum date removes it).
    /// </summary>
    public DateTime? LastVisit
    {
        get => this.SessionState.GetData<DateTime?>("lastvisit");

        set
        {
            if (value == DateTimeHelper.SqlDbMinTime() && this.SessionState.GetData<DateTime?>("lastvisit") != null)
            {
                this.SessionState.Remove("lastvisit");
            }
            else
            {
                this.SessionState.SetData("lastvisit", value);
            }
        }
    }

    /// <summary>
    /// Gets or sets the message the info page shows.
    /// </summary>
    public string InfoMessage
    {
        get => this.SessionState.GetData<string>("InfoMessage");

        set => this.SessionState.SetData("InfoMessage", value);
    }

    /// <summary>
    ///   Gets the collapsed or expanded state of the panels (stored in the session and in cookies).
    /// </summary>
    public IPanelSessionState PanelState => new PanelSessionState();

    /// <summary>
    /// Gets or sets the session of the current request.
    /// </summary>
    public ISession SessionState { get; set; }

    /// <summary>
    /// Gets the data the current page stored for the current user (e.g. the messages of the page).
    /// </summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <returns>The data, or the default of <typeparamref name="T"/> if none is stored.</returns>
    public T GetPageData<T>()
    {
        return this.SessionState.GetData<T>($"PageData_{BoardContext.Current.PageUserID}");
    }

    /// <summary>
    /// Stores data of the current page for the current user.
    /// </summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <param name="newData">The new data.</param>
    public void SetPageData<T>(T newData)
    {
        this.SessionState.SetData($"PageData_{BoardContext.Current.PageUserID}", newData);
    }

    /// <summary>
    /// Removes the stored page data of the current user.
    /// </summary>
    public void ClearPageData()
    {
        this.SessionState.Remove($"PageData_{BoardContext.Current.PageUserID}");
    }

    /// <summary>
    ///   Gets or sets the times the user read the topics, by topic id (empty if none are stored).
    /// </summary>
    public Hashtable TopicRead
    {
        get => ReadTimes(this.SessionState.GetData<Hashtable>("topicread"));

        set => this.SessionState.SetData("topicread", value);
    }

    /// <summary>
    /// Gets the last time the forum was read.
    /// </summary>
    /// <param name="forumId">
    /// This is the ID of the forum you wish to get the last read date from.
    /// </param>
    /// <returns>
    /// The time the forum was last read; the last visit (or the minimum date) if it was not read in this session.
    /// </returns>
    public DateTime GetForumRead(int forumId)
    {
        var t = this.ForumRead;
        if (!t.ContainsKey(forumId))
        {
            return this.LastVisit ?? DateTimeHelper.SqlDbMinTime();
        }

        return (DateTime)t[forumId];
    }

    /// <summary>
    /// Returns the last time that the topicID was read.
    /// </summary>
    /// <param name="topicId">
    /// The topicID you wish to find the DateTime object for.
    /// </param>
    /// <returns>
    /// The time the topic was last read; the last visit (or the minimum date) if it was not read in this session.
    /// </returns>
    public DateTime GetTopicRead(int topicId)
    {
        var t = this.TopicRead;

        if (!t.ContainsKey(topicId))
        {
            return this.LastVisit ?? DateTimeHelper.SqlDbMinTime();
        }

        return (DateTime)t[topicId];
    }

    /// <summary>
    /// Sets the time that the forum was read.
    /// </summary>
    /// <param name="forumId">
    /// The forum ID that was read.
    /// </param>
    /// <param name="date">
    /// The DateTime you wish to set the read to.
    /// </param>
    public void SetForumRead(int forumId, DateTime date)
    {
        var t = this.ForumRead;

        t[forumId] = date;
        this.ForumRead = t;
    }

    /// <summary>
    /// Sets the time that the <paramref name="topicId"/> was read.
    /// </summary>
    /// <param name="topicId">
    /// The topic ID that was read.
    /// </param>
    /// <param name="date">
    /// The DateTime you wish to set the read to.
    /// </param>
    public void SetTopicRead(int topicId, DateTime date)
    {
        var t = this.TopicRead;

        t[topicId] = date;
        this.TopicRead = t;
    }

    /// <summary>
    /// The session stores the read times as json, which turns the forum / topic ids into strings and
    /// the times into json values, this restores the int keys and DateTime values.
    /// </summary>
    /// <param name="stored">The deserialized hashtable.</param>
    /// <returns>The read times by id.</returns>
    private static Hashtable ReadTimes(Hashtable stored)
    {
        if (stored is null)
        {
            return [];
        }

        var readTimes = new Hashtable();

        foreach (DictionaryEntry entry in stored)
        {
            readTimes[entry.Key.ToType<int>()] = entry.Value is JsonElement element
                                                     ? element.GetDateTime()
                                                     : entry.Value.ToType<DateTime>();
        }

        return readTimes;
    }
}
