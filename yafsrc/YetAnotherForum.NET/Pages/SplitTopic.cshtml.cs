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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Filters;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// The Split Topic page: a moderator moves selected posts of the topic to a new or another topic.
/// </summary>
public class SplitTopicModel : ForumPageRegistered
{
    /// <summary>
    /// The length of the text of a post in the list.
    /// </summary>
    private const int ExcerptLength = 200;

    /// <summary>
    /// Initializes a new instance of the <see cref="SplitTopicModel"/> class.
    /// </summary>
    public SplitTopicModel()
        : base("SPLITTOPIC", ForumPages.SplitTopic)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public SplitTopicInputModel Input { get; set; } = new();

    /// <summary>
    /// Gets or sets the posts of the topic.
    /// </summary>
    public List<SplitPost> Posts { get; set; } = [];

    /// <summary>
    /// Only the moderators of the forum can split its topics.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageTopic is null || this.PageBoardContext.PageTopic.TopicMovedID.HasValue
                                                    || !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
            return;
        }

        this.LoadPosts();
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
    /// Shows the posts; with a post in the address (split from here) that post and the following posts are selected.
    /// </summary>
    /// <param name="m">The first selected post.</param>
    public void OnGet(int? m = null)
    {
        this.Input = new SplitTopicInputModel { ForumListSelected = this.PageBoardContext.PageForumID };

        if (m is not null && this.Posts.Find(p => p.Message.ID == m) is { Message.Position: > 0 } from)
        {
            this.Input.MessageIds =
                [.. this.Posts.Where(p => p.Message.Position >= from.Message.Position).Select(p => p.Message.ID)];
        }
    }

    /// <summary>
    /// Moves the selected posts to a new topic.
    /// </summary>
    /// <returns>The new topic.</returns>
    public async Task<IActionResult> OnPostNewAsync()
    {
        var selected = this.SelectedPosts();

        if (selected.Count == 0)
        {
            return this.PageBoardContext.Notify(this.GetText("NO_POSTS"), MessageTypes.warning);
        }

        var subject = this.Input.TopicSubject?.Trim();

        if (subject.IsNotSet())
        {
            return this.PageBoardContext.Notify(this.GetText("NO_SUBJECT"), MessageTypes.warning);
        }

        if (!await this.CanModerateAsync(this.Input.ForumListSelected))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (subject.Length > 100)
        {
            subject = subject[..100];
        }

        var topicId = await this.GetRepository<Topic>().CreateByMessageAsync(
            selected[0],
            this.Input.ForumListSelected,
            this.Get<IBadWordReplace>().Replace(subject));

        return await this.SplitAsync(selected, topicId);
    }

    /// <summary>
    /// Moves the selected posts to another topic.
    /// </summary>
    /// <returns>The other topic.</returns>
    public async Task<IActionResult> OnPostExistingAsync()
    {
        var selected = this.SelectedPosts();

        if (selected.Count == 0)
        {
            return this.PageBoardContext.Notify(this.GetText("NO_POSTS"), MessageTypes.warning);
        }

        var target = this.Input.TopicListSelected == 0
                         ? null
                         : await this.GetRepository<Topic>().GetByIdAsync(this.Input.TopicListSelected);

        // another topic (not deleted, not the link of a moved topic) ...
        if (target is null || target.ID == this.PageBoardContext.PageTopicID || target.TopicFlags.IsDeleted
            || target.TopicMovedID.HasValue)
        {
            return this.PageBoardContext.Notify(this.GetText("NO_TOPIC"), MessageTypes.warning);
        }

        // ... in a forum the user moderates (of this board)
        if (!await this.CanModerateAsync(target.ForumID))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        return await this.SplitAsync(selected, target.ID);
    }

    /// <summary>
    /// Moves the posts and shows the topic that got them.
    /// </summary>
    private async Task<IActionResult> SplitAsync(List<int> selected, int topicId)
    {
        var moved = await this.GetRepository<Message>().SplitAsync(this.PageBoardContext.PageTopic, selected, topicId);

        this.PageBoardContext.SessionNotify(this.GetTextFormatted("SPLIT_DONE", moved), MessageTypes.success);

        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.SplitTopic,
            this.PageBoardContext.PageTopic.UserID,
            this.PageBoardContext.PageTopic,
            details: topic?.TopicName);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t = topicId, name = topic.TopicName });
    }

    /// <summary>
    /// The selected posts of the topic (not its first post), in the order of the topic.
    /// </summary>
    private List<int> SelectedPosts()
    {
        var ids = this.Input.MessageIds?.ToHashSet() ?? [];

        return [.. this.Posts.Where(p => p.Message.Position > 0 && ids.Contains(p.Message.ID)).Select(p => p.Message.ID)];
    }

    /// <summary>
    /// Loads the posts of the topic (also the deleted posts, moderators see them).
    /// </summary>
    private void LoadPosts()
    {
        var messages = this.GetRepository<Message>()
            .Get(m => m.TopicID == this.PageBoardContext.PageTopicID)
            .OrderBy(m => m.Position).ThenBy(m => m.Posted).ToList();

        var users = this.GetRepository<User>().GetByIds(messages.Select(m => m.UserID).Distinct())
            .ToDictionary(u => u.ID);

        this.Posts =
        [
            .. messages.Select(
                m => new SplitPost
                {
                    Message = m,
                    Author = users.GetValueOrDefault(m.UserID),
                    Excerpt = ExcerptHelper.GetExcerpt(m.MessageText, ExcerptLength)
                })
        ];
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

    /// <summary>
    /// A post of the topic.
    /// </summary>
    public class SplitPost
    {
        /// <summary>
        /// Gets or sets the post.
        /// </summary>
        public Message Message { get; set; }

        /// <summary>
        /// Gets or sets the author.
        /// </summary>
        public User Author { get; set; }

        /// <summary>
        /// Gets or sets the beginning of the text.
        /// </summary>
        public string Excerpt { get; set; }
    }
}
