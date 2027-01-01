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

using System.Collections.Generic;
using System.Linq;
using System.Web;

using Microsoft.Extensions.Logging;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Logger;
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
    ///   Initializes a new instance of the <see cref = "PostModel" /> class.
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
    /// Shows the page of the topic with the post.
    /// </summary>
    public IActionResult OnGet(string name, int m)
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

        return this.BindData(m);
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
    private IActionResult BindData(int m)
    {
        var showDeleted = this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess ||
                          this.PageBoardContext.BoardSettings.ShowDeletedMessagesToAll;

        var findMessageId = this.GetFindMessageId(m, showDeleted, out var messagePosition);

        // the first message is on the first page, whatever page the url contains
        if (findMessageId > 0 && messagePosition == 0)
        {
            this.PageBoardContext.PageData.Item4.PageIndex = 0;
        }

        // the posts changed since the previous visit show a note (the visit before this one)
        this.HttpContext.Items[PostChangeHelper.PreviousVisitItem] =
            this.Get<IReadTrackCurrentUser>().GetTopicVisit(this.PageBoardContext.PageTopicID);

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
            // the posts of the topic wait for the approval of a moderator (they are not shown): no error,
            // the poster gets the information that the post is moderated
            var unapproved = this.GetRepository<Message>().Get(
                x => x.TopicID == this.PageBoardContext.PageTopicID && (x.Flags & 16) != 16 && (x.Flags & 8) != 8);

            if (unapproved.Count != 0)
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(
                    !this.PageBoardContext.IsGuest && unapproved.Exists(x => x.UserID == this.PageBoardContext.PageUserID)
                        ? InfoMessage.Moderated
                        : InfoMessage.Invalid);
            }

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

            this.Get<ILogger<PostModel>>().TopicPostsNotFound(topicException);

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
    /// Finds the post of the url (the route always has one) and its position in the topic.
    /// </summary>
    /// <param name="m">The id of the post.</param>
    /// <param name="showDeleted">Are deleted posts shown?</param>
    /// <param name="messagePosition">The position of the post in the topic, -1 if it is not found.</param>
    /// <returns>The id of the post, 0 if it is not found.</returns>
    private int GetFindMessageId(int m, bool showDeleted, out int messagePosition)
    {
        messagePosition = -1;

        try
        {
            var unreadFirst = this.GetRepository<Message>().FindUnread(
                this.PageBoardContext.PageTopicID,
                m,
                DateTimeHelper.SqlDbMinTime(),
                showDeleted);

            messagePosition = unreadFirst.MessagePosition;

            return unreadFirst.MessageID;
        }
        catch (Exception x)
        {
            this.Get<ILogger<PostModel>>().Log(this.PageBoardContext.PageUserID, this, x);
        }

        return 0;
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