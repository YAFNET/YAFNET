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
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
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
    public IActionResult OnGet()
    {
        this.BindData();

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

        this.BindData();

        return this.Page();
    }

    /// <summary>
    /// Loads the drafts with their forums and topics.
    /// </summary>
    private void BindData()
    {
        var linkBuilder = this.Get<ILinkBuilder>();

        this.Drafts = [];

        foreach (var draft in this.GetRepository<Draft>().ListByUser(this.PageBoardContext.PageUserID))
        {
            var item = new DraftItem { Draft = draft, Excerpt = GetExcerpt(draft.MessageText) };

            if (draft.TopicID.HasValue)
            {
                var topic = this.GetRepository<Topic>().GetById(draft.TopicID.Value);

                if (topic is null)
                {
                    continue;
                }

                item.IsReply = true;
                item.Title = topic.TopicName;
                item.ContextName = topic.TopicName;
                item.ContextLink = linkBuilder.GetTopicLink(topic);
                item.ContinueLink = linkBuilder.GetLink(ForumPages.PostMessage, new { t = topic.ID, f = topic.ForumID });
            }
            else if (draft.ForumID.HasValue)
            {
                var forum = this.GetRepository<Forum>().GetById(draft.ForumID.Value);

                if (forum is null)
                {
                    continue;
                }

                item.Title = draft.Subject;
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
    /// The beginning of the text of a draft, without BB codes.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>The text.</returns>
    private static string GetExcerpt(string message)
    {
        if (message.IsNotSet())
        {
            return string.Empty;
        }

        var text = BBCodeHelper.StripBBCode(HtmlTagHelper.StripHtml(message)).RemoveMultipleWhitespace().Trim();

        return text.Length > ExcerptLength ? $"{text[..ExcerptLength].TrimEnd()}…" : text;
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
