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
using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// The read tracking of the current user: when the user read the forums and topics, stored in the database
/// (if the board uses the database read tracking and the user is no guest) or in the session.
/// </summary>
public class ReadTrackCurrentUser : IReadTrackCurrentUser, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReadTrackCurrentUser" /> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public ReadTrackCurrentUser(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    ///     Gets the time the user last read anything: the newest read time of a forum or topic in the database, or the
    ///     last visit of the session (the minimum date if there is none).
    /// </summary>
    public DateTime LastRead
    {
        get
        {
            DateTime? lastRead = null;

            if (this.UseDatabaseReadTracking)
            {
                var lastForumRead = this.GetRepository<ForumReadTracking>().Get(t => t.UserID == this.CurrentUserId).MaxBy(t => t.LastAccessDate);

                var lastTopicRead = this.GetRepository<TopicReadTracking>().Get(t => t.UserID == this.CurrentUserId).MaxBy(t => t.LastAccessDate);

                if (lastForumRead != null && lastTopicRead != null)
                {
                    lastRead = lastForumRead.LastAccessDate > lastTopicRead.LastAccessDate ? lastForumRead.LastAccessDate : lastTopicRead.LastAccessDate;
                }
                else
                {
                    if (lastForumRead != null)
                    {
                        lastRead = lastForumRead.LastAccessDate;
                    }
                    else
                    {
                        if (lastTopicRead != null)
                        {
                            lastRead = lastTopicRead.LastAccessDate;
                        }
                    }
                }
            }
            else
            {
                lastRead = this.SessionService.LastVisit;
            }

            return lastRead ?? DateTimeHelper.SqlDbMinTime();
        }
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    ///     Gets the current user id.
    /// </summary>
    protected int CurrentUserId => BoardContext.Current.PageUserID;

    /// <summary>
    ///     Gets a value indicating whether this user is guest.
    /// </summary>
    /// <value>
    ///     <c>true</c> if this user is guest; otherwise, <c>false</c>.
    /// </value>
    protected bool IsGuest => BoardContext.Current.IsGuest;

    /// <summary>
    /// Gets a value indicating whether the read times are stored in the database (the board setting is on and the
    /// user is no guest).
    /// </summary>
    /// <value>
    ///   <c>true</c> if the read times are stored in the database; otherwise, <c>false</c> (session).
    /// </value>
    protected bool UseDatabaseReadTracking => BoardContext.Current.BoardSettings.UseReadTrackingByDatabase && !this.IsGuest;

    /// <summary>
    /// Gets the session service of the request (resolved once, it has the lifetime of the request like this
    /// service; the forum index reads the last visit for every forum).
    /// </summary>
    private ISessionService SessionService => field ??= this.Get<ISessionService>();

    /// <summary>
    ///     Gets the time the user last read a forum.
    /// </summary>
    /// <param name="forumId">The forum ID of the Forum</param>
    /// <param name="readTimeOverride">The read time to use instead of the one in the database (e.g. already loaded with a list); not used with the session read tracking.</param>
    /// <returns>
    ///     The read time; with the session read tracking the last read time if the forum was not read; the minimum date if there is none.
    /// </returns>
    public DateTime GetForumRead(int forumId, DateTime? readTimeOverride)
    {
        DateTime? readTime;

        if (this.UseDatabaseReadTracking)
        {
            readTime = readTimeOverride ?? this.GetRepository<ForumReadTracking>().LastRead(this.CurrentUserId, forumId);
        }
        else
        {
            readTime = this.GetSessionForumRead(forumId) ?? this.LastRead;
        }

        return readTime ?? DateTimeHelper.SqlDbMinTime();
    }

    /// <summary>
    ///     Gets the time the user last read a topic.
    /// </summary>
    /// <param name="topicId">The topicID you wish to find the DateTime object for.</param>
    /// <param name="readTimeOverride">The read time to use instead of the one in the database (e.g. already loaded with a list); not used with the session read tracking.</param>
    /// <returns>
    ///     The read time; with the session read tracking the last read time if the topic was not read; the minimum date if there is none.
    /// </returns>
    public DateTime GetTopicRead(int topicId, DateTime? readTimeOverride)
    {
        DateTime? readTime;

        if (this.UseDatabaseReadTracking)
        {
            readTime = readTimeOverride ?? this.GetRepository<TopicReadTracking>().LastRead(this.CurrentUserId, topicId);
        }
        else
        {
            readTime = this.GetSessionTopicRead(topicId) ?? this.LastRead;
        }

        return readTime ?? DateTimeHelper.SqlDbMinTime();
    }

    /// <summary>
    /// Gets the time the user last opened the topic itself (not the read time of its forum or of the last visit).
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <returns>
    /// The read time, <see langword="null"/> when the user is a guest or never opened the topic.
    /// </returns>
    public DateTime? GetTopicVisit(int topicId)
    {
        if (this.IsGuest)
        {
            return null;
        }

        return this.UseDatabaseReadTracking
                   ? this.GetRepository<TopicReadTracking>().LastRead(this.CurrentUserId, topicId)
                   : this.GetSessionTopicRead(topicId);
    }

    /// <summary>
    ///     Marks a forum as read now.
    /// </summary>
    /// <param name="forumId">The forum ID of the Forum</param>
    public void SetForumRead(int forumId)
    {
        if (this.UseDatabaseReadTracking)
        {
            this.GetRepository<ForumReadTracking>().AddOrUpdate(this.CurrentUserId, forumId);
        }
        else
        {
            this.SessionService.SetForumRead(forumId, DateTime.UtcNow);
        }
    }

    /// <summary>
    ///     Marks a topic as read now.
    /// </summary>
    /// <param name="topicId">The topic id to mark read.</param>
    public void SetTopicRead(int topicId)
    {
        if (this.UseDatabaseReadTracking)
        {
            this.GetRepository<TopicReadTracking>().AddOrUpdate(this.CurrentUserId, topicId);
        }
        else
        {
            this.SessionService.SetTopicRead(topicId, DateTime.UtcNow);
        }
    }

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
    public void SetTopicUnread(int forumId, int topicId, DateTime readTime)
    {
        if (this.IsGuest)
        {
            return;
        }

        // a topic is read until the later time of the topic and of its forum
        var forumRead = this.GetForumRead(forumId, null);

        if (forumRead > readTime)
        {
            // the other topics with posts between the two times were read with the forum, they stay read
            var keepRead = this.GetRepository<Topic>()
                .Get(t => t.ForumID == forumId && t.ID != topicId && t.LastPosted > readTime && t.LastPosted <= forumRead)
                .Select(t => t.ID)
                .ToList();

            if (this.UseDatabaseReadTracking)
            {
                this.GetRepository<TopicReadTracking>().KeepRead(this.CurrentUserId, keepRead, forumRead);
                this.GetRepository<ForumReadTracking>().SetLastRead(this.CurrentUserId, forumId, readTime);
            }
            else
            {
                keepRead.Where(id => this.GetTopicRead(id, null) < forumRead).ToList()
                    .ForEach(id => this.SessionService.SetTopicRead(id, forumRead));

                this.SessionService.SetForumRead(forumId, readTime);
            }
        }

        if (this.UseDatabaseReadTracking)
        {
            this.GetRepository<TopicReadTracking>().SetLastRead(this.CurrentUserId, topicId, readTime);
        }
        else
        {
            this.SessionService.SetTopicRead(topicId, readTime);
        }
    }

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
    /// False when the post is not a post of the topic (nothing is changed).
    /// </returns>
    public async Task<bool> MarkTopicUnreadAsync(int forumId, int topicId, int? messageId)
    {
        var messages = this.GetRepository<Message>();

        DateTime? readTime;

        if (messageId.HasValue)
        {
            var message = await messages.GetSingleAsync(x => x.ID == messageId.Value && x.TopicID == topicId);

            if (message is null)
            {
                return false;
            }

            var posted = message.Posted;

            // the posts before it stay read (posts of the same second: MySQL saves whole seconds)
            readTime = await messages.DbAccess.ExecuteAsync(
                           db => db.ScalarAsync<Message, DateTime?>(
                               x => Sql.Max(x.Posted),
                               x => x.TopicID == topicId && x.Posted < posted)) ?? posted.AddSeconds(-1);
        }
        else
        {
            var first = await messages.DbAccess.ExecuteAsync(
                db => db.ScalarAsync<Message, DateTime?>(x => Sql.Min(x.Posted), x => x.TopicID == topicId));

            if (first is null)
            {
                return false;
            }

            readTime = first.Value.AddSeconds(-1);
        }

        this.SetTopicUnread(forumId, topicId, readTime.Value);

        return true;
    }

    /// <summary>
    /// Gets the read time of a forum from the session (when the read tracking is kept in the session).
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <returns>
    /// The read time, null if the forum was not read in the session.
    /// </returns>
    private DateTime? GetSessionForumRead(int forumId)
    {
        var forumReadHashtable = this.SessionService.ForumRead;

        if (forumReadHashtable != null && forumReadHashtable.ContainsKey(forumId))
        {
            return forumReadHashtable[forumId].ToType<DateTime>();
        }

        return null;
    }

    /// <summary>
    ///     Gets the read time of a topic from the session (when the read tracking is kept in the session).
    /// </summary>
    /// <param name="topicId">The topic id.</param>
    /// <returns>
    ///     The read time, <see langword="null"/> if the topic was not read in the session.
    /// </returns>
    private DateTime? GetSessionTopicRead(int topicId)
    {
        var topicReadHashtable = this.SessionService.TopicRead;

        if (topicReadHashtable != null && topicReadHashtable.ContainsKey(topicId))
        {
            return topicReadHashtable[topicId].ToType<DateTime>();
        }

        return null;
    }
}