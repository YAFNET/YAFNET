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

namespace YAF.Pages;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// The My Drafts page: the new topics and replies the user saved as drafts and has not posted yet.
/// </summary>
public class MyDraftsModel : ForumPageRegistered
{
    /// <summary>
    /// The length of the text of a draft in the list.
    /// </summary>
    private const int ExcerptLength = 200;

    /// <summary>
    /// Initializes a new instance of the <see cref="MyDraftsModel"/> class.
    /// </summary>
    public MyDraftsModel()
        : base("DRAFTS", ForumPages.MyDrafts)
    {
    }

    /// <summary>
    /// Gets or sets the drafts of the user.
    /// </summary>
    public List<DraftItem> Drafts { get; set; } = [];

    /// <summary>
    /// Gets or sets the scheduled topics of the user with their forums.
    /// </summary>
    public List<Tuple<ScheduledTopic, Forum>> Scheduled { get; set; } = [];

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));

        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"), string.Empty);
    }

    /// <summary>
    /// Shows the drafts of the user.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Deletes a draft of the user.
    /// </summary>
    /// <param name="id">The draft id.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        // only an own draft
        await this.GetRepository<Draft>().DeleteAsync(d => d.ID == id && d.UserID == this.PageBoardContext.PageUserID);

        this.PageBoardContext.Notify(this.GetText("DELETED"), MessageTypes.success);

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Loads the drafts with their forums and topics.
    /// </summary>
    /// <summary>
    /// Publishes an own scheduled topic now.
    /// </summary>
    /// <param name="id">The scheduled topic id.</param>
    /// <returns>The new topic.</returns>
    public async Task<IActionResult> OnPostPublishAsync(int id)
    {
        var scheduled = await this.GetRepository<ScheduledTopic>().GetSingleAsync(
            s => s.ID == id && s.UserID == this.PageBoardContext.PageUserID);

        var message = scheduled is null ? null : await this.Get<IScheduledTopicPublisher>().PublishAsync(scheduled);

        if (message is null)
        {
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("PUBLISH_FAILED"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t = message.TopicID, name = message.Topic.TopicName });
    }

    /// <summary>
    /// Edits an own scheduled topic: it becomes the draft of its forum again (the new topic page shows it).
    /// </summary>
    /// <param name="id">The scheduled topic id.</param>
    /// <returns>The new topic page.</returns>
    public async Task<IActionResult> OnPostEditAsync(int id)
    {
        var scheduled = await this.GetRepository<ScheduledTopic>().GetSingleAsync(
            s => s.ID == id && s.UserID == this.PageBoardContext.PageUserID);

        if (scheduled is null)
        {
            await this.BindDataAsync();

            return this.Page();
        }

        await this.GetRepository<Draft>().SaveDraftAsync(
            scheduled.UserID,
            scheduled.ForumID,
            null,
            scheduled.Subject,
            scheduled.Description,
            BBCodeHelper.DecodeCodeBlocks(scheduled.MessageText));

        await this.GetRepository<ScheduledTopic>().DeleteByIdAsync(scheduled.ID);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.PostTopic, new { f = scheduled.ForumID });
    }

    /// <summary>
    /// Deletes an own scheduled topic.
    /// </summary>
    /// <param name="id">The scheduled topic id.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteScheduledAsync(int id)
    {
        await this.GetRepository<ScheduledTopic>().DeleteAsync(
            s => s.ID == id && s.UserID == this.PageBoardContext.PageUserID);

        await this.BindDataAsync();

        return this.PageBoardContext.Notify(this.GetText("SCHEDULED_DELETED"), MessageTypes.success);
    }

    private async Task BindDataAsync()
    {
        // the name of a topic or forum the user can't read any more is not shown, the own text stays
        var readable = (await this.GetRepository<VAccess>().GetAsync(access => access.UserID == this.PageBoardContext.PageUserID && access.ReadAccess > 0))
            .Select(access => access.ForumID)
            .ToHashSet();

        var linkBuilder = this.Get<ILinkBuilder>();

        this.Scheduled = this.GetRepository<ScheduledTopic>().ListByUser(this.PageBoardContext.PageUserID);

        this.Drafts = [];

        foreach (var draft in this.GetRepository<Draft>().ListByUser(this.PageBoardContext.PageUserID))
        {
            var item = new DraftItem { Draft = draft, Excerpt = ExcerptHelper.GetExcerpt(draft.MessageText, ExcerptLength, false) };

            if (draft.TopicID.HasValue)
            {
                var topic = await this.GetRepository<Topic>().GetByIdAsync(draft.TopicID.Value);

                if (topic is null)
                {
                    continue;
                }

                item.IsReply = true;

                if (!readable.Contains(topic.ForumID) || topic.TopicFlags.IsDeleted)
                {
                    item.Title = draft.Subject;
                    this.Drafts.Add(item);

                    continue;
                }

                item.Title = topic.TopicName;
                item.ContextName = topic.TopicName;
                item.ContextLink = linkBuilder.GetTopicLink(topic);
                item.ContinueLink = linkBuilder.GetLink(ForumPages.PostMessage, new { t = topic.ID, f = topic.ForumID });
            }
            else if (draft.ForumID.HasValue)
            {
                var forum = await this.GetRepository<Forum>().GetByIdAsync(draft.ForumID.Value);

                if (forum is null)
                {
                    continue;
                }

                item.Title = draft.Subject;

                if (!readable.Contains(forum.ID))
                {
                    this.Drafts.Add(item);

                    continue;
                }

                item.ContextName = forum.Name;
                item.ContextLink = linkBuilder.GetForumLink(forum);
                item.ContinueLink = linkBuilder.GetLink(ForumPages.PostTopic, new { f = forum.ID });
            }
            else
            {
                continue;
            }

            this.Drafts.Add(item);
        }
    }

    /// <summary>
    /// A draft in the list.
    /// </summary>
    public class DraftItem
    {
        /// <summary>
        /// Gets or sets the draft.
        /// </summary>
        public Draft Draft { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the draft is a reply (or a new topic).
        /// </summary>
        public bool IsReply { get; set; }

        /// <summary>
        /// Gets or sets the title: the subject of a new topic, the topic of a reply.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets the name of the forum (a new topic) or the topic (a reply).
        /// </summary>
        public string ContextName { get; set; }

        /// <summary>
        /// Gets or sets the link of the forum or the topic.
        /// </summary>
        public string ContextLink { get; set; }

        /// <summary>
        /// Gets or sets the link of the page that continues the draft.
        /// </summary>
        public string ContinueLink { get; set; }

        /// <summary>
        /// Gets or sets the beginning of the text.
        /// </summary>
        public string Excerpt { get; set; }
    }
}
