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

namespace YAF.Core.Context;

using System;
using System.Collections.Generic;
using System.Threading;

using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
/// The base class of <see cref="BoardContext"/>: the data of the current user and the current page (forum, topic,
/// permissions), loaded on the first access to <see cref="PageData"/>.
/// </summary>
public abstract class UserPageBase
{
    /// <summary>
    /// Gets or sets a value indicating whether the user and page data (<see cref="PageData"/>) is loaded.
    /// </summary>
    public bool UserPageDataLoaded { get; set; }

    /// <summary>
    /// Gets a value indicating whether the uploads of the user are blocked (a new member).
    /// </summary>
    /// <returns><see langword="true"/> if the user can't upload; always <see langword="false"/> here.</returns>
    protected virtual bool IsUploadBlocked()
    {
        return false;
    }

    /// <summary>
    ///   Gets a value indicating whether the current user can delete own messages in the current forum (True).
    /// </summary>
    public bool ForumDeleteAccess => this.PageData.Item2.Item1.DeleteAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user can download attachments (True).
    /// </summary>
    public bool DownloadAccess => this.PageData.Item2.Item1.DownloadAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user can edit own messages in the current forum (True).
    /// </summary>
    public bool ForumEditAccess => this.PageData.Item2.Item1.EditAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user is a moderator of the current forum (True).
    /// </summary>
    public bool ForumModeratorAccess => this.PageData.Item2.Item1.ModeratorAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user has access to create polls in the current forum (True).
    /// </summary>
    public bool ForumPollAccess => this.PageData.Item2.Item1.PollAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user has post access in the current forum (True).
    /// </summary>
    public bool ForumPostAccess => this.PageData.Item2.Item1.PostAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user has access to create priority topics in the current forum (True).
    /// </summary>
    public bool ForumPriorityAccess => this.PageData.Item2.Item1.PriorityAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user has read access in the current forum (True)
    /// </summary>
    public bool ForumReadAccess => this.PageData.Item2.Item1.ReadAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user has reply access in the current forum (True)
    /// </summary>
    public bool ForumReplyAccess => this.PageData.Item2.Item1.ReplyAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user can upload attachments (True): not a new member when
    ///   new members can not upload.
    /// </summary>
    public bool UploadAccess => this.PageData.Item2.Item1.UploadAccess && !this.IsUploadBlocked();

    /// <summary>
    ///   Gets a value indicating whether the current user has access to vote on polls in the current forum (True).
    /// </summary>
    public bool ForumVoteAccess => this.PageData.Item2.Item1.VoteAccess;

    /// <summary>
    ///   Gets a value indicating whether the current user is in an admin group of the board (True).
    /// </summary>
    public bool IsForumAdmin => this.PageData.Item2.Item1.IsAdmin;

    /// <summary>
    ///   Gets a value indicating whether the current request comes from a search engine crawler (True).
    /// </summary>
    public bool IsCrawler => this.PageData.Item2.Item1.IsCrawler;

    /// <summary>
    ///   Gets a value indicating whether the current user is a forum moderator (mini-admin) (True).
    /// </summary>
    public bool IsForumModerator => this.PageData.Item2.Item1.IsForumModerator;

    /// <summary>
    ///   Gets a value indicating whether the current user is a guest (True).
    /// </summary>
    public bool IsGuest => this.PageData.Item3.IsGuest;

    /// <summary>
    ///   Gets a value indicating whether the current user is a moderator for at least one forum (True);
    /// </summary>
    public bool IsModeratorInAnyForum =>
        this.PageData.Item2.Item1.IsModerator || this.PageData.Item2.Item1.IsModeratorAny;

    /// <summary>
    ///   Gets a value indicating whether the current user is suspended (True).
    /// </summary>
    public bool IsSuspended => this.PageData.Item3.Suspended.HasValue;

    /// <summary>
    ///   Gets a value indicating whether the suspension of the current user has not ended yet
    ///   (an ended suspension is lifted by the next forum page the user opens).
    /// </summary>
    public bool IsSuspendedNow => this.IsSuspended && this.SuspendedUntil > DateTime.UtcNow;

