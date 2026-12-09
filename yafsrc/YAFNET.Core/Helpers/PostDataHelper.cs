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

namespace YAF.Core.Helpers;

using System;

using YAF.Types.Objects.Model;

/// <summary>
/// The state of a post in a topic and what the current user can do with it (edit, delete, reply, ...).
/// </summary>
public class PostDataHelperWrapper
{
    /// <summary>
    /// The flags of the forum of the post.
    /// </summary>
    private ForumFlags forumFlags;

    /// <summary>
    /// The flags of the post.
    /// </summary>
    private MessageFlags messageFlags;

    /// <summary>
    /// The flags of the topic of the post.
    /// </summary>
    private TopicFlags topicFlags;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostDataHelperWrapper"/> class.
    /// </summary>
    public PostDataHelperWrapper()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PostDataHelperWrapper"/> class.
    /// </summary>
    /// <param name="dataRow">
    /// The post.
    /// </param>
    public PostDataHelperWrapper(PagedMessage dataRow)
        : this()
    {
        this.DataRow = dataRow;
    }

    /// <summary>
    /// Gets or sets the post. Setting it reads the flags of the post, its topic and its forum.
    /// </summary>
    public PagedMessage DataRow {
        get;

        set {
            field = value;

            // get all flags for forum, topic and message
            if (field != null)
            {
                this.forumFlags = new ForumFlags(field.ForumFlags);
                this.topicFlags = new TopicFlags(field.TopicFlags);
                this.messageFlags = new MessageFlags(field.Flags);
            }
            else
            {
                this.forumFlags = new ForumFlags(0);
                this.topicFlags = new TopicFlags(0);
                this.messageFlags = new MessageFlags(0);
            }
        }
    }

    /// <summary>
    /// Gets the user id of the author.
    /// </summary>
    public int UserId => this.DataRow.UserID;

    /// <summary>
    /// Gets a value indicating whether the post was written by a guest.
    /// </summary>
    public bool IsGuest => this.DataRow.IsGuest;

    /// <summary>
    /// Gets the message identifier.
    /// </summary>
    /// <value>
    /// The message identifier.
    /// </value>
    public int MessageId => this.DataRow?.MessageID ?? 0;

    /// <summary>
    /// Gets the topic identifier.
    /// </summary>
    /// <value>
    /// The topic identifier.
    /// </value>
    public int TopicId => this.DataRow?.TopicID ?? 0;

    /// <summary>
    /// IsLocked flag should only be used for "ghost" posts such as the
    /// Sponsor post that isn't really there.
    /// </summary>
    public bool IsLocked => this.messageFlags is { IsLocked: true };

    /// <summary>
    /// Gets a value indicating whether the current user can thank the post (it is not the own post).
    /// </summary>
    public bool CanThankPost => this.DataRow.UserID != BoardContext.Current.PageUserID;

    /// <summary>
    /// Gets a value indicating whether the current user can edit the post: the author (a guest from the same IP
    /// address) while the post, topic and forum are not locked, or a moderator, with the edit access of the forum;
    /// or anybody who can edit it as wiki post.
    /// </summary>
    public bool CanEditPost =>
        (!this.PostLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked &&
         (this.UserId == BoardContext.Current.PageUserID && !this.DataRow.IsGuest || this.DataRow.IsGuest &&
          this.DataRow.IP == BoardContext.Current.Get<IHttpContextAccessor>().HttpContext
              .GetUserRealIPAddress()) || BoardContext.Current.ForumModeratorAccess) &&
        BoardContext.Current.ForumEditAccess
        || WikiPostHelper.CanEditAsWiki(BoardContext.Current, this.messageFlags, this.topicFlags, this.forumFlags);

    /// <summary>
    /// Gets a value indicating whether the post is a wiki post.
    /// </summary>
    public bool PostIsWiki => this.messageFlags.IsWiki;

    /// <summary>
    /// Gets a value indicating whether the current user can make the post a wiki post or a normal post again.
    /// </summary>
    public bool CanChangeWiki => WikiPostHelper.CanChangeWiki(BoardContext.Current, this.UserId, this.messageFlags);

    /// <summary>
    /// Gets a value indicating whether the post is locked: it is locked explicitly, or (not for admins) it is older
    /// than the days of the <c>LockPosts</c> board setting.
    /// </summary>
    public bool PostLocked
    {
        get
        {
            // post is explicitly locked
            if (this.messageFlags.IsLocked)
            {
                return true;
            }

            // there is auto-lock period defined
            if (BoardContext.Current.IsAdmin || BoardContext.Current.BoardSettings.LockPosts <= 0)
            {
                return false;
            }

            // the lock period starts when the post was written, editing does not extend it
            return this.DataRow.Posted.AddDays(BoardContext.Current.BoardSettings.LockPosts) < DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Gets a value indicating whether Post is Deleted.
    /// </summary>
    public bool PostDeleted => this.messageFlags.IsDeleted;

    /// <summary>
    /// Gets a value indicating whether the post is marked as the answer of the topic.
    /// </summary>
    public bool PostIsAnswer => this.messageFlags.IsAnswer;

    /// <summary>
    /// Gets a value indicating whether the current user can attach files to the post: the author while the post,
    /// topic and forum are not locked, or a moderator, with the upload access of the forum.
    /// </summary>
    public bool CanAttach =>
        (!this.PostLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked &&
         this.UserId == BoardContext.Current.PageUserID || BoardContext.Current.ForumModeratorAccess) &&
        BoardContext.Current.UploadAccess;

    /// <summary>
    /// Gets a value indicating whether the current user can delete the post: the author (a guest from the same IP
    /// address) while the post, topic and forum are not locked, or a moderator, with the delete access of the forum.
    /// </summary>
    public bool CanDeletePost =>
        (!this.PostLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked &&
         (this.UserId == BoardContext.Current.PageUserID && !this.DataRow.IsGuest || this.DataRow.IsGuest &&
          this.DataRow.IP == BoardContext.Current.Get<IHttpContextAccessor>().HttpContext
              .GetUserRealIPAddress()) || BoardContext.Current.ForumModeratorAccess) &&
        BoardContext.Current.ForumDeleteAccess;

    /// <summary>
    /// Gets a value indicating whether the current user can restore the deleted post: a user who can delete it,
    /// a post deleted by a moderator only a moderator.
    /// </summary>
    public bool CanUnDeletePost =>
        this.PostDeleted && this.CanDeletePost
                         && (!this.DataRow.IsModeratorChanged || BoardContext.Current.ForumModeratorAccess);

    /// <summary>
    /// Gets a value indicating whether the current user can reply to the post: the post, topic and forum are not
    /// locked (moderators also when they are), with the reply access of the forum.
    /// </summary>
    public bool CanReply =>
        (!this.messageFlags.IsLocked && !this.forumFlags.IsLocked && !this.topicFlags.IsLocked ||
         BoardContext.Current.ForumModeratorAccess) && BoardContext.Current.ForumReplyAccess;
}