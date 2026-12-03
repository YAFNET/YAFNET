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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.Threading.Tasks;

namespace YAF.Pages;

using System.Collections.Generic;
using System.Linq;
using System.Web;

using Microsoft.Extensions.Logging;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Exceptions;
using YAF.Types.Extensions;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The Posts list page
/// </summary>
public class PostModel : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "PostsModel" /> class.
    /// </summary>
    public PostModel()
        : base("POSTS", ForumPages.Posts)
    {
    }

    /// <summary>
    /// Gets or sets the topic subject.
    /// </summary>
    /// <value>The topic subject.</value>
    [TempData]
    public string TopicSubject { get; set; }

    /// <summary>
    /// Gets or sets the announcements.
    /// </summary>
    [BindProperty]
    public List<PagedTopic> Announcements { get; set; }

    /// <summary>
    /// Gets or sets the topics.
    /// </summary>
    [BindProperty]
    public List<PagedMessage> Messages { get; set; }

    /// <summary>
    /// The create page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        if (this.PageBoardContext.PageTopic is null)
        {
            return;
        }

        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        this.PageBoardContext.PageLinks.AddLink(
            this.Get<IBadWordReplace>().Replace(HttpUtility.HtmlDecode(this.PageBoardContext.PageTopic.TopicName)),
            string.Empty);
    }

    /// <summary>
    /// The post handlers (watch, lock, delete, ...) need the topic and read access to the forum,
    /// the get handler checks it on its own (guests are sent to the login).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!Microsoft.AspNetCore.Http.HttpMethods.IsPost(this.Request.Method))
        {
            return;
        }

        if (this.PageBoardContext.PageTopic is null)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            return;
        }

        if (!this.PageBoardContext.ForumReadAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public IActionResult OnGet(string name, int m, int? p = null)
    {
        // in case topic is deleted or not existent
        if (this.PageBoardContext.PageTopic is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.Get<ISessionService>().SetPageData(new List<PagedMessage>());

        if (!this.PageBoardContext.IsGuest && this.PageBoardContext.PageUser.Activity)
        {
            this.GetRepository<Activity>().UpdateTopicNotification(
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.PageTopicID);
        }

        if (this.PageBoardContext.IsGuest && !this.PageBoardContext.ForumReadAccess)
        {
            // attempt to get permission by redirecting to login...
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

        var slugRedirect = this.RedirectToCurrentSlug(this.Get<IBadWordReplace>().Replace(this.PageBoardContext.PageTopic.TopicName));

        if (slugRedirect is not null)
        {
            return slugRedirect;
        }

        // Clear Multi-quotes if topic is different
        if (this.Get<ISessionService>().MultiQuoteIds != null && !this.Get<ISessionService>().MultiQuoteIds
                .Exists(x => x.TopicID.Equals(this.PageBoardContext.PageTopicID)))
        {
            this.Get<ISessionService>().MultiQuoteIds = null;
        }

        var topicSubject = this.Get<IBadWordReplace>().ReplaceHtml(this.HtmlEncode(this.PageBoardContext.PageTopic.TopicName));

        this.TopicSubject = this.PageBoardContext.PageTopic.Description.IsSet()
                                ? $"{topicSubject} - <em>{this.Get<IBadWordReplace>().ReplaceHtml(this.HtmlEncode(this.PageBoardContext.PageTopic.Description))}</em>"
                                : topicSubject;

        return this.BindData(m, p);
    }

    /// <summary>
    /// Creates the quick reply dialog: the watch option is checked for a watched topic and with "topics I post to"
    /// (the option of the dialog decides, an unchecked option removed the watch of the topic).
    /// </summary>
    /// <returns>Returns the quick reply dialog.</returns>
    public async Task<QuickReplyModal> CreateQuickReplyAsync()
    {
        // the draft the user saved for this topic (also on the reply page)
        var draft = this.PageBoardContext.IsGuest
                        ? null
                        : this.GetRepository<Draft>().GetReplyDraft(
                            this.PageBoardContext.PageUserID,
                            this.PageBoardContext.PageTopicID);

        return new QuickReplyModal
        {
            TopicWatch = !this.PageBoardContext.IsGuest
                         && (this.PageBoardContext.PageUser.AutoWatchTopics
                             || (await this.GetRepository<WatchTopic>().CheckAsync(
                                     this.PageBoardContext.PageUserID,
                                     this.PageBoardContext.PageTopicID)).HasValue),
            QuickReplyEditor = draft?.MessageText,
            DraftRestored = draft?.Updated
        };
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private IActionResult BindData(int m, int? p = null)
    {
        var showDeleted = this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess ||
                          this.PageBoardContext.BoardSettings.ShowDeletedMessagesToAll;

        var findMessageId = this.GetFindMessageId(showDeleted, out var messagePosition, p, m);

        // the first message is on the first page, whatever page the url contains
        if (findMessageId > 0 && messagePosition == 0)
        {
            this.PageBoardContext.PageData.Item4.PageIndex = 0;
        }

        // Mark topic read
        this.Get<IReadTrackCurrentUser>().SetTopicRead(this.PageBoardContext.PageTopicID);
        this.Size = this.PageBoardContext.BoardSettings.PostsPerPage;

        var postList = this.GetRepository<Message>().PostListPaged(
            this.PageBoardContext.PageTopicID,
            this.PageBoardContext.PageUserID,
            !this.PageBoardContext.IsCrawler,
            showDeleted,
            DateTimeHelper.SqlDbMinTime(),
            DateTime.UtcNow,
            this.PageBoardContext.PageIndex,
            this.Size,
            messagePosition);

        if (postList.Count == 0)
        {
            var topicException = new NoPostsFoundForTopicException(
                this.PageBoardContext.PageTopicID,
                this.PageBoardContext.PageUserID,
                !this.PageBoardContext.IsCrawler,
                showDeleted,
                DateTimeHelper.SqlDbMinTime(),
                DateTime.UtcNow,
                this.PageBoardContext.PageIndex,
                this.Size,
                messagePosition);

            this.Get<ILogger<PostsModel>>().Error(topicException, "No posts were found for topic");

            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var firstPost = postList.FirstOrDefault();

        if (findMessageId > 0)
        {
            // the page of the message is shown at the same url, the pager and the post numbers use the shown page
            this.PageBoardContext.PageData.Item4.PageIndex = firstPost!.PageIndex;

            // move to this message on load...
            if (!this.PageBoardContext.IsCrawler && this.PageBoardContext.BoardSettings.ScrollToPost)
            {
                this.PageBoardContext.RegisterJsBlock(
                    JavaScriptBlocks.LoadGotoAnchor($"post{findMessageId}"));
            }
        }
        else
        {
            // move to this message on load...
            if (!this.PageBoardContext.IsCrawler && this.PageBoardContext.BoardSettings.ScrollToPost)
            {
                this.PageBoardContext.RegisterJsBlock(JavaScriptBlocks.LoadGotoAnchor($"post{firstPost!.MessageID}"));
            }
        }

        this.Messages = postList;

        this.Get<ISessionService>().SetPageData(this.Messages);

        return this.Page();
    }

    /// <summary>
    /// Gets the message ID
    /// </summary>
    /// <param name="showDeleted">
    /// The show Deleted.
    /// </param>
    /// <param name="messagePosition">
    /// The message Position.
    /// </param>
    /// <param name="p">
    /// The page index
    /// </param>
    /// <param name="m">
    /// The Message Id
    /// </param>
    /// <returns>
    /// The get find message id.
    /// </returns>
    private int GetFindMessageId(
        bool showDeleted,
        out int messagePosition,
        int? p = null,
        int? m = null)
    {
        var findMessageId = 0;
        messagePosition = -1;

        try
        {
            if (p.HasValue && !m.HasValue)
            {
                return findMessageId;
            }

            if (m.HasValue)
            {
                var unreadFirst = this.GetRepository<Message>().FindUnread(
                    this.PageBoardContext.PageTopicID,
                    m.Value,
                    DateTimeHelper.SqlDbMinTime(),
                    showDeleted);

                findMessageId = unreadFirst.MessageID;
                messagePosition = unreadFirst.MessagePosition;
            }
            else
            {
                if (!this.PageBoardContext.IsCrawler)
                {
                    // find first unread message
                    var lastRead = this.Get<IReadTrackCurrentUser>().GetForumTopicRead(
                        this.PageBoardContext.PageForumID,
                        this.PageBoardContext.PageTopicID,
                        null,
                        null);

                    var unreadFirst = this.GetRepository<Message>().FindUnread(
                        this.PageBoardContext.PageTopicID,
                        null,
                        lastRead,
                        showDeleted);

                    findMessageId = unreadFirst.MessageID;
                    messagePosition = unreadFirst.MessagePosition;

                    if (this.PageBoardContext.PageUser.Activity)
                    {
                        this.GetRepository<Activity>().UpdateNotification(this.PageBoardContext.PageUserID, findMessageId);
                    }
                }
            }
        }
        catch (Exception x)
        {
            this.Get<ILogger<PostsModel>>().Log(this.PageBoardContext.PageUserID, this, x);
        }

        return findMessageId;
    }

    /// <summary>
    /// The handle watch topic.
    /// </summary>
    /// <returns>
    /// Returns The handle watch topic.
    /// </returns>
    public async Task<bool> HandleWatchTopicAsync()
    {
        if (this.PageBoardContext.IsGuest)
        {
            return false;
        }

        var watchTopicId = await this.GetRepository<WatchTopic>().CheckAsync(
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.PageTopicID);

        // check if this forum is being watched by this user
        return watchTopicId.HasValue;
    }
}