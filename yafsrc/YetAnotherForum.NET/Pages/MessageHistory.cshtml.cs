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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Microsoft.AspNetCore.Mvc.RazorPages;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Utilities.StringUtils;
using YAF.Types.Extensions;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// Post Message History Page.
/// </summary>
public class MessageHistoryModel : ForumPageRegistered
{
    /// <summary>
    /// Gets or sets the revisions list.
    /// </summary>
    /// <value>The revisions list.</value>
    [BindProperty]
    public List<MessageHistoryTopic> RevisionsList { get; set; }

    /// <summary>
    /// Gets or sets the difference text.
    /// </summary>
    /// <value>The difference text.</value>
    [BindProperty]
    public string DiffText { get; set; }

    /// <summary>
    ///   Initializes a new instance of the <see cref = "MessageHistoryModel" /> class.
    /// </summary>
    public MessageHistoryModel()
        : base("MESSAGEHISTORY", ForumPages.MessageHistory)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="m">The message ID.</param>
    /// <param name="since">The time (UTC ticks) the reader saw the post: the version shown then is compared with the
    /// current text (the links "Show changes" of a post changed since the last visit or of a changed quote).</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet(int m, long? since = null)
    {
        var result = this.CheckAccess() ?? this.BindData();

        if (result is not PageResult || since is not { } ticks || ticks <= 0 || ticks > DateTime.MaxValue.Ticks
            || this.RevisionsList.Count < 2)
        {
            return result;
        }

        var seen = new DateTime(ticks, DateTimeKind.Utc);

        var index = PostChangeHelper.FindVersionAt([.. this.RevisionsList.Select(r => r.Edited)], seen);

        var current = this.RevisionsList.Count - 1;

        if (index == current)
        {
            return result;
        }

        this.RevisionsList[index].Selected = true;
        this.RevisionsList[current].Selected = true;

        this.SinceText = string.Format(
            this.GetText("MESSAGEHISTORY", "CHANGES_SINCE"),
            this.Get<IDateTimeService>().FormatDateTimeTopic(seen));

        this.DiffText = CreateDiff(this.RevisionsList[index].Message, this.RevisionsList[current].Message);

        return result;
    }

    /// <summary>
    /// Gets the explanation of the shown changes (the changes since the reader saw the post), empty when the
    /// versions were chosen in the list.
    /// </summary>
    public string SinceText { get; private set; }

    /// <summary>
    /// Redirect to the changed post
    /// </summary>
    public IActionResult OnPostReturn()
    {
        // the post was erased in the meantime (e.g. by a moderator)
        if (this.PageBoardContext.PageMessage is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new {m = this.PageBoardContext.PageMessage.ID, name = this.PageBoardContext.PageTopic.TopicName});
    }