    /// <summary>
    ///   Gets the date of the newest pending friend request to the current user.
    /// </summary>
    public DateTime LastPendingBuddies => this.PageData.Item3.LastPendingBuddies;

    /// <summary>
    ///   Gets the date of the newest unread private message.
    /// </summary>
    public DateTime LastUnreadPrivate => this.PageData.Item3.LastUnreadPrivate;

    /// <summary>
    ///   Gets the number of albums which a user already has
    /// </summary>
    public int NumAlbums => this.PageData.Item3.NumAlbums;

    /// <summary>
    ///   Gets the time of the last post of the current user (for the delay between two posts), null if the user has not posted yet.
    /// </summary>
    public DateTime? LastPosted => this.PageData.Item2.Item1.LastPosted;

    /// <summary>
    ///   Gets or sets the user and page data of the request: the request data, the page load data (permissions,
    ///   user, category, forum, topic and message of the page), the lazy loaded user data and the query data.
    ///   The first get loads the data (<see cref="InitUserAndPage"/>).
    /// </summary>
    public virtual Tuple<UserRequestData, Tuple<PageLoad, User, Category, Forum, Topic, Message>, UserLazyData, PageQueryData> PageData
    {
        get
        {
            if (this.UserPageDataLoaded || !Monitor.TryEnter(this))
            {
                return field;
            }

            try
            {
                if (!this.UserPageDataLoaded)
                {
                    this.InitUserAndPage();
                }
            }
            finally
            {
                Monitor.Exit(this);
            }

            return field;
        }

        set
        {
            field = value;
            this.UserPageDataLoaded = value != null;
        }
    }

    /// <summary>
    ///   Gets the id of the current board.
    /// </summary>
    public int PageBoardID => BoardContext.Current.Get<ControlSettings>().BoardID;

    /// <summary>
    ///   Gets the CategoryID for the current page, or 0 if not in any category
    /// </summary>
    public int PageCategoryID => BoardContext.Current.Settings.CategoryID != 0
                                     ? BoardContext.Current.Settings.CategoryID
                                     : this.PageData.Item4.CategoryID;

    /// <summary>
    /// Gets the category of the current page, or <see langword="null"/> if not in any category.
    /// </summary>
    public Category PageCategory => this.PageData.Item2.Item3;

    /// <summary>
    ///   Gets the ForumID for the current page, or 0 if not in any forum
    /// </summary>
    public int PageForumID => this.PageData.Item4.ForumID;

    /// <summary>
    ///   Gets the forum of the current page, or <see langword="null"/> if not in any forum.
    /// </summary>
    public Forum PageForum => this.PageData.Item2.Item4;

    /// <summary>
    ///   Gets the  TopicID of the current page, or 0 if not in any topic
    /// </summary>
    public int PageTopicID => this.PageData.Item4.TopicID;

    /// <summary>
    ///   Gets the topic of the current page, or <see langword="null"/> if not in any topic.
    /// </summary>
    public Topic PageTopic => this.PageData.Item2.Item5;

    /// <summary>
    /// Gets the message of the current page (the message id of the query), or <see langword="null"/> if there is none.
    /// </summary>
    public Message PageMessage => this.PageData.Item2.Item6;

    /// <summary>
    ///   Gets the UserID of the current user.
    /// </summary>
    public int PageUserID => this.PageData.Item2.Item2.ID;

    /// <summary>
    /// Gets the id of the guest user of the board.
    /// </summary>
    public int GuestUserID => this.PageData.Item2.Item1.GuestUserID;

    /// <summary>
    ///   Gets the number of pending friend requests to the current user.
    /// </summary>
    public int PendingBuddies => this.PageData.Item3.PendingBuddies;

