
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

using System.Threading.Tasks;

namespace YAF.Pages;

using Microsoft.AspNetCore.Mvc.Filters;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// Move Message Page
/// </summary>
public class MoveMessageModel : ForumPageRegistered
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public MoveMessageInputModel Input { get; set; }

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

    /// <summary>
    ///   Initializes a new instance of the <see cref = "MoveMessageModel" /> class.
    /// </summary>
    public MoveMessageModel()
        : base("MOVEMESSAGE", ForumPages.MoveMessage)
    {
    }

    /// <summary>
    /// Restrict this page (both the initial GET and all POST handlers) to forum moderators/admins.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageMessage is null || !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        this.PageBoardContext.PageLinks.AddLink(this.GetText("MOVE_MESSAGE"));
    }

    /// <summary>
    /// Handles the Click event of the CreateAndMove control.
    /// </summary>
    public async Task<IActionResult> OnPostCreateAndMoveAsync()
    {
        // checked like the title of other topics
        var subject = this.Get<IBadWordReplace>().Replace((this.Input.TopicSubject ?? string.Empty).Trim());

        if (subject.IsNotSet())
        {
            return this.PageBoardContext.Notify(this.GetText("Empty_Topic"), MessageTypes.warning);
        }

        // the new topic can only be created in a forum the user moderates (of this board)
        if (!await this.CanModerateAsync(this.Input.ForumListSelected))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (subject.Length > 100)
        {
            subject = subject[..100];
        }

        var topicId = await this.GetRepository<Topic>().CreateByMessageAsync(
            this.PageBoardContext.PageMessage.ID,
            this.Input.ForumListSelected,
            subject);

        await this.GetRepository<Message>().MoveAsync(
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage,
            topicId,
            true);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.MovePost,
            this.PageBoardContext.PageMessage.UserID,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage.ID,
            details: subject);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Topics,
            new {f = this.PageBoardContext.PageForumID, name = this.PageBoardContext.PageForum.Name});
    }

    /// <summary>
    /// Handles the Click event of the Move control.
    /// </summary>
    public async Task<IActionResult> OnPostMoveAsync()
    {
        var moveTopicId = this.Input.TopicListSelected;

        var topic = moveTopicId == 0 ? null : await this.GetRepository<Topic>().GetByIdAsync(moveTopicId);

        // a message can only be moved to another topic (not deleted, not the link of a moved topic)
        if (topic is null || topic.ID == this.PageBoardContext.PageTopicID || topic.TopicFlags.IsDeleted
            || topic.TopicMovedID.HasValue)
        {
            return this.PageBoardContext.Notify(this.GetText("NO_TOPIC"), MessageTypes.warning);
        }

        // ... in a forum the user moderates (of this board)
        if (!await this.CanModerateAsync(topic.ForumID))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        await this.GetRepository<Message>().MoveAsync(
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage,
            moveTopicId,
            true);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.MovePost,
            this.PageBoardContext.PageMessage.UserID,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage.ID,
            details: topic.TopicName);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new {m = this.PageBoardContext.PageMessage.ID, name = topic.TopicName});
    }

    /// <summary>
    /// Checks if the current user is moderator (or admin) of the forum.
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <returns>Returns if the user can moderate the forum</returns>
    private Task<bool> CanModerateAsync(int forumId)
    {
        return this.GetRepository<ActiveAccess>().ExistsAsync(
            x => x.UserID == this.PageBoardContext.PageUserID && x.ForumID == forumId &&
                 (x.ModeratorAccess || x.IsAdmin));
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public void OnGet()
    {
        this.Input = new MoveMessageInputModel {
                                        ForumListSelected = this.PageBoardContext.PageForumID
                                    };
    }
}