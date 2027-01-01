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

namespace YAF.Core.Controllers.Modals;

using System;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The dialogs of the topic page: edit topic, move topic and quick reply.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class PostsModalController : ForumBaseController
{
    /// <summary>
    /// Moves the current topic to another forum, optionally leaving a link in the old forum. Only moderators of the forum
    /// can call it, and only into a forum they moderate.
    /// </summary>
    /// <param name="model">The target forum and the options of the link in the old forum.</param>
    /// <returns>The url of the topic list of the old forum, or an error message for the dialog when the target is the
    /// same forum or the user does not moderate it.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("MoveTopic")]
    [Authorization(AuthorizationAccess.ModeratorAccess)]
    public async Task<IActionResult> MoveTopic([FromBody] MoveTopicModal model)
    {
        // the topic was erased while the dialog was open
        if (this.PageBoardContext.PageTopic is null || this.PageBoardContext.PageForum is null)
        {
            return this.Ok(new MessageModalNotification(
                this.GetText("INFO", "TITLE_ACCESSDENIED"),
                MessageTypes.danger));
        }

        if (model.ForumListSelected == this.PageBoardContext.PageForum.ID)
        {
            return this.Ok(new MessageModalNotification(
                this.GetText("MODERATE", "MOVE_TO_DIFFERENT"),
                MessageTypes.danger));
        }

        // the topic can only be moved to a forum the user moderates (of this board)
        if (!await this.GetRepository<ActiveAccess>().ExistsAsync(
                x => x.UserID == this.PageBoardContext.PageUserID && x.ForumID == model.ForumListSelected &&
                     (x.ModeratorAccess || x.IsAdmin)))
        {
            return this.Ok(new MessageModalNotification(
                this.GetText("INFO", "TITLE_ACCESSDENIED"),
                MessageTypes.danger));
        }

        // Ederon : 7/14/2007
        await this.GetRepository<Topic>().MoveAsync(
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageForum.ID,
            model.ForumListSelected,
            model.LeavePointer,
            model.LinkDays);

        var newForum = await this.GetRepository<Forum>().GetByIdAsync(model.ForumListSelected);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.MoveTopic,
            this.PageBoardContext.PageTopic.UserID,
            this.PageBoardContext.PageTopic,
            details: newForum?.Name);

        return this.Ok(
            this.Get<ILinkBuilder>().GetLink(
                ForumPages.Topics,
                new { f = this.PageBoardContext.PageForum.ID, name = this.PageBoardContext.PageForum.Name }));
    }

    /// <summary>
    /// Saves the title and the options of the current topic (tags, priority, version, event, ...). Moderators of the forum
    /// and the topic starter can call it (see <see cref="TopicEditHelper.CanEditAsync"/>).
    /// </summary>
    /// <param name="model">The title and the options.</param>
    /// <returns>An empty answer (the dialog loads the page again), or an error message for the dialog.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("EditTopic")]
    [Authorize]
    public async Task<IActionResult> EditTopic([FromBody] EditTopicModal model)
    {
        if (!await TopicEditHelper.CanEditAsync(this.PageBoardContext))
        {
            return this.Ok(new MessageModalNotification(this.GetText("INFO", "TITLE_ACCESSDENIED"), MessageTypes.danger));
        }

        if (TopicEditHelper.ValidateSubject(this.PageBoardContext, model.Subject) is { } subjectError)
        {
            return this.Ok(new MessageModalNotification(this.GetText("POSTMESSAGE", subjectError), MessageTypes.warning));
        }

        if (TopicEventHelper.Validate(model) is { } eventError)
        {
            return this.Ok(new MessageModalNotification(this.GetText("CALENDAR", eventError), MessageTypes.warning));
        }

        await TopicEditHelper.SaveAsync(this.PageBoardContext, model);

        // only written when the topic is the topic of another user
        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.EditTopic,
            this.PageBoardContext.PageTopic.UserID,
            this.PageBoardContext.PageTopic);

        return this.Ok();
    }

    /// <summary>
    /// Posts the reply of the quick reply dialog to the current topic, with the same checks as the reply page: the reply
    /// access, the post size, the flood delay, the limits of new members, the spam check and the moderation of the forum.
    /// </summary>
    /// <param name="model">The text of the reply and the watch topic option.</param>
    /// <returns>The url of the new post, the url of the info page when the post has to be approved, or a message for
    /// the dialog when the reply is refused.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Reply")]
    public async Task<IActionResult> Reply([FromBody] QuickReplyModal model)
    {
        try
        {
            // the topic comes from the request: check the same access rights as the reply page
            if (!this.CanReply())
            {
                return this.Ok(new MessageModalNotification(this.GetText("INFO", "ACCESSDENIED"), MessageTypes.danger));
            }

            if (model.QuickReplyEditor.IsNotSet())
            {
                // EMPTY_MESSAGE is on many pages: without the page the text of the first one (achievements) was shown
                return this.Ok(new MessageModalNotification(this.GetText("POSTS", "EMPTY_MESSAGE"), MessageTypes.warning));
            }

            // No need to check whitespace if they are actually posting something
            if (this.PageBoardContext.BoardSettings.MaxPostSize > 0
                && model.QuickReplyEditor.Length >= this.PageBoardContext.BoardSettings.MaxPostSize)
            {
                return this.Ok(new MessageModalNotification(this.GetText("ISEXCEEDED"), MessageTypes.warning));
            }

            // all guests are the same user: the delay of a guest is the one of the address
            var lastPosted = this.PageBoardContext.IsGuest
                                 ? this.GetRepository<Message>().GetUserLastPosted(
                                     this.PageBoardContext.PageUserID,
                                     this.HttpContext.GetUserRealIPAddress())
                                 : this.PageBoardContext.LastPosted;

            if (!(this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess)
                && this.PageBoardContext.BoardSettings.PostFloodDelay > 0
                && lastPosted.HasValue && lastPosted
                > DateTime.UtcNow.AddSeconds(-this.PageBoardContext.BoardSettings.PostFloodDelay))
            {
                return this.Ok(
                    new MessageModalNotification(
                        this.GetTextFormatted(
                            "wait",
                            (int)Math.Ceiling((lastPosted.Value
                             - DateTime.UtcNow.AddSeconds(-this.PageBoardContext.BoardSettings.PostFloodDelay))
                            .TotalSeconds)),
                        MessageTypes.warning));
            }

            // the limits of a new member (posts a day, links)
            if (NewMemberHelper.CheckPost(this.PageBoardContext, model.QuickReplyEditor, true) is { } newMemberError)
            {
                return this.Ok(new MessageModalNotification(newMemberError, MessageTypes.warning));
            }

            // post message... (prepared like the other post forms, the content of code blocks is encoded)
            var message = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(model.QuickReplyEditor));

            // SPAM Check

            // Check if Forum is Moderated
            var isForumModerated = this.CheckForumModerateStatus(this.PageBoardContext.PageForum);

            var spamApproved = true;
            var isPossibleSpamMessage = false;

            // Check for SPAM
            if (!this.PageBoardContext.IsAdmin && !this.PageBoardContext.ForumModeratorAccess
                && this.Get<ISpamCheck>().CheckPostForSpam(
                    this.PageBoardContext.IsGuest ? "Guest" : this.PageBoardContext.PageUser.DisplayOrUserName(),
                    this.HttpContext.GetUserRealIPAddress(),
                    message,
                    this.PageBoardContext.IsGuest ? null : this.PageBoardContext.MembershipUser.Email,
                    out var spamResult))
            {
                var description =
                    $"""
                     Spam Check detected possible SPAM ({spamResult}) Original message: [{message}]
                                                    posted by User: {(this.PageBoardContext.IsGuest ? "Guest" : this.PageBoardContext.PageUser.DisplayOrUserName())}
                     """;

                switch (this.PageBoardContext.BoardSettings.SpamPostHandling)
                {
                    case SpamPostHandling.DoNothing:
                        this.Get<ILogger<PostsModalController>>().SpamMessageDetected(
                            this.PageBoardContext.PageUserID,
                            description);
                        break;
                    case SpamPostHandling.FlagMessageUnapproved:
                        spamApproved = false;
                        isPossibleSpamMessage = true;
                        this.Get<ILogger<PostsModalController>>().SpamMessageDetected(
                            this.PageBoardContext.PageUserID,
                            $"{description}, it was flagged as unapproved post");
                        break;
                    case SpamPostHandling.RejectMessage:
                        this.Get<ILogger<PostsModalController>>().SpamMessageDetected(
                            this.PageBoardContext.PageUserID,
                            $"{description}, post was rejected");

                        return this.Ok(new MessageModalNotification(this.GetText("SPAM_MESSAGE"), MessageTypes.danger));
                    case SpamPostHandling.DeleteBanUser:
                        this.Get<ILogger<PostsModalController>>().SpamMessageDetected(
                            this.PageBoardContext.PageUserID,
                            $"{description}, user was deleted and banned");

                        await this.Get<IAspNetUsersHelper>().DeleteAndBanUserAsync(
                            this.PageBoardContext.PageUser,
                            this.PageBoardContext.MembershipUser,
                            this.PageBoardContext.PageUser.IP);
                        return this.Ok();
                }
            }

            // the watch topic option of the dialog (also for admins and moderators)
            if (!this.PageBoardContext.IsGuest)
            {
                await this.UpdateWatchTopicAsync(this.PageBoardContext.PageUserID, this.PageBoardContext.PageTopicID, model.TopicWatch);
            }

            // If Forum is Moderated
            if (isForumModerated)
            {
                spamApproved = false;
            }

            // Bypass Approval if Admin or Moderator
            if (this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess)
            {
                spamApproved = true;
            }

            var messageFlags = new MessageFlags
            {
                IsHtml = false,
                IsBBCode = true,
                IsApproved = spamApproved
            };

            // Bypass Approval if Admin or Moderator.
            var newMessage = await this.GetRepository<Message>().SaveNewAsync(
                this.PageBoardContext.PageForum,
                this.PageBoardContext.PageTopic,
                this.PageBoardContext.PageUser,
                message,
                null,
                this.HttpContext.GetUserRealIPAddress(),
                DateTime.UtcNow,
                null,
                messageFlags);

            newMessage.Topic = this.PageBoardContext.PageTopic;

            // the reply is posted, its draft is not needed any more
            if (!this.PageBoardContext.IsGuest)
            {
                await this.GetRepository<Draft>().DeleteReplyDraftAsync(
                    this.PageBoardContext.PageUserID,
                    this.PageBoardContext.PageTopicID);
            }

            if (messageFlags.IsApproved)
            {
                // send new post notification to users watching this topic/forum
                await this.Get<ISendNotification>().ToWatchingUsersAsync(newMessage);

                if (!this.PageBoardContext.IsGuest && this.PageBoardContext.PageUser.Activity)
                {
                    // the mentioned and quoted users (like for the reply page)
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
                        message);
                }

                // redirect to newly posted message
                return this.Ok(this.Get<ILinkBuilder>().GetMessageLink(this.PageBoardContext.PageTopic, newMessage.ID));
            }

            if (this.PageBoardContext.BoardSettings.EmailModeratorsOnModeratedPost)
            {
                // not approved, notify moderators
                await this.Get<ISendNotification>().ToModeratorsThatMessageNeedsApprovalAsync(
                    this.PageBoardContext.PageForumID,
                    newMessage.ID,
                    isPossibleSpamMessage);
            }

            // tell the user that the reply has to be approved by a moderator
            return this.Ok(this.Get<ILinkBuilder>().GetLink(ForumPages.Info, new { info = InfoMessage.Moderated.ToType<int>() }));
        }
        catch (Exception exception)
        {
            this.Get<ILogger<PostsModalController>>().Log(this.PageBoardContext.PageUserID, this, exception);

            return this.Ok();
        }
    }

    /// <summary>
    /// Checks if the current user can reply to the current topic: reply access, a topic that is not deleted, and
    /// locked topics and forums only for moderators.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if the user can reply.
    /// </returns>
    private bool CanReply()
    {
        var topic = this.PageBoardContext.PageTopic;
        var forum = this.PageBoardContext.PageForum;

        if (topic is null || forum is null || topic.ID == 0 || topic.ForumID != forum.ID || topic.TopicFlags.IsDeleted)
        {
            return false;
        }

        if (!this.PageBoardContext.ForumReplyAccess)
        {
            return false;
        }

        // locked topics and forums only accept replies from moderators
        return !topic.TopicFlags.IsLocked && !forum.ForumFlags.IsLocked || this.PageBoardContext.ForumModeratorAccess;
    }

    /// <summary>
    /// Checks whether a reply of the current user has to be approved: the user is moderated, or the forum is moderated
    /// (not only for new topics) and the user has fewer posts than the forum requires.
    /// </summary>
    /// <param name="forumInfo">The forum.</param>
    /// <returns><see langword="true"/> if the reply has to be approved by a moderator.</returns>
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

        if (forumInfo.IsModeratedNewTopicOnly)
        {
            return false;
        }

        if (!forumInfo.ModeratedPostCount.HasValue || this.PageBoardContext.IsGuest)
        {
            return true;
        }

        var moderatedPostCount = forumInfo.ModeratedPostCount.Value;

        return this.PageBoardContext.PageUser.NumPosts < moderatedPostCount;
    }

    /// <summary>
    /// Watches the topic for the user, or stops watching it, as the option of the dialog says.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="topicWatch">If set to <c>true</c> the user watches the topic.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private async Task UpdateWatchTopicAsync(int userId, int topicId, bool topicWatch)
    {
        // all guests are the same user
        if (this.PageBoardContext.IsGuest)
        {
            return;
        }

        var topicWatchedId = await this.GetRepository<WatchTopic>().CheckAsync(userId, topicId);

        if (topicWatchedId.HasValue && !topicWatch)
        {
            // unsubscribe...
            await this.GetRepository<WatchTopic>().DeleteByIdAsync(topicWatchedId.Value);
        }
        else if (!topicWatchedId.HasValue && topicWatch)
        {
            // subscribe to this topic...
            await this.GetRepository<WatchTopic>().AddAsync(userId, topicId);
        }
    }
}