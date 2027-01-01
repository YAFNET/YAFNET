/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Pages.Moderate;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// Moderating Page for Unapproved Posts.
/// </summary>
public class UnapprovedPostsModel : ModerateForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnapprovedPostsModel"/> class.
    /// </summary>
    public UnapprovedPostsModel()
        : base("MODERATE_FORUM", ForumPages.Moderate_UnapprovedPosts)
    {
    }

    /// <summary>
    /// Gets or sets the messages.
    /// </summary>
    public List<Tuple<Topic, Message, User>> Messages { get; set; }

    /// <summary>
    /// Only moderators of the forum and admins, and the forum must exist (the page failed without a forum).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        base.OnPageHandlerExecuting(context);

        if (context.Result is null && this.PageBoardContext.PageForum is null)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        // moderation index
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MODERATE_DEFAULT", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Moderate_Moderate));

        // current page (the page links are created before the checks of the page, the forum can be missing)
        if (this.PageBoardContext.PageForum is not null)
        {
            this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageForum.Name);
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    /// <param name="f">
    /// The forum Id.
    /// </param>
    public Task<IActionResult> OnGetAsync(int f)
    {
        // bind data
        return this.BindDataAsync();
    }

    /// <summary>
    /// Delete message
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    public async Task<IActionResult> OnPostDeleteAsync(int messageId, int topicId)
    {
        var message = await this.GetForumMessageAsync(messageId);

        if (message is null)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // approved by another moderator in the meantime: the post is no longer in the queue and stays
        if (message.MessageFlags.IsApproved)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
        }

        await this.DeleteMessageAsync(message);

        // tell user message was deleted
        this.PageBoardContext.SessionNotify(this.GetText("DELETED"), MessageTypes.info);

        // redirect: the notice shows at once and a reload does not send the form again
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// approve post
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    public async Task<IActionResult> OnPostApproveAsync(int messageId)
    {
        var message = await this.GetForumMessageAsync(messageId);

        if (message is null)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // approved once (by another moderator, the button sent twice): the post would be counted
        // and the users notified again
        if (!await this.ApproveMessageAsync(message))
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
        }

        // tell user message was approved
        this.PageBoardContext.SessionNotify(this.GetText("APPROVED"), MessageTypes.success);

        // redirect: the notice shows at once and a reload does not send the form again
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// Approves the selected posts.
    /// </summary>
    /// <param name="selected">The ids of the selected posts.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostApproveSelectedAsync(int[] selected)
    {
        var messages = await this.GetForumMessagesAsync(selected);

        if (messages.Count == 0)
        {
            this.PageBoardContext.SessionNotify(this.GetText("NOTHING_SELECTED"), MessageTypes.warning);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
        }

        var approved = 0;

        foreach (var message in messages)
        {
            if (await this.ApproveMessageAsync(message))
            {
                approved++;
            }
        }

        this.PageBoardContext.SessionNotify(this.GetTextFormatted("APPROVED_COUNT", approved), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// Deletes the selected posts.
    /// </summary>
    /// <param name="selected">The ids of the selected posts.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteSelectedAsync(int[] selected)
    {
        var messages = await this.GetForumMessagesAsync(selected);

        if (messages.Count == 0)
        {
            this.PageBoardContext.SessionNotify(this.GetText("NOTHING_SELECTED"), MessageTypes.warning);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
        }

        foreach (var message in messages)
        {
            await this.DeleteMessageAsync(message);
        }

        this.PageBoardContext.SessionNotify(this.GetTextFormatted("DELETED_COUNT", messages.Count), MessageTypes.info);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_UnapprovedPosts, new { f = this.PageBoardContext.PageForumID });
    }

    /// <summary>
    /// Gets a value indicating whether the IP addresses of the posts are shown.
    /// </summary>
    public bool ShowIPs => this.PageBoardContext.IsAdmin || this.PageBoardContext.BoardSettings.AllowModeratorsViewIPs;

    /// <summary>
    /// Approves a post: it is counted, the mentioned users and the users who watch the topic are notified.
    /// </summary>
    /// <param name="message">The post.</param>
    /// <returns>Whether it was approved now (false: it was approved before).</returns>
    private async Task<bool> ApproveMessageAsync(Message message)
    {
        if (message.MessageFlags.IsApproved)
        {
            return false;
        }

        await this.GetRepository<Message>().ApproveAsync(message.ID, this.PageBoardContext.PageForumID);

        // the mentioned and quoted users are notified now (like for a post that doesn't need the approval)
        var author = await this.GetRepository<User>().GetByIdAsync(message.UserID);

        if (author is not null && !author.UserFlags.IsGuest && author.Activity)
        {
            MentionHelper.NotifyMentionedAndQuotedUsers(
                message.MessageText,
                this.PageBoardContext.PageForumID,
                message.TopicID,
                message.ID,
                message.UserID);
        }

        // send notification to watching users...
        await this.Get<ISendNotification>().ToWatchingUsersAsync(message.ID);

        return true;
    }

    /// <summary>
    /// Deletes a post (with its topic when it is the first post).
    /// </summary>
    /// <param name="message">The post.</param>
    /// <returns>A task.</returns>
    private Task DeleteMessageAsync(Message message)
    {
        return this.GetRepository<Message>().DeleteAsync(
            this.PageBoardContext.PageForumID,
            message.TopicID,
            message,
            true,
            string.Empty,
            true,
            true);
    }

    /// <summary>
    /// Gets the unapproved posts of the moderated forum with the ids (sent by the client).
    /// </summary>
    /// <param name="ids">The ids.</param>
    /// <returns>The posts.</returns>
    private async Task<List<Message>> GetForumMessagesAsync(int[] ids)
    {
        var list = new List<Message>();

        foreach (var id in (ids ?? []).Distinct().Take(500))
        {
            var message = await this.GetForumMessageAsync(id);

            if (message is { MessageFlags.IsApproved: false })
            {
                list.Add(message);
            }
        }

        return list;
    }

    /// <summary>
    /// Format message.
    /// </summary>
    /// <param name="item">
    /// The item.
    /// </param>
    /// <returns>
    /// Formatted string with escaped HTML markup and formatted.
    /// </returns>
    public async Task<string> FormatMessageAsync(Tuple<Topic, Message, User> item)
    {
        if (item.Item2.MessageFlags.NotFormatted)
        {
            // just encode it for HTML output
            return this.HtmlEncode(item.Item2.MessageText);
        }

        // fully format message
        return await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
            item.Item2.MessageText,
            item.Item2.ID,
            item.Item2.UserID,
            item.Item2.IsModeratorChanged.Value,
            messageFlags: item.Item2.MessageFlags);
    }

    /// <summary>
    /// Bind data for this control.
    /// </summary>
    private async Task<IActionResult> BindDataAsync()
    {
        // the forum the moderator access was checked for (the forum id of the address can be another one)
        var forumId = this.PageBoardContext.PageForumID;

        // get reported posts for this forum
        var messages = await this.GetRepository<Message>().UnapprovedAsync(forumId);

        if (messages.NullOrEmpty())
        {
            // nope -- redirect back to the moderate main...
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_Moderate);
        }

        this.Messages = messages;

        return this.Page();
    }

    /// <summary>
    /// Gets the message, only when it is a message of the moderated forum (the id is sent by the client).
    /// </summary>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>Returns the message or null</returns>
    private async Task<Message> GetForumMessageAsync(int messageId)
    {
        var message = await this.GetRepository<Message>().GetByIdAsync(messageId);

        if (message is null)
        {
            return null;
        }

        var topic = await this.GetRepository<Topic>().GetByIdAsync(message.TopicID);

        return topic?.ForumID == this.PageBoardContext.PageForumID ? message : null;
    }
}
