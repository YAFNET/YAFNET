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
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;

/// <summary>
/// The post New Topic Page.
/// </summary>
public class PostTopicModel : ForumPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public PostTopicInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the Topic Priorities.
    /// </summary>
    public IReadOnlyCollection<SelectListItem> Priorities => StaticDataHelper.TopicPriorities();

    /// <summary>
    /// Gets or sets the date of the draft that was restored (or null).
    /// </summary>
    public DateTime? DraftRestored { get; set; }

    /// <summary>
    /// Gets a value indicating whether the user can publish the topic later (admins, moderators and users who can
    /// post sticky topics or announcements).
    /// </summary>
    public bool CanSchedule => !this.PageBoardContext.IsGuest && (this.PageBoardContext.IsAdmin
                                                                   || this.PageBoardContext.ForumModeratorAccess
                                                                   || this.PageBoardContext.ForumPriorityAccess);

    /// <summary>
    ///   The Spam Approved Indicator
    /// </summary>
    private bool spamApproved = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="PostTopicModel"/> class.
    /// </summary>
    public PostTopicModel()
        : base("POSTTOPIC", ForumPages.PostTopic)
    {
        this.PageBoardContext.CurrentForumPage.PageTitle = this.GetText("NEWTOPIC");
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);

        // add the "New Topic" page link last...
        this.PageBoardContext.PageLinks.AddLink(this.GetText("NEWTOPIC"));
    }

    /// <summary>
    /// Canceling Posting New Message Or editing Message.
    /// </summary>
    public IActionResult OnPostCancel()
    {
        // new topic -- cancel back to forum
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Topics,
            new {f = this.PageBoardContext.PageForumID, name = this.PageBoardContext.PageForum.Name});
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
    /// Handles verification of the PostReply. Adds java script message if there is a problem.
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

        if (HtmlTagHelper.StripHtml(this.Input.TopicSubject).IsNotSet())
        {
            this.PageBoardContext.Notify(this.GetText("POSTMESSAGE", "NEED_SUBJECT"), MessageTypes.warning);
            return false;
        }

        if (!this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.AllowCreateTopicsSameName) && this
                .GetRepository<Topic>().CheckForDuplicate(HtmlTagHelper.StripHtml(this.Input.TopicSubject).Trim()))
        {
            this.PageBoardContext.Notify(this.GetText("SUBJECT_EXISTS"), MessageTypes.warning);
            return false;
        }

        return true;
    }

    /// <summary>
    /// The user needs post access in the forum, locked forums only for moderators
    /// (all handlers, also when saving the topic).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (this.PageBoardContext.PageForumID == 0)
        {
            context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            return;
        }

        if (!this.PageBoardContext.ForumPostAccess
            || this.PageBoardContext.PageForum.ForumFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet()
    {
        this.Input = new PostTopicInputModel {
            Persistent = true
        };

        // the name of a guest (the entered name is kept when the page is shown again)
        if (this.PageBoardContext.IsGuest)
        {
            this.Input.From = this.PageBoardContext.PageUser.DisplayOrUserName();
        }

        // the forum and the post access are checked by OnPageHandlerExecuting
        this.Input.Priority = 0;

        // a new topic applies to the current version of the product of the forum
        this.Input.Version = ProductVersions.Current(this.PageBoardContext.PageForum.Versions);

        // update options...
        if (this.PageBoardContext.IsGuest)
        {
            return this.Page();
        }

        this.Input.TopicWatch = this.PageBoardContext.PageUser.AutoWatchTopics;

        // the draft the user saved in this forum
        var draft = this.GetRepository<Draft>().GetTopicDraft(
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.PageForumID);

        if (draft is not null)
        {
            this.Input.TopicSubject = draft.Subject;
            this.Input.TopicDescription = draft.Description;
            this.Input.Editor = draft.MessageText;
            this.DraftRestored = draft.Updated;
        }

        return this.Page();
    }

    /// <summary>
    /// The post reply handle new post.
    /// </summary>
    /// <returns>
    /// Returns the Message Id.
    /// </returns>
    protected async Task<Message> PostReplyHandleNewTopicAsync()
    {
        // Check if Forum is Moderated
        var isForumModerated = this.CheckForumModerateStatus(this.PageBoardContext.PageForum);

        // If Forum is Moderated
        if (isForumModerated)
        {
            this.spamApproved = false;
        }

        // Bypass Approval if Admin or Moderator
        if (this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess)
        {
            this.spamApproved = true;
        }

        // make message flags
        var messageFlags = new MessageFlags {
                                                IsHtml = false,
                                                IsBBCode = true,
                                                // the option is only shown to admins and moderators
                                                IsPersistent = (this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess)
                                                               && this.Input.Persistent,
                                                IsApproved = this.spamApproved
                                            };

        var messageText = this.Input.Editor;

        // Save to Db
        var (topic, message) = await this.GetRepository<Topic>().SaveNewAsync(
            this.PageBoardContext.PageForum,
            HtmlTagHelper.StripHtml(this.Input.TopicSubject),
            string.Empty,
            // only moderators and admins can style the topic title (the field is only shown to them)
            this.PageBoardContext.BoardSettings.UseStyledTopicTitles
            && (this.PageBoardContext.ForumModeratorAccess || this.PageBoardContext.IsAdmin)
                ? HtmlTagHelper.StripHtml(this.Input.TopicStyles)
                : string.Empty,
            HtmlTagHelper.StripHtml(this.Input.TopicDescription),
            HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(messageText)),
            this.PageBoardContext.PageUser,
            // sticky topics and announcements need priority access
            this.PageBoardContext.ForumPriorityAccess ? (short)Math.Clamp(this.Input.Priority, 0, 2) : (short)0,
            this.PageBoardContext.IsGuest ? this.Input.From : this.PageBoardContext.PageUser.Name,
            this.PageBoardContext.IsGuest ? this.Input.From : this.PageBoardContext.PageUser.DisplayName,
            this.HttpContext.GetUserRealIPAddress(),
            DateTime.UtcNow,
            messageFlags);

        message.Topic = topic;

        // the end of the priority (sticky or announcement)
        var priorityEnd = this.GetPriorityEnd(topic.Priority);

        if (priorityEnd.HasValue)
        {
            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { PriorityEnd = priorityEnd },
                t => t.ID == topic.ID);
        }

        // the event of the topic (members only, the fields are not shown to guests)
        if (!this.PageBoardContext.IsGuest && this.Input.Event is { AddEvent: true })
        {
            await TopicEventHelper.SaveAsync(topic.ID, this.Input.Event, this.PageBoardContext.PageUser.TimeZoneInfo);
        }

        // the topic is posted, its draft is not needed any more
        if (!this.PageBoardContext.IsGuest)
        {
            await this.GetRepository<Draft>().DeleteTopicDraftAsync(
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.PageForumID);
        }

        await this.UpdateWatchTopicAsync(this.PageBoardContext.PageUserID, topic.ID);

        return message;
    }

    /// <summary>
    /// Handles the PostReply click including: Replying, Editing and New post.
    /// </summary>
    public async Task<IActionResult> OnPostPostReplyAsync()
    {
        if (!this.IsPostReplyVerified() || !this.IsEventVerified())
        {
            return this.Page();
        }

        // the limits of a new member (posts a day, links)
        if (NewMemberHelper.CheckPost(this.PageBoardContext, this.Input.Editor, true) is { } newMemberError)
        {
            this.PageBoardContext.Notify(newMemberError, MessageTypes.warning);
            return this.Page();
        }

        // a topic that is published later (the time between two posts does not apply)
        var isScheduled = this.CanSchedule && this.Input.PublishAt.HasValue;

        if (!isScheduled && this.IsPostReplyDelay())
        {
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
                BBCodeHelper.StripBBCodeKeepLinks(HtmlTagHelper.StripHtml(HtmlTagHelper.CleanHtmlString(this.Input.Editor)))
                    .RemoveMultipleWhitespace(),
                this.PageBoardContext.IsGuest ? null : this.PageBoardContext.MembershipUser.Email,
                out var spamResult))
        {
            // Check content for spam
            var description = $"""
                               Spam Check detected possible SPAM ({spamResult})
                                                          posted by PageUser: {(this.PageBoardContext.IsGuest ? "Guest" : this.PageBoardContext.PageUser.DisplayOrUserName())}
                               """;

            switch (this.PageBoardContext.BoardSettings.SpamPostHandling)
            {
                case SpamPostHandling.DoNothing:
                    this.Get<ILogger<PostTopicModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        description);
                    break;
                case SpamPostHandling.FlagMessageUnapproved:
                    this.spamApproved = false;
                    isPossibleSpamMessage = true;
                    this.Get<ILogger<PostTopicModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, it was flagged as unapproved post.");
                    break;
                case SpamPostHandling.RejectMessage:
                    this.Get<ILogger<PostTopicModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, post was rejected");
                    return this.PageBoardContext.Notify(this.GetText("SPAM_MESSAGE"), MessageTypes.danger);
                case SpamPostHandling.DeleteBanUser:
                    this.Get<ILogger<PostTopicModel>>().SpamMessageDetected(
                        this.PageBoardContext.PageUserID,
                        $"{description}, user was deleted and banned");

                    await this.Get<IAspNetUsersHelper>().DeleteAndBanUserAsync(
                        this.PageBoardContext.PageUser,
                        this.PageBoardContext.MembershipUser,
                        this.PageBoardContext.PageUser.IP);

                    return this.Page();
            }
        }

        if (isScheduled)
        {
            // it can't wait for the approval before it is published, it is refused
            return isPossibleSpamMessage
                       ? this.PageBoardContext.Notify(this.GetText("SPAM_MESSAGE"), MessageTypes.danger)
                       : await this.ScheduleAsync();
        }

        // New Topic
        var newMessage = await this.PostReplyHandleNewTopicAsync();

        // Add tags (also to a topic that needs the approval and without the activity stream of the user)
        if (this.Input.TagsValue.IsSet())
        {
            await this.GetRepository<TopicTag>().AddTagsToTopicAsync(
                this.Input.TagsValue,
                newMessage.TopicID,
                this.Get<ILocalization>().GetText("COMMON", "COMMON_WORDS").StringToList(','));

            // the post was added to the search index before the tags were saved
            await this.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(newMessage.TopicID);
        }

        // the version of the product the topic applies to
        if (ProductVersions.Find(this.Input.Version, this.PageBoardContext.PageForum.Versions) is { } version)
        {
            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { Version = version },
                t => t.ID == newMessage.TopicID);
        }

        // Check if message is approved
        var isApproved = newMessage.MessageFlags.IsApproved;

        // vzrus^ the poll access controls are enabled and this is a new topic - we add the variables
        var attachPollParameter = this.PageBoardContext.ForumPollAccess;

        // Create notification emails
        if (isApproved)
        {
            await this.Get<ISendNotification>().ToWatchingUsersAsync(newMessage, true);

            if (!this.PageBoardContext.IsGuest && this.PageBoardContext.PageUser.Activity)
            {
                // Handle Mentions and User Quoting
                MentionHelper.NotifyMentionedAndQuotedUsers(
                    message,
                    this.PageBoardContext.PageForumID,
                    newMessage.TopicID,
                    newMessage.ID,
                    this.PageBoardContext.PageUserID);

                this.Get<IActivityStream>().AddTopicToStream(
                    this.PageBoardContext.PageUser,
                    newMessage.TopicID,
                    newMessage.ID,
                    HtmlTagHelper.StripHtml(this.Input.TopicSubject),
                    message);
            }

            if (!attachPollParameter || !this.Input.AddPoll)
            {
                // regular redirect...
                return this.Get<ILinkBuilder>().Redirect(
                    ForumPages.Posts,
                    new {t = newMessage.TopicID, name = newMessage.Topic.TopicName});
            }

            // poll edit redirect...
            return this.Get<ILinkBuilder>().Redirect(ForumPages.PollEdit, new {t = newMessage.TopicID});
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

        // 't' variable is required only for poll and this is a attach poll token for attachments page
        if (!this.Input.AddPoll)
        {
            attachPollParameter = false;
        }

        // Tell user that his message will have to be approved by a moderator
        if (!attachPollParameter)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Moderated);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.PollEdit,
            new {ra = 1, t = newMessage.TopicID, f = this.PageBoardContext.PageForumID});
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
        // all guests are the same user
        if (this.PageBoardContext.IsGuest)
        {
            return;
        }

        if (this.Input.TopicWatch)
        {
            // subscribe to this topic...
            await this.GetRepository<WatchTopic>().AddAsync(userId, topicId);
        }
    }

    /// <summary>
    /// Checks the forum moderate status of a new topic.
    /// </summary>
    /// <param name="forumInfo">The forum information.</param>
    /// <returns>
    /// Returns if the forum needs to be moderated
    /// </returns>
    private bool CheckForumModerateStatus(Forum forumInfo)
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

        if (!forumInfo.ModeratedPostCount.HasValue || this.PageBoardContext.IsGuest)
        {
            return true;
        }

        var moderatedPostCount = forumInfo.ModeratedPostCount;

        return !(this.PageBoardContext.PageUser.NumPosts >= moderatedPostCount);
    }

    /// <summary>
    /// Checks the event of the topic (a message shows the error).
    /// </summary>
    /// <returns>Whether the event can be saved.</returns>
    private bool IsEventVerified()
    {
        if (this.PageBoardContext.IsGuest || this.Input.Event is not { AddEvent: true })
        {
            return true;
        }

        // a scheduled topic gets its event when it is published (edit the first post)
        var error = this.CanSchedule && this.Input.PublishAt.HasValue
                        ? "SCHEDULED_EVENT"
                        : TopicEventHelper.Validate(this.Input.Event);

        if (error is null)
        {
            return true;
        }

        this.PageBoardContext.Notify(this.GetText("CALENDAR", error), MessageTypes.warning);

        return false;
    }

    /// <summary>
    /// Gets the end of the priority the user entered (UTC), only for a sticky topic or an announcement.
    /// </summary>
    /// <param name="priority">The priority of the topic.</param>
    /// <returns>The end of the priority, null: it stays.</returns>
    private DateTime? GetPriorityEnd(short priority)
    {
        if (priority == 0 || !this.PageBoardContext.ForumPriorityAccess || !this.Input.PriorityEnd.HasValue)
        {
            return null;
        }

        return DateTimeHelper.UserTimeToUtc(this.Input.PriorityEnd.Value, this.PageBoardContext.PageUser.TimeZoneInfo);
    }

    /// <summary>
    /// Saves the topic as a scheduled topic: the scheduled topics task publishes it at the time in the name of the
    /// user (the draft is deleted, the topic is listed in My Drafts until then).
    /// </summary>
    /// <returns>My Drafts.</returns>
    private async Task<IActionResult> ScheduleAsync()
    {
        var publishAt = DateTimeHelper.UserTimeToUtc(this.Input.PublishAt!.Value, this.PageBoardContext.PageUser.TimeZoneInfo);

        if (publishAt <= DateTime.UtcNow.AddMinutes(1))
        {
            return this.PageBoardContext.Notify(this.GetText("POSTTOPIC", "PUBLISH_AT_PAST"), MessageTypes.warning);
        }

        var priority = this.PageBoardContext.ForumPriorityAccess ? (short)Math.Clamp(this.Input.Priority, 0, 2) : (short)0;

        var subject = HtmlTagHelper.StripHtml(this.Input.TopicSubject).Trim();
        var tags = this.Input.TagsValue;

        await this.GetRepository<ScheduledTopic>().InsertAsync(
            new ScheduledTopic
            {
                UserID = this.PageBoardContext.PageUserID,
                ForumID = this.PageBoardContext.PageForumID,
                Subject = subject.Length > 100 ? subject[..100] : subject,
                Description = HtmlTagHelper.StripHtml(this.Input.TopicDescription).Truncate(255),
                Styles = this.PageBoardContext.BoardSettings.UseStyledTopicTitles
                         && (this.PageBoardContext.ForumModeratorAccess || this.PageBoardContext.IsAdmin)
                             ? HtmlTagHelper.StripHtml(this.Input.TopicStyles).Truncate(255)
                             : null,
                MessageText = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(this.Input.Editor)),
                Priority = priority,
                PriorityEnd = this.GetPriorityEnd(priority),
                Tags = tags.IsSet() && tags.Length <= 255 ? tags : null,
                Version = ProductVersions.Find(this.Input.Version, this.PageBoardContext.PageForum.Versions),
                Persistent = (this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess) && this.Input.Persistent,
                Watch = this.Input.TopicWatch,
                IP = this.HttpContext.GetUserRealIPAddress(),
                PublishAt = publishAt,
                Created = DateTime.UtcNow
            });

        await this.GetRepository<Draft>().DeleteTopicDraftAsync(
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.PageForumID);

        this.PageBoardContext.SessionNotify(
            this.GetTextFormatted("SCHEDULED", this.Get<IDateTimeService>().FormatDateTime(publishAt)),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.MyDrafts);
    }
}
