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

namespace YAF.Pages;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.EventProxies;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Interfaces.Events;
using YAF.Types.Models;

/// <summary>
/// The Warn User page: a moderator warns the author of a post; the points of the warnings suspend the user.
/// </summary>
public class WarnUserModel : ForumPageRegistered
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WarnUserModel"/> class.
    /// </summary>
    public WarnUserModel()
        : base("WARNUSER", ForumPages.WarnUser)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public WarnUserInputModel Input { get; set; } = new();

    /// <summary>
    /// Gets the author of the post.
    /// </summary>
    public User Author { get; private set; }

    /// <summary>
    /// Gets the warnings of the author.
    /// </summary>
    public List<Tuple<UserWarning, User>> Warnings { get; private set; } = [];

    /// <summary>
    /// Gets the active warning points of the author.
    /// </summary>
    public int ActivePoints { get; private set; }

    /// <summary>
    /// Only the moderators of the forum warn the authors of its posts: not guests, not themselves, not admins
    /// (and moderators only when they are admins).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        var message = this.PageBoardContext.PageMessage;

        this.Author = message is null ? null : this.GetRepository<User>().GetById(message.UserID);

        if (message is null || this.Author is null || !this.PageBoardContext.ForumModeratorAccess || !this.CanWarn(this.Author))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
            return;
        }

        this.LoadWarnings();
    }

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"));
    }

    /// <summary>
    /// Shows the page.
    /// </summary>
    public void OnGet()
    {
        this.Input = new WarnUserInputModel { ExpireDays = this.PageBoardContext.BoardSettings.WarningExpireDays };
    }

    /// <summary>
    /// Warns the author of the post.
    /// </summary>
    /// <returns>The post.</returns>
    public async Task<IActionResult> OnPostWarnAsync()
    {
        if (this.Input.Reason.IsNotSet() || this.Input.Reason.Trim().Length == 0)
        {
            return this.PageBoardContext.Notify(this.GetText("NO_REASON"), MessageTypes.warning);
        }

        var message = this.PageBoardContext.PageMessage;
        var points = Math.Clamp(this.Input.Points, 0, 1000);
        var expireDays = Math.Clamp(this.Input.ExpireDays, 0, 3650);

        var (before, after) = await this.GetRepository<UserWarning>().AddWarningAsync(
            this.Author.ID,
            message.ID,
            this.PageBoardContext.PageUserID,
            this.Input.Reason,
            points,
            expireDays);

        var warningId = (await this.GetRepository<UserWarning>().GetAsync(
                             w => w.UserID == this.Author.ID && w.MessageID == message.ID
                                                             && w.WarnedBy == this.PageBoardContext.PageUserID))
            .Max(w => (int?)w.ID);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.Warn,
            this.Author.ID,
            this.PageBoardContext.PageTopic,
            message.ID,
            this.Input.Reason,
            points.ToString(System.Globalization.CultureInfo.InvariantCulture),
            warningId);

        this.Get<ILogger<WarnUserModel>>().Log(
            this.PageBoardContext.PageUserID,
            "YAF.Pages.WarnUser",
            $"User {this.Author.DisplayOrUserName()} was warned by {this.PageBoardContext.PageUser.DisplayOrUserName()} ({points} points, {after} active points) for the post {message.ID}: {this.Input.Reason.Trim()}",
            EventLogTypes.Information);

        if (this.Input.SendMessage)
        {
            await this.SendMessageAsync(points, expireDays, after);
        }

        var notice = this.GetText("WARNED");

        var limit = this.PageBoardContext.BoardSettings.WarningSuspendPoints;

        if (UserWarningRepositoryExtensions.ReachesSuspension(before, after, limit))
        {
            var until = await this.SuspendAsync(after);

            notice = this.GetTextFormatted(
                "SUSPENDED",
                after,
                this.Get<IDateTimeService>().FormatDateTime(until));
        }

        this.PageBoardContext.SessionNotify(notice, MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m = message.ID, name = this.PageBoardContext.PageTopic.TopicName });
    }

    /// <summary>
    /// Removes a warning of the author (its points do not count anymore).
    /// </summary>
    /// <param name="id">The warning id.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostRemoveAsync(int id)
    {
        await this.GetRepository<UserWarning>().DeleteAsync(w => w.ID == id && w.UserID == this.Author.ID);

        this.Get<ILogger<WarnUserModel>>().Log(
            this.PageBoardContext.PageUserID,
            "YAF.Pages.WarnUser",
            $"A warning of the user {this.Author.DisplayOrUserName()} was removed by {this.PageBoardContext.PageUser.DisplayOrUserName()}.",
            EventLogTypes.Information);

        this.LoadWarnings();

        this.Input = new WarnUserInputModel { ExpireDays = this.PageBoardContext.BoardSettings.WarningExpireDays };

        return this.PageBoardContext.Notify(this.GetText("REMOVED"), MessageTypes.success);
    }

    /// <summary>
    /// Checks if the user can be warned by the current user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns>Returns if the user can be warned.</returns>
    private bool CanWarn(User user)
    {
        if (user.ID == this.PageBoardContext.PageUserID || user.UserFlags.IsGuest || user.UserFlags.IsHostAdmin)
        {
            return false;
        }

        var access = this.GetRepository<VAccess>().Get(v => v.UserID == user.ID);

        if (access.Exists(v => v.IsAdmin > 0))
        {
            return false;
        }

        return this.PageBoardContext.IsAdmin || !access.Exists(v => v.IsForumModerator > 0 || v.ModeratorAccess > 0);
    }

    /// <summary>
    /// Loads the warnings of the author.
    /// </summary>
    private void LoadWarnings()
    {
        this.Warnings = this.GetRepository<UserWarning>().ListByUser(this.Author.ID);
        this.ActivePoints = this.GetRepository<UserWarning>().GetActivePoints(this.Author.ID);
    }

    /// <summary>
    /// Tells the author about the warning with a private message from the moderator.
    /// </summary>
    private Task SendMessageAsync(int points, int expireDays, int activePoints)
    {
        var message = this.PageBoardContext.PageMessage;

        var link = this.Get<ILinkBuilder>().GetAbsoluteLink(
            ForumPages.Post,
            new { m = message.ID, name = this.PageBoardContext.PageTopic.TopicName });

        var expires = expireDays > 0
                          ? this.GetTextFormatted("MESSAGE_EXPIRES", expireDays)
                          : this.GetText("MESSAGE_NEVER_EXPIRES");

        var body = this.GetTextFormatted(
            "MESSAGE_TEXT",
            $"[url={link}]{this.PageBoardContext.PageTopic.TopicName}[/url]",
            this.Input.Reason.Trim(),
            points,
            expires,
            activePoints);

        return this.GetRepository<PrivateMessage>().InsertAsync(
            new PrivateMessage
            {
                Body = body,
                Created = DateTime.UtcNow,
                Flags = new PrivateMessageFlags().BitValue,
                FromUserId = this.PageBoardContext.PageUserID,
                ToUserId = this.Author.ID
            });
    }

    /// <summary>
    /// Suspends the author who reached the warning points (like Admin > Edit user > Suspend).
    /// </summary>
    /// <param name="activePoints">The active points.</param>
    /// <returns>The end of the suspension (UTC).</returns>
    private async Task<DateTime> SuspendAsync(int activePoints)
    {
        var until = DateTime.UtcNow.AddDays(Math.Clamp(this.PageBoardContext.BoardSettings.WarningSuspendDays, 1, 3650));

        // a longer suspension (e.g. by an admin) stays as it is
        if (this.Author.Suspended > until)
        {
            return this.Author.Suspended.Value;
        }

        var reason = this.GetTextFormatted("SUSPEND_REASON", activePoints);

        await this.GetRepository<User>().SuspendAsync(this.Author.ID, until, reason, this.PageBoardContext.PageUserID);

        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.Suspend,
            this.Author.ID,
            reason: reason,
            details: until.ToString("o", System.Globalization.CultureInfo.InvariantCulture));

        if (this.PageBoardContext.BoardSettings.LogUserSuspendedUnsuspended)
        {
            this.Get<ILogger<WarnUserModel>>().Log(
                this.PageBoardContext.PageUserID,
                "YAF.Pages.WarnUser",
                $"User {this.Author.DisplayOrUserName()} was suspended until {until} (UTC): {reason}",
                EventLogTypes.UserSuspended);
        }

        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.Author.ID));

        await this.Get<ISendNotification>().SendUserSuspensionNotificationAsync(
            this.Get<IDateTimeService>().GetUserDateTime(until, this.Author.TimeZoneInfo),
            reason,
            this.Author);

        return until;
    }
}
