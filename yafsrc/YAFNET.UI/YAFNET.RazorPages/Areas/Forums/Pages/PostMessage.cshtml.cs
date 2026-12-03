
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

using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.Logging;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The post message Page.
/// </summary>
public class PostMessageModel : ForumPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public PostMessageInputModel Input { get; set; }

    /// <summary>
    ///   The Spam Approved Indicator
    /// </summary>
    private bool spamApproved = true;

    /// <summary>
    /// The edit or quoted message.
    /// </summary>
    private Message quotedMessage;

    /// <summary>
    /// Gets or sets the date of the draft that was restored (or null).
    /// </summary>
    public DateTime? DraftRestored { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PostMessageModel"/> class.
    /// </summary>
    public PostMessageModel()
        : base("POSTMESSAGE", ForumPages.PostMessage)
    {
        this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("reply");
    }

    /// <summary>
    /// Canceling Posting New Message Or editing Message.
    /// </summary>
    public IActionResult OnPostCancel()
    {
        // reply to existing topic or editing of existing topic
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
           new {t = this.PageBoardContext.PageTopicID, name = this.PageBoardContext.PageTopic.TopicName});
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        // add topic link...
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        // add "reply" text...
        this.PageBoardContext.PageLinks.AddLink(this.GetText("reply"));
    }

    /// <summary>
    /// Verifies the user isn't posting too quickly, if so, tells them to wait.
    /// </summary>
    /// <returns>
    /// True if there is a delay in effect.
    /// </returns>
    protected bool IsPostReplyDelay()
    {
        // see if there is a post delay
        if (this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess
                                          || this.PageBoardContext.BoardSettings.PostFloodDelay <= 0)
        {
            return false;
        }

        // all guests are the same user: the delay of a guest is the one of the address
        var lastPosted = this.GetRepository<Message>().GetUserLastPosted(
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.IsGuest ? this.HttpContext.GetUserRealIPAddress() : null);

        if (!lastPosted.HasValue)
        {
            return false;
        }

        // see if they've past that delay point
        if (lastPosted
            <= DateTime.UtcNow.AddSeconds(-this.PageBoardContext.BoardSettings.PostFloodDelay))
        {
            return false;
        }

        this.PageBoardContext.Notify(
            this.GetTextFormatted(
                "wait",
                (int)Math.Ceiling((lastPosted.Value
                 - DateTime.UtcNow.AddSeconds(-this.PageBoardContext.BoardSettings.PostFloodDelay)).TotalSeconds)),
            MessageTypes.warning);
        return true;
    }

    /// <summary>
    /// Handles verification of the PostReply. Adds javascript message if there is a problem.
    /// </summary>
    /// <returns>
    /// true if everything is verified
    /// </returns>
    protected bool IsPostReplyVerified()
    {
        // To avoid posting whitespace(s) or empty messages
        var postedMessage = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(this.Input.Editor ?? string.Empty));

        if (postedMessage.IsNotSet())
        {
            this.PageBoardContext.Notify(this.GetText("ISEMPTY"), MessageTypes.warning);
            return false;
        }

        // No need to check whitespace if they are actually posting something
        if (this.PageBoardContext.BoardSettings.MaxPostSize > 0
            && this.Input.Editor.Length >= this.PageBoardContext.BoardSettings.MaxPostSize)
        {
            this.PageBoardContext.Notify(this.GetText("ISEXCEEDED"), MessageTypes.warning);
            return false;
        }

        // a guest without a name posts with the name of the guest user (an empty field is not sent)
        if (this.PageBoardContext.IsGuest && this.Input.From.IsNotSet())
        {
            this.Input.From = this.PageBoardContext.PageUser.DisplayOrUserName();
        }

        // Check if the Entered Guest Username is not too long
        if (this.PageBoardContext.IsGuest && this.Input.From.Length > 100)
        {
            this.PageBoardContext.Notify(this.GetText("GUEST_NAME_TOOLONG"), MessageTypes.warning);

            this.Input.From = this.Input.From[..100];
            return false;
        }

        // a guest can't use the name of a member (the post looked like a post of the member)
        if (this.PageBoardContext.IsGuest && UserHelper.IsMemberName(this.Input.From, this.PageBoardContext.PageBoardID))
        {
            this.PageBoardContext.Notify(this.GetText("POSTMESSAGE", "GUEST_NAME_EXISTS"), MessageTypes.warning);
            return false;
        }

        return true;
    }

    /// <summary>
    /// The topic must exist and the user needs reply access, locked topics and forums only for moderators
    /// (all handlers, also when saving the reply).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageTopic is null)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            return;
        }

        // replying needs the reply access (the post access is for new topics)
        if (this.PageBoardContext.PageForumID == 0 ||
            !this.PageBoardContext.ForumReplyAccess ||
            ((this.PageBoardContext.PageTopic.TopicFlags.IsLocked || this.PageBoardContext.PageForum.ForumFlags.IsLocked)
             && !this.PageBoardContext.ForumModeratorAccess))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(int? q = null, string text = null)
    {
        // in case topic is deleted or not existent
        if (this.PageBoardContext.PageTopic is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.Input = new PostMessageInputModel();

        // the name of a guest (the entered name is kept when the page is shown again)
        if (this.PageBoardContext.IsGuest)
        {
            this.Input.From = this.PageBoardContext.PageUser.DisplayOrUserName();
        }

        if (this.PageBoardContext.PageForumID == 0 ||
            !this.PageBoardContext.ForumReplyAccess ||
            (this.PageBoardContext.PageTopic.TopicFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (this.PageBoardContext.PageForum.ForumFlags.IsLocked
            && !this.PageBoardContext.ForumModeratorAccess)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.AccessDenied);
        }

        // we reply to a post with a quote
        if (q.HasValue)
        {
            this.quotedMessage = this.GetRepository<Message>().GetMessage(q.Value);

            if (this.quotedMessage != null)
            {
                if (text.IsSet())
                {
                    var quotedMessageText = HttpUtility.UrlDecode(text);

                    this.quotedMessage.MessageText = quotedMessageText;
                }

                if (!this.CanQuoteMessage(this.quotedMessage) || !this.CanQuotePostCheck(this.PageBoardContext.PageTopic))
                {
                    return this.Get<ILinkBuilder>().AccessDenied();
                }
            }
        }

        // update options...
        if (!this.PageBoardContext.IsGuest)
        {
            // "topics I post to" (auto watch) also for the replies (it was only used without a topic)
            this.Input.TopicWatch = this.PageBoardContext.PageUser.AutoWatchTopics
                                    || this.PageBoardContext.PageTopicID > 0
                                    && (await this.GetRepository<WatchTopic>().CheckAsync(
                                            this.PageBoardContext.PageUserID,
                                            this.PageBoardContext.PageTopicID)).HasValue;

            // the draft the user saved for this topic (a quote is added below it)
            var draft = this.GetRepository<Draft>().GetReplyDraft(
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.PageTopicID);

            if (draft is not null)
            {
                this.Input.Editor = draft.MessageText.IsSet() ? $"{draft.MessageText.TrimEnd()}\r\n" : null;
                this.DraftRestored = draft.Updated;
            }
        }

        if (this.quotedMessage != null && q.HasValue)
        {
            if (this.Get<ISessionService>().MultiQuoteIds != null)
            {
                var quoteId = q;
                var multiQuote = new MultiQuote
                    { MessageID = quoteId.Value, TopicID = this.PageBoardContext.PageTopicID };

                if (!this.Get<ISessionService>().MultiQuoteIds.Exists(m => m.MessageID.Equals(quoteId)))
                {
                    this.Get<ISessionService>().MultiQuoteIds.Add(multiQuote);
                }

                // the ids of the multi quote list come from the client, only quote what can be quoted here
                var messages = this.GetRepository<Message>().GetByIds(
                    this.Get<ISessionService>().MultiQuoteIds.Select(i => i.MessageID)).Where(this.CanQuoteMessage);

                foreach (var quoted in messages)
                {
                    await this.InitQuotedReplyAsync(quoted);
                }

                // Clear Multi-quotes
                this.Get<ISessionService>().MultiQuoteIds = null;
            }
            else
            {
                await this.InitQuotedReplyAsync(this.quotedMessage);
            }
        }

        return this.Page();
    }

    /// <summary>
    /// The post reply handle reply to topic.
    /// </summary>
    /// <param name="isSpamApproved">
    /// The is Spam Approved.
    /// </param>
    /// <param name="replyTo"></param>
    /// <returns>
    /// Returns the new Message.
    /// </returns>
    protected async Task<Message> PostReplyHandleReplyToTopicAsync(bool isSpamApproved, int? replyTo = null)
    {
        // Check if Forum is Moderated
        var isForumModerated = this.CheckForumModerateStatus(this.PageBoardContext.PageForum, false);

        // If Forum is Moderated
        if (isForumModerated)
        {
            isSpamApproved = false;
        }

        // Bypass Approval if Admin or Moderator
        if (this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess)
        {
            isSpamApproved = true;
        }

        // make message flags
        var messageFlags = new MessageFlags {
                                                IsHtml = false,
                                                IsBBCode = true,
                                                IsPersistent = this.Input.Persistent,
                                                IsApproved = isSpamApproved
                                            };

        var messageText = this.Input.Editor;

        var message = await this.GetRepository<Message>().SaveNewAsync(
            this.PageBoardContext.PageForum,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageUser,
            HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(messageText)),
            this.AspNetUser != null ? null : this.Input.From,
            this.HttpContext.GetUserRealIPAddress(),
            DateTime.UtcNow,
            replyTo,
            messageFlags);

        message.Topic = this.PageBoardContext.PageTopic;

        // the reply is posted, its draft is not needed any more
        if (!this.PageBoardContext.IsGuest)
        {
            await this.GetRepository<Draft>().DeleteReplyDraftAsync(
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.PageTopicID);
        }

        await this.UpdateWatchTopicAsync(this.PageBoardContext.PageUserID, this.PageBoardContext.PageTopicID);

        return message;
    }

    /// <summary>
    /// Handles the PostReply click including: Replying, Editing and New post.
    /// </summary>
    public async Task<IActionResult> OnPostPostReplyAsync(int? q = null)
    {
        if (!this.IsPostReplyVerified())
        {
            return this.Page();
        }

        if (this.IsPostReplyDelay())
        {
            return this.Page();
        }

        // the limits of a new member (posts a day, links)
        if (NewMemberHelper.CheckPost(this.PageBoardContext, this.Input.Editor, true) is { } newMemberError)
        {
            this.PageBoardContext.Notify(newMemberError, MessageTypes.warning);
            return this.Page();
        }

        var isPossibleSpamMessage = false;

        var message = HtmlTagHelper.StripHtml(this.Input.Editor);

        // Check for SPAM
        if (!this.PageBoardContext.IsAdmin && !this.PageBoardContext.ForumModeratorAccess && this.Get<ISpamCheck>().CheckPostForSpam(
                this.PageBoardContext.IsGuest
                    ? this.Input.From
                    : this.PageBoardContext.PageUser.DisplayOrUserName(),
                this.HttpContext.GetUserRealIPAddress(),
                BBCodeHelper.StripBBCode(HtmlTagHelper.StripHtml(HtmlTagHelper.CleanHtmlString(this.Input.Editor)))
                    .RemoveMultipleWhitespace(),
                this.PageBoardContext.IsGuest ? null : this.PageBoardContext.MembershipUser.Email,
                out var spamResult))
        {
            // Check content for spam
            var description =
                $"""
                 Spam Check detected possible SPAM ({spamResult}) Original message: [{this.Input.Editor}]
                                                  posted by PageUser: {(this.PageBoardContext.IsGuest ? "Guest" : this.PageBoardContext.PageUser.DisplayOrUserName())}
                 """;

            switch (this.PageBoardContext.BoardSettings.SpamPostHandling)
            {
                case SpamPostHandling.DoNothing:
                    this.Get<ILogger<PostMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        description);
                    break;
                case SpamPostHandling.FlagMessageUnapproved:
                    this.spamApproved = false;
                    isPossibleSpamMessage = true;
                    this.Get<ILogger<PostMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, it was flagged as unapproved post.");
                    break;
                case SpamPostHandling.RejectMessage:
                    this.Get<ILogger<PostMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, post was rejected");
                    return this.PageBoardContext.Notify(this.GetText("SPAM_MESSAGE"), MessageTypes.danger);
                case SpamPostHandling.DeleteBanUser:
                    this.Get<ILogger<PostMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, user was deleted and banned");

                    await this.Get<IAspNetUsersHelper>().DeleteAndBanUserAsync(
                        this.PageBoardContext.PageUser,
                        this.PageBoardContext.MembershipUser,
                        this.PageBoardContext.PageUser.IP);

                    return this.Page();
            }
        }

        // Reply to topic
        var newMessage = await this.PostReplyHandleReplyToTopicAsync(this.spamApproved, q);

        var isApproved = newMessage.MessageFlags.IsApproved;

        // Create notification emails
        if (isApproved)
        {
            await this.Get<ISendNotification>().ToWatchingUsersAsync(newMessage);

            if (!this.PageBoardContext.IsGuest && this.PageBoardContext.PageUser.Activity)
            {
                // Handle Mentions and User Quoting
                MentionHelper.NotifyMentionedAndQuotedUsers(
                    message,
                    this.PageBoardContext.PageForumID,
                    this.PageBoardContext.PageTopicID,
                    newMessage.ID,
                    this.PageBoardContext.PageUserID);

                this.Get<IActivityStream>().AddReplyToStream(
                    this.PageBoardContext.PageUser,
                    this.PageBoardContext.PageTopicID,
                    newMessage.ID,
                    this.PageBoardContext.PageTopic.TopicName,
                    this.Input.Editor);
            }

            // regular redirect...
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Post,
                new {m = newMessage.ID, name = this.PageBoardContext.PageTopic.TopicName});
        }

        // Not Approved
        if (this.PageBoardContext.BoardSettings.EmailModeratorsOnModeratedPost)
        {
            // not approved, notify moderators
            await this.Get<ISendNotification>().ToModeratorsThatMessageNeedsApprovalAsync(
                this.PageBoardContext.PageForumID,
                newMessage.ID,
                isPossibleSpamMessage);
        }

        // Tell user that his message will have to be approved by a moderator
        return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Moderated);
    }

    /// <summary>
    /// Previews the new Message
    /// </summary>
    public IActionResult OnPostPreview()
    {
        this.Input.PreviewMessage = this.Input.Editor;

        return this.Page();
    }

    /// <summary>
    /// Checks if the message can be quoted by the current user.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>Returns if the message can be quoted</returns>
    private bool CanQuoteMessage(Message message)
    {
        // only posts of this topic, deleted and not approved posts (of others) only for moderators
        if (message.TopicID != this.PageBoardContext.PageTopicID)
        {
            return false;
        }

        return MessageAccessHelper.CanViewMessage(
            message,
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.ForumModeratorAccess);
    }

    /// <summary>
    /// Checks if the user can quote posts in the topic.
    /// </summary>
    /// <param name="topicInfo">The topic.</param>
    /// <returns>Returns if posts can be quoted</returns>
    private bool CanQuotePostCheck(Topic topicInfo)
    {
        // get topic and forum information
        var forumInfo = this.PageBoardContext.PageForum;

        if (topicInfo is null || forumInfo is null)
        {
            return false;
        }

        // Ederon : 9/9/2007 - moderator can reply to locked topics
        return (!forumInfo.ForumFlags.IsLocked && !topicInfo.TopicFlags.IsLocked)
               || (this.PageBoardContext.ForumModeratorAccess && this.PageBoardContext.ForumReplyAccess);
    }

    /// <summary>
    /// Initializes the quoted reply.
    /// </summary>
    /// <param name="message">
    /// The current TypedMessage.
    /// </param>
    private async Task InitQuotedReplyAsync(Message message)
    {
        var messageContent = BBCodeHelper.DecodeCodeBlocks(message.MessageText);

        if (this.PageBoardContext.BoardSettings.RemoveNestedQuotes)
        {
            messageContent = this.Get<IFormatMessage>().RemoveNestedQuotes(messageContent);
        }

        if (message.MessageFlags.IsHtml)
        {
            // If the message is in HTML but the editor uses YafBBCode, convert the message text to BBCode
            messageContent = await this.Get<IBBCodeService>().ConvertHtmlToBBCodeForEditAsync(messageContent);
        }

        // Ensure quoted replies have bad words removed from them
        messageContent = this.Get<IBadWordReplace>().Replace(messageContent);

        // Remove HIDDEN Text
        messageContent = this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(messageContent);

        // Quote the original message
        this.Input.Editor +=
            $"[quote={this.Get<IUserDisplayName>().GetNameById(message.UserID.ToType<int>())};{message.ID}]{messageContent}[/quote]\r\n"
                .TrimStart();
    }

    /// <summary>
    /// Updates Watch Topic based on controls/settings for user...
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    private async Task UpdateWatchTopicAsync(int userId, int topicId)
    {
        var topicWatchedId = await this.GetRepository<WatchTopic>().CheckAsync(userId, topicId);

        if (topicWatchedId.HasValue && !this.Input.TopicWatch)
        {
            // unsubscribe...
            await this.GetRepository<WatchTopic>().DeleteByIdAsync(topicWatchedId.Value);
        }
        else if (!topicWatchedId.HasValue && this.Input.TopicWatch)
        {
            // subscribe to this topic...
            await this.GetRepository<WatchTopic>().AddAsync(userId, topicId);
        }
    }

    /// <summary>
    /// Checks the forum moderate status.
    /// </summary>
    /// <param name="forumInfo">The forum information.</param>
    /// <param name="isNewTopic">if set to <c>true</c> [is new topic].</param>
    /// <returns>
    /// Returns if the forum needs to be moderated
    /// </returns>
    private bool CheckForumModerateStatus(Forum forumInfo, bool isNewTopic)
    {
        // User Moderate override
        if (this.PageBoardContext.PageUser.UserFlags.Moderated)
        {
            return true;
        }

        var forumModerated = forumInfo.ForumFlags.IsModerated;

        if (!forumModerated)
        {
            return false;
        }

        if (forumInfo.IsModeratedNewTopicOnly && !isNewTopic)
        {
            return false;
        }

        if (!forumInfo.ModeratedPostCount.HasValue || this.PageBoardContext.IsGuest)
        {
            return true;
        }

        var moderatedPostCount = forumInfo.ModeratedPostCount;

        return !(this.PageBoardContext.PageUser.NumPosts >= moderatedPostCount);
    }
}