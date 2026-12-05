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


namespace YAF.Pages.Admin;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The mail queue (host admin): the waiting, sent and failed mails of all boards; failed mails can be sent again.
/// </summary>
public class MailQueueModel : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MailQueueModel"/> class.
    /// </summary>
    public MailQueueModel()
        : base("ADMIN_MAILQUEUE", ForumPages.Admin_MailQueue)
    {
    }

    /// <summary>
    /// Gets or sets the shown state (-1: all).
    /// </summary>
    [BindProperty]
    public int Status { get; set; } = -1;

    /// <summary>
    /// Gets or sets the mails of the page.
    /// </summary>
    public List<MailQueue> List { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of mails of the shown state.
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// Gets or sets the number of mails by state.
    /// </summary>
    public Dictionary<MailQueueStatus, int> Counts { get; set; } = [];

    /// <summary>
    /// Gets or sets until when the mail server throttles the sending.
    /// </summary>
    public DateTime? PausedUntil { get; set; }

    /// <summary>
    /// Gets or sets the limit per hour of the mail configuration (0: none).
    /// </summary>
    public int MaxMailsPerHour { get; set; }

    /// <summary>
    /// Gets or sets the mails sent in the last hour.
    /// </summary>
    public int SentLastHour { get; set; }

    /// <summary>
    /// Gets the icon and the color of a state.
    /// </summary>
    /// <param name="status">The state.</param>
    /// <returns>The icon and the color.</returns>
    public static (string Icon, string Color) GetStatusIcon(MailQueueStatus status)
    {
        return status switch
        {
            MailQueueStatus.Sent => ("circle-check", "success"),
            MailQueueStatus.Failed => ("circle-xmark", "danger"),
            _ => ("hourglass-half", "warning")
        };
    }

    /// <summary>
    /// Gets the name of a state.
    /// </summary>
    /// <param name="status">The state.</param>
    /// <returns>The name.</returns>
    public string GetStatusName(MailQueueStatus status)
    {
        return this.GetText("ADMIN_MAILQUEUE", $"STATUS_{status.ToString().ToUpperInvariant()}");
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex().AddLink(this.GetText("ADMIN_MAILQUEUE", "TITLE"));
    }

    /// <summary>
    /// Shows the mails of a state.
    /// </summary>
    /// <param name="s">The state (-1: all).</param>
    /// <returns>The task.</returns>
    public Task OnGetAsync(int s = -1)
    {
        this.Status = s;

        return this.BindDataAsync();
    }

    /// <summary>
    /// The pager and the page size.
    /// </summary>
    /// <returns>The task.</returns>
    public Task OnPostAsync()
    {
        return this.BindDataAsync();
    }

    /// <summary>
    /// The state filter.
    /// </summary>
    /// <returns>The task.</returns>
    public Task OnPostFilterAsync()
    {
        return this.BindDataAsync();
    }

    /// <summary>
    /// Sends a waiting or failed mail now.
    /// </summary>
    /// <param name="id">The mail id.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostRetryAsync(int id)
    {
        var count = await this.GetRepository<MailQueue>().RetryNowAsync([id], DateTime.UtcNow);

        if (count > 0)
        {
            this.Get<IMailQueueProcessor>().Wake();
        }

        this.PageBoardContext.SessionNotify(
            this.GetText(count > 0 ? "MSG_RETRY" : "MSG_NOT_FOUND"),
            count > 0 ? MessageTypes.success : MessageTypes.warning);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_MailQueue, new { s = this.Status });
    }

    /// <summary>
    /// Sends all waiting and failed mails now (e.g. after the mail settings were fixed).
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostRetryAllAsync()
    {
        var count = await this.GetRepository<MailQueue>().RetryNowAsync(null, DateTime.UtcNow);

        if (count > 0)
        {
            this.Get<IMailQueueProcessor>().Wake();
        }

        this.PageBoardContext.SessionNotify(this.GetTextFormatted("MSG_RETRY_ALL", count), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_MailQueue, new { s = this.Status });
    }

    /// <summary>
    /// Deletes a mail (it is not sent).
    /// </summary>
    /// <param name="id">The mail id.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await this.GetRepository<MailQueue>().DeleteByIdAsync(id);

        this.PageBoardContext.SessionNotify(this.GetText("MSG_DELETED"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_MailQueue, new { s = this.Status });
    }

    /// <summary>
    /// Deletes the failed mails.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteFailedAsync()
    {
        var count = await this.GetRepository<MailQueue>().DeleteAsync(m => m.Status == (int)MailQueueStatus.Failed);

        this.PageBoardContext.SessionNotify(this.GetTextFormatted("MSG_DELETED_FAILED", count), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_MailQueue, new { s = this.Status });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <returns>The task.</returns>
    private async Task BindDataAsync()
    {
        this.PageSizeList = new SelectList(
            StaticDataHelper.PageEntries(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        var repository = this.GetRepository<MailQueue>();

        foreach (var status in Enum.GetValues<MailQueueStatus>())
        {
            var value = (int)status;

            this.Counts[status] = (int)await repository.CountAsync(m => m.Status == value);
        }

        if (!Enum.IsDefined(typeof(MailQueueStatus), this.Status))
        {
            this.Status = -1;
        }

        var shown = this.Status;

        this.Total = shown == -1 ? this.Counts.Values.Sum() : this.Counts[(MailQueueStatus)shown];

        this.List = shown == -1
                        ? await repository.GetPagedAsync(_ => true, this.PageBoardContext.PageIndex, this.Size)
                        : await repository.GetPagedAsync(
                              m => m.Status == shown,
                              this.PageBoardContext.PageIndex,
                              this.Size);

        this.PausedUntil = this.Get<IMailSender>().PausedUntil?.UtcDateTime;

        this.MaxMailsPerHour = this.Get<MailConfiguration>().MaxMailsPerHour;

        if (this.MaxMailsPerHour > 0)
        {
            this.SentLastHour = (int)await repository.CountSentSinceAsync(DateTime.UtcNow.AddHours(-1));
        }
    }
}
