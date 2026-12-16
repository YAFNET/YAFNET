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

using YAF.Types.Models;

namespace YAF.Pages;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Interfaces.Identity;

/// <summary>
/// The Edit message Page.
/// </summary>
public class EditMessageModel : ForumPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditMessageInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the Topic Priorities.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> Priorities => StaticDataHelper.TopicPriorities();

    /// <summary>
    /// Initializes a new instance of the <see cref="EditMessageModel"/> class.
    /// </summary>
    public EditMessageModel()
        : base("POSTMESSAGE", ForumPages.EditMessage)
    {
        this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("EDIT");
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
    /// Handles verification of the PostReply. Adds javascript message if there is a problem.
    /// </summary>
    /// <returns>
    /// true if everything is verified
    /// </returns>
    private bool IsPostReplyVerified()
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
            this.Input.From = this.Input.From[..100];

            this.PageBoardContext.Notify(this.GetText("GUEST_NAME_TOOLONG"), MessageTypes.warning);

            return false;
        }

        // a guest can't use the name of a member (the post looked like a post of the member)
        if (this.PageBoardContext.IsGuest && UserHelper.IsMemberName(this.Input.From, this.PageBoardContext.PageBoardID))
        {
            this.PageBoardContext.Notify(this.GetText("POSTMESSAGE", "GUEST_NAME_EXISTS"), MessageTypes.warning);
            return false;
        }

        // the event of the topic
        if (this.CanEditEvent && TopicEventHelper.Validate(this.Input.Event) is { } eventError)
        {
            this.PageBoardContext.Notify(this.GetText("CALENDAR", eventError), MessageTypes.warning);
            return false;
        }

        // the subject field is only shown (and saved) when the user can edit the topic
        if (this.CanEditTopic)
        {
            if (this.Input.TopicSubject.IsNotSet())
            {
                this.PageBoardContext.Notify(this.GetText("NEED_SUBJECT"), MessageTypes.warning);
                return false;
            }

            // a changed subject must not be the subject of another topic (the same check as for a new topic)
            var subject = HtmlTagHelper.StripHtml(this.Input.TopicSubject).Trim();

            if (!this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.AllowCreateTopicsSameName)
                && !subject.Equals(this.PageBoardContext.PageTopic.TopicName.Trim(), StringComparison.OrdinalIgnoreCase)
                && this.GetRepository<Topic>().CheckForDuplicate(subject, this.PageBoardContext.PageTopicID))
            {
                this.PageBoardContext.Notify(this.GetText("SUBJECT_EXISTS"), MessageTypes.warning);
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Only the author (or a moderator) can edit the post, also when saving (all handlers).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageMessage is null || !this.CanEditPostCheck())
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Input = new EditMessageInputModel();

        // the post and the edit rights (also of a closed topic) are checked by OnPageHandlerExecuting
        if (!this.PageBoardContext.ForumPostAccess && !this.PageBoardContext.ForumReplyAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        this.Input.Priority = 0;

        // update options...
        if (!this.PageBoardContext.IsGuest)
        {
            if (this.PageBoardContext.PageTopicID > 0)
            {
                var item = await this.GetRepository<WatchTopic>().CheckAsync(
                    this.PageBoardContext.PageUserID,
                    this.PageBoardContext.PageTopicID);

                this.Input.TopicWatch = item.HasValue;
            }
            else
            {
                this.Input.TopicWatch = this.PageBoardContext.PageUser.AutoWatchTopics;
            }
        }

        // editing a message...
        await this.InitEditedPostAsync();

        return this.Page();
    }

    /// <summary>
    /// Gets a value indicating whether the user can change the subject, description and tags of the topic: the
    /// topic starter in the own post or a moderator (not a member who edits a wiki post of someone else).
    /// </summary>
    public bool CanEditTopic =>
        this.PageBoardContext.PageTopic.UserID == this.PageBoardContext.PageMessage.UserID
        && this.PageBoardContext.PageMessage.UserID == this.PageBoardContext.PageUserID
        || this.PageBoardContext.ForumModeratorAccess;

    /// <summary>
    /// Gets a value indicating whether the user can change the version of the product the topic applies to: in the
    /// first post, like the subject, when the forum has versions.
    /// </summary>
    public bool CanEditVersion =>
        this.PageBoardContext.PageMessage.Position == 0 && this.CanEditTopic
                                                        && ProductVersions.Parse(this.PageBoardContext.PageForum.Versions).Count > 0;

    /// <summary>
    /// Gets a value indicating whether the user can change the event of the topic: in the first post, like the
    /// subject.
    /// </summary>
    public bool CanEditEvent =>
        !this.PageBoardContext.IsGuest && this.PageBoardContext.PageMessage.Position == 0 && this.CanEditTopic;

    /// <summary>
    /// The create page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        // add topic link...
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        // editing..
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT"));
    }

    /// <summary>
    /// The post reply handle edit post.
    /// </summary>
    /// <returns>
    /// Returns the Message Id
    /// </returns>
    private async Task<Message> PostReplyHandleEditPostAsync(bool isPossibleSpamMessage)
    {
        var subjectSave = string.Empty;
        var descriptionSave = string.Empty;
        // the topic keeps its styles when the user can not change them (the field is not shown)
        var stylesSave = this.PageBoardContext.PageTopic.Styles;

        if (this.CanEditTopic)
        {
            // the same as for a new topic: no html
            subjectSave = HtmlTagHelper.StripHtml(this.Input.TopicSubject);
            descriptionSave = HtmlTagHelper.StripHtml(this.Input.TopicDescription);
        }

        if (this.PageBoardContext.BoardSettings.UseStyledTopicTitles
            && (this.PageBoardContext.ForumModeratorAccess || this.PageBoardContext.IsAdmin))
        {
            stylesSave = HtmlTagHelper.StripHtml(this.Input.TopicStyles);
        }

        // Mek Suggestion: This should be removed, resetting flags on edit is a bit lame.
        // Ederon : now it should be better, but all this code around forum/topic/message flags needs revamp
        // retrieve message flags
        // only admins and moderators see (and change) the persistent option, the message keeps it otherwise
        var currentFlags = this.PageBoardContext.PageMessage.MessageFlags;

        var messageFlags = new MessageFlags(this.PageBoardContext.PageMessage.Flags) {
                               IsHtml = false,
                               IsBBCode = true,
                               IsPersistent = this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess
                                                  ? this.Input.Persistent
                                                  : currentFlags.IsPersistent
                           };

        this.PageBoardContext.PageMessage.Flags = messageFlags.BitValue;

        // a member who edits a wiki post is no moderator (the post shows who edited it)
        var isModeratorChanged = this.PageBoardContext.PageUserID != this.PageBoardContext.PageMessage.UserID
                                 && (this.PageBoardContext.ForumModeratorAccess || this.PageBoardContext.IsAdmin);

        var messageUser = await this.GetRepository<User>().GetByIdAsync(this.PageBoardContext.PageMessage.UserID);

        var messageText = this.Input.Editor;

        await this.GetRepository<Message>().UpdateAsync(
            // without priority access (the field is not shown) the topic keeps its priority
            this.PageBoardContext.ForumPriorityAccess
                ? (short)Math.Clamp(this.Input.Priority, 0, 2)
                : this.PageBoardContext.PageTopic.Priority,
            HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(messageText)),
            descriptionSave,
            string.Empty,
            stylesSave,
            subjectSave,
            this.Input.ReasonEditor.EncodeToLength(this.HtmlEncode, 100),
            isModeratorChanged,
            this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage,
            this.PageBoardContext.PageForum,
            messageUser,
            this.PageBoardContext.PageUserID,
            isPossibleSpamMessage);

        if (isModeratorChanged)
        {
            await this.Get<IModerationLog>().AddAsync(
                ModerationActionType.EditPost,
                this.PageBoardContext.PageMessage.UserID,
                this.PageBoardContext.PageTopic,
                this.PageBoardContext.PageMessage.ID,
                this.Input.ReasonEditor);
        }

        // the end of the priority (sticky or announcement), with the priority field
        if (this.PageBoardContext.ForumPriorityAccess)
        {
            DateTime? priorityEnd = this.Input.Priority > 0 && this.Input.PriorityEnd.HasValue
                                        ? DateTimeHelper.UserTimeToUtc(
                                            this.Input.PriorityEnd.Value,
                                            this.PageBoardContext.PageUser.TimeZoneInfo)
                                        : null;

            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { PriorityEnd = priorityEnd },
                t => t.ID == this.PageBoardContext.PageTopicID);
        }

        // the version of the product the topic applies to (a version the forum no longer has is kept)
        if (this.CanEditVersion)
        {
            var topicVersion = this.PageBoardContext.PageTopic.Version;

            var version = ProductVersions.Find(this.Input.Version, this.PageBoardContext.PageForum.Versions)
                          ?? (topicVersion.IsSet() && string.Equals(this.Input.Version, topicVersion, StringComparison.OrdinalIgnoreCase)
                                  ? topicVersion
                                  : null);

            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { Version = version },
                t => t.ID == this.PageBoardContext.PageTopicID);
        }

        // the event of the topic (the fields are only shown in the first post)
        if (this.CanEditEvent)
        {
            await TopicEventHelper.SaveAsync(
                this.PageBoardContext.PageTopicID,
                this.Input.Event,
                this.PageBoardContext.PageUser.TimeZoneInfo);
        }

        // Update Topic Tags, only when the tags are shown in the form (topic starter or moderator),
        // otherwise editing a reply would remove the tags of the topic
        if (this.CanEditTopic)
        {
            await this.GetRepository<TopicTag>().DeleteAsync(x => x.TopicID == this.PageBoardContext.PageTopicID);

            await this.GetRepository<TopicTag>().AddTagsToTopicAsync(this.Input.TagsValue, this.PageBoardContext.PageTopicID);

            // the search finds the topic with the changed tags
            await this.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(this.PageBoardContext.PageTopicID);
        }

        await this.UpdateWatchTopicAsync(this.PageBoardContext.PageUserID, this.PageBoardContext.PageTopicID);

        return this.PageBoardContext.PageMessage;
    }

    /// <summary>
    /// Handles the PostReply click including: Replying, Editing and New post.
    /// </summary>
    public async Task<IActionResult> OnPostPostReplyAsync()
    {
        if (!this.IsPostReplyVerified())
        {
            return this.Page();
        }

        if (!this.PageBoardContext.ForumEditAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // a new member can not add links by editing (the post is no new post)
        if (NewMemberHelper.CheckPost(this.PageBoardContext, this.Input.Editor, false) is { } newMemberError)
        {
            this.PageBoardContext.Notify(newMemberError, MessageTypes.warning);
            return this.Page();
        }

        var isPossibleSpamMessage = false;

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
                                            posted by User: {(this.PageBoardContext.IsGuest ? "Guest" : this.PageBoardContext.PageUser.DisplayOrUserName())}
                 """;

            switch (this.PageBoardContext.BoardSettings.SpamPostHandling)
            {
                case SpamPostHandling.DoNothing:
                    this.Get<ILogger<EditMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        description);
                    break;
                case SpamPostHandling.FlagMessageUnapproved:
                    isPossibleSpamMessage = true;
                    this.Get<ILogger<EditMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, it was flagged as unapproved post.");
                    break;
                case SpamPostHandling.RejectMessage:
                    this.Get<ILogger<EditMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, post was rejected");
                    return this.PageBoardContext.Notify(this.GetText("SPAM_MESSAGE"), MessageTypes.danger);
                case SpamPostHandling.DeleteBanUser:
                    this.Get<ILogger<EditMessageModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, user was deleted and banned");

                    await this.Get<IAspNetUsersHelper>().DeleteAndBanUserAsync(
                        this.PageBoardContext.PageUser,
                        this.PageBoardContext.MembershipUser,
                        this.PageBoardContext.PageUser.IP);

                    return this.Page();
            }
        }

        // Edit existing post
        var editMessage = await this.PostReplyHandleEditPostAsync(isPossibleSpamMessage);

        // Check if message is approved (an edit found as spam is not approved any more)
        var isApproved = !isPossibleSpamMessage && editMessage.MessageFlags.IsApproved;

        var messageId = editMessage.ID;

        // Create notification emails
        if (isApproved)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Post,
                new {m = messageId, name = this.PageBoardContext.PageTopic.TopicName});
        }

        // Not Approved
        if (this.PageBoardContext.BoardSettings.EmailModeratorsOnModeratedPost)
        {
            // not approved, notify moderators
            await this.Get<ISendNotification>().ToModeratorsThatMessageNeedsApprovalAsync(
                this.PageBoardContext.PageForumID,
                messageId.ToType<int>(),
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
    /// The can edit post check.
    /// </summary>
    /// <returns>
    /// Returns if user can edit post check.
    /// </returns>
    private bool CanEditPostCheck()
    {
        var message = this.PageBoardContext.PageMessage;

        // locked by a moderator
        var postLocked = message.MessageFlags.IsLocked;

        // the lock period starts when the post was written, editing does not extend it
        if (!postLocked && !this.PageBoardContext.IsAdmin && this.PageBoardContext.BoardSettings.LockPosts > 0
            && message.Posted.AddDays(this.PageBoardContext.BoardSettings.LockPosts) < DateTime.UtcNow)
        {
            postLocked = true;
        }

        // get  forum information
        var forumInfo = this.PageBoardContext.PageForum;

        // moderators can edit in locked topics, everybody needs edit access (all guests are the same user:
        // a guest can only edit the guest posts of the own address, like the edit button of the post)
        return (!postLocked && !forumInfo.ForumFlags.IsLocked && !this.PageBoardContext.PageTopic.TopicFlags.IsLocked
                && message.UserID == this.PageBoardContext.PageUserID
                && (!this.PageBoardContext.IsGuest || message.IP == this.HttpContext.GetUserRealIPAddress())
                || this.PageBoardContext.ForumModeratorAccess) && this.PageBoardContext.ForumEditAccess
               || WikiPostHelper.CanEditAsWiki(
                   this.PageBoardContext,
                   message.MessageFlags,
                   this.PageBoardContext.PageTopic.TopicFlags,
                   forumInfo.ForumFlags);
    }

    /// <summary>
    /// The initializes the edited post.
    /// </summary>
    private async Task InitEditedPostAsync()
    {
        if (this.PageBoardContext.PageMessage.MessageFlags.IsHtml)
        {
            // If the message is in HTML but the editor uses YafBBCode, convert the message text to BBCode
            this.PageBoardContext.PageMessage.MessageText = await this.Get<IBBCodeService>()
                .ConvertHtmlToBBCodeForEditAsync(this.PageBoardContext.PageMessage.MessageText);
        }

        this.Input.Editor = BBCodeHelper.DecodeCodeBlocks(this.PageBoardContext.PageMessage.MessageText);

        this.Input.TopicSubject = HttpUtility.HtmlDecode(this.PageBoardContext.PageTopic.TopicName);
        this.Input.TopicDescription = HttpUtility.HtmlDecode(this.PageBoardContext.PageTopic.Description);

        this.Input.TopicStyles = this.PageBoardContext.PageTopic.Styles;

        this.Input.Version = this.PageBoardContext.PageTopic.Version;

        this.Input.Priority = this.PageBoardContext.PageTopic.Priority;

        // the end of the priority in the time zone of the user (minutes, the field has no seconds)
        if (this.PageBoardContext.PageTopic.PriorityEnd is { } priorityEnd)
        {
            var userTime = this.Get<IDateTimeService>().GetUserDateTime(priorityEnd, this.PageBoardContext.PageUser.TimeZoneInfo);

            this.Input.PriorityEnd = userTime.AddSeconds(-userTime.Second).AddMilliseconds(-userTime.Millisecond);
        }

        if (this.CanEditEvent)
        {
            this.Input.Event = TopicEventHelper.ToInput(
                this.GetRepository<TopicEvent>().GetByTopic(this.PageBoardContext.PageTopicID),
                this.PageBoardContext.PageUser.TimeZoneInfo);
        }

        this.Input.ReasonEditor = HttpUtility.HtmlDecode(this.PageBoardContext.PageMessage.EditReason);
        this.Input.Persistent = this.PageBoardContext.PageMessage.MessageFlags.IsPersistent;

        var topicsList = this.GetRepository<TopicTag>().List(this.PageBoardContext.PageTopicID);

        if (topicsList.Count == 0)
        {
            return;
        }

        this.Input.TagsValue = topicsList.Select(t => t.Item2.TagName).ToDelimitedString(",");
        this.Input.Tags = topicsList.Select(t => t.Item2.TagName);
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
}