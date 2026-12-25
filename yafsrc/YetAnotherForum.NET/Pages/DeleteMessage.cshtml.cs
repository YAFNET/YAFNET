/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using System.Threading.Tasks;

namespace YAF.Pages;

using System.Collections.Generic;
using System.Web;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Models;

/// <summary>
/// The Delete Message Page.
/// </summary>
public class DeleteMessageModel : ForumPage
{
    /// <summary>
    /// Gets or sets the topics.
    /// </summary>
    [BindProperty]
    public List<Message> LinkedPosts { get; set; }

    /// <summary>
    /// The author of the message.
    /// </summary>
    private User messageAuthor;

    /// <summary>
    /// Gets the author of the message (shown above the message).
    /// </summary>
    public User MessageAuthor =>
        this.messageAuthor ??= this.PageBoardContext.PageMessage is null
                                   ? null
                                   : this.GetRepository<User>().GetById(this.PageBoardContext.PageMessage.UserID);

    [BindProperty]
    public bool DeleteAllPosts { get; set; } = true;

    [BindProperty]
    public bool EraseMessage { get; set; }

    [BindProperty]
    public string ReasonEditor { get; set; }

    [BindProperty]
    public MessageFlags DeleteMessageFlags { get; set; }

    /// <summary>
    ///   Initializes a new instance of the <see cref = "DeleteMessageModel" /> class.
    /// </summary>
    public DeleteMessageModel()
        : base("DELETEMESSAGE", ForumPages.DeleteMessage)
    {
    }

    /// <summary>
    ///   Gets a value indicating whether CanDeletePost.
    /// </summary>
    public bool CanDeletePost =>
        (!this.PostLocked && !this.PageBoardContext.PageForum.ForumFlags.IsLocked
                          && !this.PageBoardContext.PageTopic.TopicFlags.IsLocked
                          && this.PageBoardContext.PageMessage.UserID == this.PageBoardContext.PageUserID
                          && (!this.PageBoardContext.IsGuest
                              || this.PageBoardContext.PageMessage.IP == this.HttpContext.GetUserRealIPAddress())
         || this.PageBoardContext.ForumModeratorAccess) && this.PageBoardContext.ForumDeleteAccess;

    /// <summary>
    ///   Gets a value indicating whether CanUnDeletePost.
    /// </summary>
    public bool CanUnDeletePost =>
        this.PageBoardContext.PageMessage.MessageFlags.IsDeleted && this.CanDeletePost
                                                                 && (!(this.PageBoardContext.PageMessage.IsModeratorChanged ?? false)
                                                                     || this.PageBoardContext.ForumModeratorAccess);

    /// <summary>
    ///   Gets a value indicating whether PostLocked.
    /// </summary>
    private bool PostLocked {
        get {
            // locked by a moderator
            if (this.PageBoardContext.PageMessage.MessageFlags.IsLocked)
            {
                return true;
            }

            if (this.PageBoardContext.IsAdmin || this.PageBoardContext.BoardSettings.LockPosts <= 0)
            {
                return false;
            }

            // the lock period starts when the post was written, editing does not extend it
            return this.PageBoardContext.PageMessage.Posted.AddDays(this.PageBoardContext.BoardSettings.LockPosts) < DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int? m)
    {
        if (!m.HasValue)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        if (this.PageBoardContext.PageMessage.IsNullOrEmptyField())
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var isModeratorChanged = this.PageBoardContext.PageUserID != this.PageBoardContext.PageMessage.UserID;

        if (!this.PageBoardContext.ForumModeratorAccess && isModeratorChanged)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // the same rules as the delete and restore buttons of the post (e.g. a locked post or topic)
        if (this.PageBoardContext.PageMessage.MessageFlags.IsDeleted ? !this.CanUnDeletePost : !this.CanDeletePost)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // delete message...
        var replies = this.GetRepository<Message>().Replies(this.PageBoardContext.PageMessage.ID);

        if (replies.Count != 0 && (this.PageBoardContext.ForumModeratorAccess || this.PageBoardContext.IsAdmin))
        {
            this.LinkedPosts = replies;
        }

        this.ReasonEditor = this.PageBoardContext.PageMessage.DeleteReason;

        // populate the message preview with the message data-row...
        var messageFlags = this.PageBoardContext.PageMessage.MessageFlags;

        if (this.PageBoardContext.PageMessage.MessageFlags.IsDeleted)
        {
            // Override Delete Flag to show Message if Un-Delete action
            messageFlags.IsDeleted = false;
        }

        this.DeleteMessageFlags = messageFlags;

        // setup page links
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        return this.Page();
    }

    /// <summary>
    /// Delete Message(s)
    /// </summary>
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        // the post was erased in the meantime (e.g. by a moderator)
        if (this.PageBoardContext.PageMessage is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        if (!this.CanDeletePost)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // the options are only shown to moderators (linked posts) and admins (erase), the
        // posted values can not be trusted: users only delete their own post
        var isModerator = this.PageBoardContext.ForumModeratorAccess || this.PageBoardContext.IsAdmin;

        await this.GetRepository<Message>().DeleteAsync(
            this.PageBoardContext.PageForumID,
            this.PageBoardContext.PageMessage.TopicID,
            this.PageBoardContext.PageMessage,
            this.PageBoardContext.PageUserID != this.PageBoardContext.PageMessage.UserID,
            this.ReasonEditor.EncodeToLength(HttpUtility.HtmlEncode, 100),
            this.DeleteAllPosts && isModerator,
            this.EraseMessage && this.PageBoardContext.IsAdmin);

        // the moderation log (not the own post)
        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.DeletePost,
            this.PageBoardContext.PageMessage.UserID,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage.ID,
            this.ReasonEditor);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(this.PageBoardContext.PageMessage.TopicID);

        // If topic has been deleted, redirect to topic list for active forum, else show remaining posts for topic
        // (a topic without a post that is not deleted is not shown, e.g. after its only post was deleted)
        if (topic is null || topic.NumPosts == 0)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Topics,
                new {f = this.PageBoardContext.PageForumID, name = this.PageBoardContext.PageForum.Name});
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new {t = topic.ID, name = topic.TopicName});
    }

    /// <summary>
    /// Restore Message(s).
    /// </summary>
    public async Task<IActionResult> OnPostRestoreAsync()
    {
        // the post was erased in the meantime (e.g. by a moderator)
        if (this.PageBoardContext.PageMessage is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        if (!this.CanUnDeletePost)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // only moderators restore the replies too, they could have been deleted by a moderator
        await this.GetRepository<Message>().RestoreAsync(
            this.PageBoardContext.PageForumID,
            this.PageBoardContext.PageMessage.TopicID,
            this.PageBoardContext.PageMessage,
            this.PageBoardContext.ForumModeratorAccess || this.PageBoardContext.IsAdmin);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.RestorePost,
            this.PageBoardContext.PageMessage.UserID,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage.ID);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new {m = this.PageBoardContext.PageMessage.ID, name = this.PageBoardContext.PageTopic.TopicName});
    }
}