    /// <summary>
    ///   Gets the date (UTC) the current user is suspended until, the current time if the user is not suspended.
    /// </summary>
    public DateTime SuspendedUntil => this.IsSuspended ? this.PageData.Item3.Suspended ?? DateTime.UtcNow : DateTime.UtcNow;

    /// <summary>
    ///   Gets the reason of the suspension of the current user, an empty string if the user is not suspended.
    /// </summary>
    public string SuspendedReason => this.IsSuspended ? this.PageData.Item3.SuspendedReason : string.Empty;

    /// <summary>
    ///   Gets the id of the time zone of the current user.
    /// </summary>
    public string TimeZoneUser => this.PageData.Item3.TimeZoneUser;

    /// <summary>
    /// Gets the time zone of the current user.
    /// </summary>
    /// <value>
    /// The time zone of the current user.
    /// </value>
    public TimeZoneInfo TimeZoneInfoUser => DateTimeHelper.GetTimeZoneInfo(this.TimeZoneUser);

    /// <summary>
    /// Gets the offset of the time zone of the current user to UTC.
    /// </summary>
    /// <value>
    /// The offset of the time zone of the current user.
    /// </value>
    public int TimeZoneUserOffSet => DateTimeHelper.GetTimeZoneOffset(this.PageData.Item3.TimeZoneUser);

    /// <summary>
    /// Gets the number of unread notifications of new topics in a watched forum and replies in a watched topic.
    /// </summary>
    public int WatchTopic => this.PageData.Item3.WatchTopic;

    /// <summary>
    /// Gets the number of unread notifications of thanks the current user received.
    /// </summary>
    public int ReceivedThanks => this.PageData.Item3.ReceivedThanks;

    /// <summary>
    /// Gets the number of unread notifications of mentions of the current user.
    /// </summary>
    public int Mention => this.PageData.Item3.Mention;

    /// <summary>
    /// Gets the number of unread notifications of quotes of posts of the current user.
    /// </summary>
    public int Quoted => this.PageData.Item3.Quoted;

    /// <summary>
    /// Gets the number of unread notifications of unlocked achievements.
    /// </summary>
    public int UnlockedAchievements => this.PageData.Item3.UnlockedAchievements;

    /// <summary>
    /// Gets the number of unread notifications of moderation actions and decided appeals.
    /// </summary>
    public int Moderation => this.PageData.Item3.Moderation;

    /// <summary>
    ///   Gets the number of private messages that are unread
    /// </summary>
    public int UnreadPrivate => this.PageData.Item3.UnreadPrivate;

    /// <summary>
    ///   Gets the number of posts that needs moderating
    /// </summary>
    public int ModeratePosts => this.PageData.Item3.ModeratePosts;

    /// <summary>
    ///   Gets a value indicating whether the current user has friends or friend requests.
    /// </summary>
    public bool UserHasBuddies => this.PageData.Item3.UserHasBuddies;

    /// <summary>
    /// Gets a value indicating whether the current user has private messages (sent or received).
    /// </summary>
    /// <value><c>true</c> if the user has private messages; otherwise, <c>false</c>.</value>
    public bool UserHasPrivateConversations => this.PageData.Item3.UserHasPrivateConversations;

    /// <summary>
    /// Gets the zero based index of the page of the pager (the page number of the query minus one).
    /// </summary>
    /// <value>The index of the page.</value>
    public int PageIndex => this.PageData.Item4.PageIndex > 0 ? this.PageData.Item4.PageIndex - 1 : 0;

    /// <summary>
    /// Gets or sets the page links (breadcrumb).
    /// </summary>
    /// <value>The page links.</value>
    public List<PageLink> PageLinks { get; set; }

    /// <summary>
    /// Checks if the user and page data (<see cref="PageData"/>) is missing.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if <see cref="PageData"/> is <see langword="null"/>.
    /// </returns>
    public bool PageIsNull()
    {
        return this.PageData is null;
    }

    /// <summary>
    /// Loads the user and page data (<see cref="PageData"/>), does nothing here.
    /// </summary>
    protected virtual void InitUserAndPage()
    {
    }
}