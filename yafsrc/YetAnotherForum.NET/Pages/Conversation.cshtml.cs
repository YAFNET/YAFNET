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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// A conversation of a topic: the posts that reply to or quote each other, in the order of the reply tree.
/// </summary>
public class ConversationModel : ForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConversationModel"/> class.
    /// </summary>
    public ConversationModel()
        : base("CONVERSATION", ForumPages.Conversation)
    {
    }

    /// <summary>
    /// Gets or sets the posts of the conversation in the order of the reply tree.
    /// </summary>
    public List<(ConversationNode Node, PagedMessage Message, int Number)> Posts { get; set; } = [];

    /// <summary>
    /// Gets or sets the post the conversation was opened from.
    /// </summary>
    public int MessageId { get; set; }

    /// <summary>
    /// The name of the author of a post.
    /// </summary>
    /// <param name="post">The post.</param>
    /// <returns>The name.</returns>
    public string AuthorName(ConversationPost post)
    {
        return this.PageBoardContext.BoardSettings.EnableDisplayName && post.UserDisplayName.IsSet()
                   ? post.UserDisplayName
                   : post.UserName;
    }

    /// <summary>
    /// Shows the conversation of a post.
    /// </summary>
    /// <param name="t">The topic.</param>
    /// <param name="m">The post.</param>
    /// <returns>The page.</returns>
    public IActionResult OnGet(int t, int m)
    {
        if (this.PageBoardContext.PageTopic is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        if (this.PageBoardContext.IsGuest && !this.PageBoardContext.ForumReadAccess)
        {
            var result = this.Get<IPermissions>().HandleRequest(ViewPermissions.RegisteredUsers);

            if (result != null)
            {
                return result;
            }
        }
        else if (!this.PageBoardContext.ForumReadAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var showDeleted = this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess
                          || this.PageBoardContext.BoardSettings.ShowDeletedMessagesToAll;

        var index = this.Get<Conversations>().GetIndex(this.PageBoardContext.PageTopic, showDeleted);
        var tree = Conversations.GetConversation(index.Graph, m);

        // a post without a conversation: the post in the topic
        if (tree.Count == 0)
        {
            return index.Graph.ContainsKey(m)
                       ? this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = this.PageBoardContext.PageTopic.TopicName })
                       : this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.MessageId = m;

        // the number of a post is its number in the topic (of the shown posts)
        var numbers = index.Graph.Values.OrderBy(p => p.Position).Select((p, i) => (p.MessageID, Number: i + 1))
            .ToDictionary(x => x.MessageID, x => x.Number);

        var messages = this.GetRepository<Message>().PostListPaged(
            this.PageBoardContext.PageTopicID,
            this.PageBoardContext.PageUserID,
            false,
            showDeleted,
            DateTimeHelper.SqlDbMinTime(),
            DateTime.UtcNow,
            0,
            Conversations.MaxPosts,
            0).ToDictionary(x => x.MessageID);

        this.Posts =
        [
            .. tree.Where(n => messages.ContainsKey(n.Post.MessageID))
                .Select(n => (n, messages[n.Post.MessageID], numbers[n.Post.MessageID]))
        ];

        // the posts changed since the previous visit show a note, the tools of the posts (e.g. mark as answer) need the
        // posts of the page
        this.HttpContext.Items[PostChangeHelper.PreviousVisitItem] =
            this.Get<IReadTrackCurrentUser>().GetTopicVisit(this.PageBoardContext.PageTopicID);

        this.Get<ISessionService>().SetPageData(this.Posts.Select(p => p.Message).ToList());

        return this.Page();
    }

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        if (this.PageBoardContext.PageTopic is null)
        {
            return;
        }

        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);
        this.PageBoardContext.PageLinks.AddLink(this.GetText("CONVERSATION", "TITLE"), string.Empty);
    }
}
