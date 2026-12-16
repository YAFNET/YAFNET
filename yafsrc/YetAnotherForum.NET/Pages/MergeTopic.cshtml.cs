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

namespace YAF.Pages;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Filters;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// The Merge Topic page: a moderator merges the topic into another topic.
/// </summary>
public class MergeTopicModel : ForumPageRegistered
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MergeTopicModel"/> class.
    /// </summary>
    public MergeTopicModel()
        : base("MERGETOPIC", ForumPages.MergeTopic)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public MergeTopicInputModel Input { get; set; } = new();

    /// <summary>
    /// Gets the starter of the topic.
    /// </summary>
    public User Starter => field ??= this.GetRepository<User>().GetById(this.PageBoardContext.PageTopic.UserID);

    /// <summary>
    /// Only the moderators of the forum can merge its topics (not the links of moved topics).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageTopic is null || this.PageBoardContext.PageTopic.TopicMovedID.HasValue
                                                    || !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"));
    }

    /// <summary>
    /// Shows the page.
    /// </summary>
    public void OnGet()
    {
        this.Input = new MergeTopicInputModel
        {
            ForumListSelected = this.PageBoardContext.PageForumID,
            LeavePointer = this.PageBoardContext.BoardSettings.ShowMoved
        };
    }

    /// <summary>
    /// Merges the topic into the selected topic.
    /// </summary>
    /// <returns>The other topic.</returns>
    public async Task<IActionResult> OnPostMergeAsync()
    {
        var source = this.PageBoardContext.PageTopic;
        var target = this.Input.TopicListSelected == 0
                         ? null
                         : await this.GetRepository<Topic>().GetByIdAsync(this.Input.TopicListSelected);

        // another topic (not deleted, not the link of a moved topic) ...
        if (target is null || target.ID == source.ID || target.TopicFlags.IsDeleted || target.TopicMovedID.HasValue)
        {
            return this.PageBoardContext.Notify(this.GetText("NO_TOPIC"), MessageTypes.warning);
        }

        // ... in a forum the user moderates (of this board)
        if (!await this.CanModerateAsync(target.ForumID))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        await this.GetRepository<Topic>().MergeAsync(
            source,
            target,
            this.Input.LeavePointer && this.PageBoardContext.BoardSettings.ShowMoved,
            this.Input.LinkDays);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.MergeTopic,
            source.UserID,
            source,
            details: target.TopicName);

        this.PageBoardContext.SessionNotify(this.GetText("MERGED"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t = target.ID, name = target.TopicName });
    }

    /// <summary>
    /// Checks if the user is moderator (or admin) of the forum.
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <returns>Returns if the user can moderate the forum.</returns>
    private Task<bool> CanModerateAsync(int forumId)
    {
        return this.GetRepository<ActiveAccess>().ExistsAsync(
            x => x.UserID == this.PageBoardContext.PageUserID && x.ForumID == forumId && (x.ModeratorAccess || x.IsAdmin));
    }
}