    /// <summary>
    /// Redirect to the reported posts page
    /// </summary>
    public IActionResult OnPostReturnForum(int f)
    {
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_ReportedPosts, new {f});
    }

    /// <summary>
    /// Handle Commands for restoring an old Message Version
    /// </summary>
    public async Task<IActionResult> OnPostRestoreAsync(string edited)
    {
        // only admins and moderators of the post's forum can restore an old version
        if (this.PageBoardContext.PageMessage is null
            || !(this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // the time is sent with milliseconds in the invariant format (see the view), the database stores it
        // more exact (ticks): the version is the one with the same formatted time (a time range in the query
        // depends on how the database compares the stored times and missed versions)
        if (edited.IsNotSet())
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var messageToRestore = (await this.GetRepository<MessageHistory>().GetAsync(
                m => m.MessageID == this.PageBoardContext.PageMessage.ID))
            .FirstOrDefault(m => m.Edited.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) == edited);

        if (messageToRestore is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var messageUser = await this.GetRepository<User>().GetByIdAsync(this.PageBoardContext.PageMessage.UserID);

        await this.GetRepository<Message>().UpdateAsync(
            null,
            messageToRestore.Message,
            null,
            null,
            null,
            null,
            messageToRestore.EditReason,
            this.PageBoardContext.PageUserID != this.PageBoardContext.PageMessage.UserID,
            this.PageBoardContext.IsAdmin || this.PageBoardContext.ForumModeratorAccess,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage,
            this.PageBoardContext.PageForum,
            messageUser,
            this.PageBoardContext.PageUserID);

        // a moderator changed the post, like an edit (not in the log for the own post)
        await this.Get<IModerationLog>().AddAsync(
            ModerationActionType.EditPost,
            this.PageBoardContext.PageMessage.UserID,
            this.PageBoardContext.PageTopic,
            this.PageBoardContext.PageMessage.ID);

        this.BindData();

        return this.PageBoardContext.Notify(this.GetText("MESSAGE_RESTORED"), MessageTypes.success);
    }

    /// <summary>
    /// The get IP address.
    /// </summary>
    /// <param name="dataItem">
    /// The data item.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    public string GetIpAddress(MessageHistoryTopic dataItem)
    {
        var ip = IPHelper.GetIpAddressAsString(dataItem.IP);

        return ip.IsSet() ? ip : IPHelper.GetIpAddressAsString(dataItem.MessageIP);
    }

    /// <summary>
    /// Render Diff Message
    /// </summary>
    public IActionResult OnPostShowDiff()
    {
        var denied = this.CheckAccess();

        if (denied is not null)
        {
            return denied;
        }

        // the form only contains the check boxes: the versions are loaded again (the list is ordered by
        // the edit time, new versions are added at the end)
        var selected = this.RevisionsList ?? [];

        var result = this.BindData();

        if (result is not PageResult)
        {
            return result;
        }

        for (var i = 0; i < this.RevisionsList.Count && i < selected.Count; i++)
        {
            this.RevisionsList[i].Selected = selected[i].Selected;
        }

        var messages = this.RevisionsList.Where(item => item.Selected).ToList();

        if (messages.NullOrEmpty())
        {
            return this.PageBoardContext.Notify(
                this.GetText("MESSAGEHISTORY", "NOTHING_SELECTED"),
                MessageTypes.warning);
        }

        if (messages.Count == 1)
        {
            return this.PageBoardContext.Notify(this.GetText("MESSAGEHISTORY", "SELECT_BOTH"), MessageTypes.warning);
        }

        this.DiffText = CreateDiff(messages[0].Message, messages[1].Message);

        return this.Page();
    }

    /// <summary>
    /// Creates the html of the changes from one version to the other.
    /// </summary>
    /// <param name="older">The older text.</param>
    /// <param name="newer">The newer text.</param>
    /// <returns>The changes as html.</returns>
    private static string CreateDiff(string older, string newer)
    {
        var dmp = new DiffMatchPatch();

        var diff = dmp.DiffMain(older ?? string.Empty, newer ?? string.Empty, true);

        dmp.CleanupSemantic(diff);

        return DiffMatchPatch.PrettyHtml(diff);
    }

    /// <summary>
    /// Gets the edit reason.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="index">The position of the version, the oldest is the first (the current message is the last).</param>
    /// <returns>System.String.</returns>
    public string GetEditReason(MessageHistoryTopic message, int index)
    {
        // only the oldest version can be the original: the time alone is not enough, MySQL stores whole seconds
        // and an edit in the second of the post looked like the original (its reason was not shown)
        if (index > 0 || message.Edited != message.Posted)
        {
            // the reason is stored html encoded, the view encodes it (once)
            return message.EditReason.IsNotSet() ? this.GetText("EDIT_REASON_NA") : System.Net.WebUtility.HtmlDecode(message.EditReason);
        }

        return this.GetText("ORIGINALMESSAGE");
    }

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);

        this.PageBoardContext.PageLinks.AddLink(this.GetText("TITLE"), string.Empty);
    }

    /// <summary>
    /// Checks that the user can view the history of the message.
    /// </summary>
    /// <returns>The redirect when the access is denied, otherwise <c>null</c>.</returns>
    private IActionResult CheckAccess()
    {
        if (this.PageBoardContext.IsGuest)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // the history contains the current text, deleted and not approved posts (of others) only for moderators
        if (this.PageBoardContext.PageMessage is null || !MessageAccessHelper.CanViewMessage(
                this.PageBoardContext.PageMessage,
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.ForumModeratorAccess))
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        return null;
    }

    /// <summary>
    /// Binds data to data source
    /// </summary>
    private IActionResult BindData()
    {
        // Fill revisions list repeater.
        this.RevisionsList = this.GetRepository<MessageHistory>().List(
            this.PageBoardContext.PageMessage.ID,
            this.PageBoardContext.BoardSettings.MessageHistoryDaysToLog);

        if (this.RevisionsList.NullOrEmpty())
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var originalMessage = this.GetRepository<Message>().GetMessageWithAccess(
            this.PageBoardContext.PageMessage.ID,
            this.PageBoardContext.PageUserID);

        return originalMessage is null ? this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid) : this.Page();
    }
}