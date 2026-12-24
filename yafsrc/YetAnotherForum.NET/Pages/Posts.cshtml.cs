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
using System.Linq;
using System.Web;

using Microsoft.AspNetCore.Mvc.ViewFeatures;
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
public class PostsModel : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "PostsModel" /> class.
    /// </summary>
    public PostsModel()
        : base("POSTS", ForumPages.Posts)
    {
    }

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
    public IActionResult OnGet(string name, int t, int? p = null, int? m = null)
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

        // the link of a moved or merged topic leads to the topic
        if (this.PageBoardContext.PageTopic.TopicMovedID is { } movedId
            && this.GetRepository<Topic>().GetById(movedId) is { } movedTopic)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t = movedTopic.ID, name = movedTopic.TopicName });
        }

        var slugRedirect = this.RedirectToCurrentSlug(
            this.Get<IBadWordReplace>().Replace(this.PageBoardContext.PageTopic.TopicName),
            pageInPath: true);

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

        return this.BindData(p, m);
    }

    /// <summary>
    /// The posts after a post of a page (real-time updates of the last page of the topic).
    /// The header X-Topic-More-Pages tells the client that the topic has a next page now.
    /// </summary>
    /// <param name="pageIndex">The zero-based page index shown by the client ("page" is the route value of the razor page).</param>
    /// <param name="after">The id of the last post shown by the client.</param>
    public IActionResult OnGetNewPosts(int pageIndex, int after)
    {
        if (this.PageBoardContext.PageTopic is null || !this.PageBoardContext.ForumReadAccess)
        {
            return this.NotFound();
        }

        var page = Math.Max(pageIndex, 0);

        var showDeleted = this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess ||
                          this.PageBoardContext.BoardSettings.ShowDeletedMessagesToAll;

        this.Size = this.PageBoardContext.BoardSettings.PostsPerPage;

        var postList = this.GetRepository<Message>().PostListPaged(
            this.PageBoardContext.PageTopicID,
            this.PageBoardContext.PageUserID,
            false,
            showDeleted,
            DateTimeHelper.SqlDbMinTime(),
            DateTime.UtcNow,
            page,
            this.Size,
            0);

        if (postList.Count > 0 && postList[0].TotalRows > (page + 1) * this.Size)
        {
            this.Response.Headers["X-Topic-More-Pages"] = "true";
        }

        var newPosts = postList.Select((post, index) => (Post: post, Index: index))
            .Where(x => x.Post.MessageID > after).ToList();

        if (newPosts.Count == 0)
        {
            return new NoContentResult();
        }

        // the reader has seen the new posts
        this.Get<IReadTrackCurrentUser>().SetTopicRead(this.PageBoardContext.PageTopicID);

        // the post numbers use the page index of the context (1-based in the page data)
        this.PageBoardContext.PageData.Item4.PageIndex = page + 1;

        // the reactions of all new posts with one query
        this.Get<IReactions>().LoadReactions(newPosts.Select(x => x.Post));

        return new PartialViewResult
        {
            ViewName = "_LivePosts",
            ViewData = new ViewDataDictionary<List<(PagedMessage Post, int Index)>>(this.ViewData, newPosts)
        };
    }

    /// <summary>
    /// Called when [get quick reply dialog].
    /// </summary>
    /// <returns>PartialViewResult.</returns>
    public async Task<PartialViewResult> OnGetQuickReplyAsync()
    {
        return new PartialViewResult
        {
            ViewName = "Dialogs/QuickReply", ViewData = new ViewDataDictionary<QuickReplyModal>(this.ViewData, await this.CreateQuickReplyAsync())
        };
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
    /// The post reply link_ click.
    /// </summary>
    public IActionResult OnPostReplyLink()
    {
        if (this.PageBoardContext.PageTopic.TopicFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess)
        {
            return this.StayOnTopic(this.GetText("WARN_TOPIC_LOCKED"), MessageTypes.warning);
        }

        if (this.PageBoardContext.PageForum.ForumFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess)
        {
            return this.StayOnTopic(this.GetText("WARN_FORUM_LOCKED"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.PostMessage,
            new {
                    t = this.PageBoardContext.PageTopicID,
                    f = this.PageBoardContext.PageForumID,
                    name = this.PageBoardContext.PageTopic.TopicName
                });
    }

    /// <summary>
    /// The Previous topic click.
    /// </summary>
    public IActionResult OnPostPrevTopic()
    {
        var previousTopic = this.GetRepository<Topic>().FindPrevious(this.PageBoardContext.PageTopic);

        if (previousTopic is null)
        {
            return this.StayOnTopic(this.GetText("INFO_NOMORETOPICS"), MessageTypes.info);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = previousTopic.ID, name = previousTopic.TopicName });
    }

    /// <summary>
    /// Watch Topic
    /// </summary>
    public async Task<IActionResult> OnPostTrackTopicAsync()
    {
        // guests can't watch topics (the button is not shown to them)
        if (this.PageBoardContext.IsGuest)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // a topic is watched once (the page can be outdated, e.g. a second tab)
        if (!await this.HandleWatchTopicAsync())
        {
            await this.GetRepository<WatchTopic>().AddAsync(this.PageBoardContext.PageUserID, this.PageBoardContext.PageTopicID);
        }

        this.PageBoardContext.SessionNotify(this.GetText("INFO_WATCH_TOPIC"), MessageTypes.warning);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = this.PageBoardContext.PageTopic.ID, name = this.PageBoardContext.PageTopic.TopicName });
    }

    /// <summary>
    /// Un-Watch Topic
    /// </summary>
    public IActionResult OnPostUnTrackTopic()
    {
        this.GetRepository<WatchTopic>().Delete(
            w => w.TopicID == this.PageBoardContext.PageTopicID && w.UserID == this.PageBoardContext.PageUserID);

        this.PageBoardContext.SessionNotify(this.GetText("INFO_UNWATCH_TOPIC"), MessageTypes.info);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
           new { t = this.PageBoardContext.PageTopic.ID, name = this.PageBoardContext.PageTopic.TopicName });
    }

    /// <summary>
    /// The unlock topic click.
    /// </summary>
    public async Task<IActionResult> OnPostUnlockTopicAsync()
    {
        if (!this.PageBoardContext.ForumModeratorAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var flags = this.PageBoardContext.PageTopic.TopicFlags;

        flags.IsLocked = false;

        this.GetRepository<Topic>().Lock(this.PageBoardContext.PageTopicID, flags.BitValue);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.UnlockTopic,
            this.PageBoardContext.PageTopic.UserID,
            this.PageBoardContext.PageTopic);

        this.PageBoardContext.SessionNotify(this.GetText("INFO_TOPIC_UNLOCKED"), MessageTypes.info);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = this.PageBoardContext.PageTopic.ID, name = this.PageBoardContext.PageTopic.TopicName });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private IActionResult BindData(int? p = null, int? m = null)
    {
        var showDeleted = this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess ||
                          this.PageBoardContext.BoardSettings.ShowDeletedMessagesToAll;

        var findMessageId = this.GetFindMessageId(showDeleted, out var messagePosition, p, m);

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

            this.Get<ILogger<PostsModel>>().TopicPostsNotFound(topicException);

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

        // the reactions of all posts of the page with one query
        this.Get<IReactions>().LoadReactions(postList);

        this.Get<ISessionService>().SetPageData(this.Messages);

        return this.Page();
    }

    /// <summary>
    /// The delete topic.
    /// </summary>
    public async Task<IActionResult> OnPostDeleteTopicAsync()
    {
        if (!this.PageBoardContext.ForumModeratorAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // like the delete in the moderation of the forum: the topic can be restored (Admin > Restore, an appeal)
        await this.GetRepository<Topic>().DeleteAsync(this.PageBoardContext.PageForumID, this.PageBoardContext.PageTopicID);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.DeleteTopic,
            this.PageBoardContext.PageTopic.UserID,
            this.PageBoardContext.PageTopic);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Topics,
           new { f = this.PageBoardContext.PageForumID, name = this.PageBoardContext.PageForum.Name });
    }

    /// <summary>
    /// The email topic click.
    /// </summary>
    public IActionResult OnPostEmailTopic()
    {
        return this.PageBoardContext.IsGuest
                   ? this.StayOnTopic(this.GetText("WARN_EMAILLOGIN"), MessageTypes.warning)
                   : this.Get<ILinkBuilder>().Redirect(
                       ForumPages.EmailTopic,
                      new {t = this.PageBoardContext.PageTopicID});
    }

    /// <summary>
    /// Gets a value indicating whether the user can confirm that an outdated topic also applies to the current version
    /// of the product of the forum: the starter of the topic and the author of its accepted answer (not in a locked
    /// topic) and the moderators.
    /// </summary>
    /// <returns>true when the user can confirm the version.</returns>
    public bool CanConfirmVersion()
    {
        var topic = this.PageBoardContext.PageTopic;

        if (this.PageBoardContext.IsGuest || !ProductVersions.IsOutdated(topic.Version, this.PageBoardContext.PageForum.Versions))
        {
            return false;
        }

        if (this.PageBoardContext.ForumModeratorAccess)
        {
            return true;
        }

        if (topic.TopicFlags.IsLocked)
        {
            return false;
        }

        return topic.UserID == this.PageBoardContext.PageUserID
               || topic.AnswerMessageId.HasValue
               && this.GetRepository<Message>().GetById(topic.AnswerMessageId.Value)?.UserID == this.PageBoardContext.PageUserID;
    }

    /// <summary>
    /// Confirms that an outdated topic also applies to the current version of the product of the forum.
    /// </summary>
    /// <returns>The topic.</returns>
    public async Task<IActionResult> OnPostConfirmVersionAsync()
    {
        if (!this.CanConfirmVersion())
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var current = ProductVersions.Current(this.PageBoardContext.PageForum.Versions);

        await this.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic { Version = current },
            t => t.ID == this.PageBoardContext.PageTopicID);

        this.PageBoardContext.SessionNotify(
            string.Format(this.GetText("VERSIONS", "CONFIRMED"), current),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new {t = this.PageBoardContext.PageTopic.ID, name = this.PageBoardContext.PageTopic.TopicName});
    }

    /// <summary>
    /// The lock topic click.
    /// </summary>
    public async Task<IActionResult> OnPostLockTopicAsync()
    {
        if (!this.PageBoardContext.ForumModeratorAccess)
        {
            // "You are not a forum moderator.
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var flags = this.PageBoardContext.PageTopic.TopicFlags;

        flags.IsLocked = true;

        this.GetRepository<Topic>().Lock(this.PageBoardContext.PageTopicID, flags.BitValue);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.LockTopic,
            this.PageBoardContext.PageTopic.UserID,
            this.PageBoardContext.PageTopic);

        this.PageBoardContext.SessionNotify(this.GetText("INFO_TOPIC_LOCKED"), MessageTypes.info);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new {t = this.PageBoardContext.PageTopic.ID, name = this.PageBoardContext.PageTopic.TopicName});    }

    /// <summary>
    /// The next topic click.
    /// </summary>
    public IActionResult OnPostNextTopic()
    {
        var nextTopic = this.GetRepository<Topic>().FindNext(this.PageBoardContext.PageTopic);

        if (nextTopic is null)
        {
            return this.StayOnTopic(this.GetText("INFO_NOMORETOPICS"), MessageTypes.info);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = nextTopic.ID, name = nextTopic.TopicName });
    }

    /// <summary>
    /// Gets the dialog to edit the title and the options of the topic.
    /// </summary>
    /// <returns>The dialog, or 403 if the user can not edit the topic.</returns>
    public async Task<IActionResult> OnGetEditTopicAsync()
    {
        if (!await TopicEditHelper.CanEditAsync(this.PageBoardContext))
        {
            return this.StatusCode(Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden);
        }

        return new PartialViewResult
               {
                   ViewName = "Dialogs/EditTopic",
                   ViewData = new ViewDataDictionary<EditTopicModal>(
                       this.ViewData,
                       TopicEditHelper.CreateModal(this.PageBoardContext))
               };
    }

    /// <summary>
    /// Called when [get move topic dialog].
    /// </summary>
    /// <returns>PartialViewResult.</returns>
    public PartialViewResult OnGetMoveTopic()
    {
        return new PartialViewResult
               {
                   ViewName = "Dialogs/MoveTopic", ViewData = new ViewDataDictionary<MoveTopicModal>(this.ViewData, new MoveTopicModal())
               };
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

    /// <summary>
    /// Shows the message on the topic: the topic is loaded again
    /// (the page shown again by the post handler would have no posts).
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageType">The message type.</param>
    /// <returns>IActionResult.</returns>
    private IActionResult StayOnTopic(string message, MessageTypes messageType)
    {
        this.PageBoardContext.SessionNotify(message, messageType);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = this.PageBoardContext.PageTopicID, name = this.PageBoardContext.PageTopic.TopicName });
    }
}