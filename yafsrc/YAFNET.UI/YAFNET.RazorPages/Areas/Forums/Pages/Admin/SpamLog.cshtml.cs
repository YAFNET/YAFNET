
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
using System.Globalization;
using System.Threading.Tasks;

using FarsiLibrary.Core.Utils;

using Microsoft.AspNetCore.Mvc.Rendering;

using StackTraceBeautify;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The SPAM Event Log Page.
/// </summary>
public class SpamLogModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public SpamLogInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the list.
    /// </summary>
    /// <value>The list.</value>
    [BindProperty]
    public List<PagedEventLog> List { get; set; }

    private readonly StackTraceBeautify beautify;

    /// <summary>
    /// Initializes a new instance of the <see cref="SpamLogModel"/> class.
    /// </summary>
    public SpamLogModel()
        : base("ADMIN_SPAMLOG", ForumPages.Admin_SpamLog)
    {
        this.beautify = new StackTraceBeautify();
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index second
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_SPAMLOG", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Formats the stack trace.
    /// </summary>
    /// <param name="input">The JSON input stack trace.</param>
    /// <returns>System.String.</returns>
    public string FormatStackTrace(string input)
    {
        if (!EventLogModel.TryReadDescription(input, out var json))
        {
            return this.beautify.Beautify(this.HtmlEncode(input));
        }

        try
        {
            var addressLink = this.HtmlEncode(
                string.Format(this.PageBoardContext.BoardSettings.IPInfoPageURL, EventLogModel.Value(json, "UserIP")));

            var exceptionSource = EventLogModel.Value(json, "ExceptionSource").IsSet()
                ? $"""<span class="badge text-light-emphasis bg-light-subtle m-1"><i class="fa-solid fa-code me-1"></i>{this.HtmlEncode(EventLogModel.Value(json, "ExceptionSource"))}</span>"""
                : "";

            // the url of the request (path, query string) can contain any text
            var url = EventLogModel.Value(json, "Url").IsSet()
                ? $"""<span class="badge text-bg-secondary m-1"><i class="fa-solid fa-globe me-1"></i>{this.HtmlEncode(EventLogModel.Value(json, "Url"))}</span>"""
                : "";

            var userIp = EventLogModel.Value(json, "UserIP").IsSet()
                ? $"""<span class="badge text-bg-info m-1"><i class="fa-solid fa-desktop me-1"></i><a href="{addressLink}" target="_blank">{this.HtmlEncode(EventLogModel.Value(json, "UserIP"))}</a></span>"""
                : "";

            var userAgent = EventLogModel.Value(json, "UserAgent").IsSet()
                ? $"""<span class="badge text-bg-secondary m-1"><i class="fa-solid fa-computer me-1"></i>{this.HtmlEncode(EventLogModel.Value(json, "UserAgent"))}</span>"""
                : "";

            return $"""
                    <h6 class="card-subtitle">{this.HtmlEncode(EventLogModel.Value(json, "Message"))}</h6><h5>{userIp}{url}{exceptionSource}{userAgent}</h5><div>{this.HtmlEncode(EventLogModel.Value(json, "ExceptionMessage"))}</div>
                                             <div>{this.beautify.Beautify(this.HtmlEncode(EventLogModel.Value(json, "ExceptionStackTrace") ?? string.Empty))}</div>
                    """;
        }
        catch (Exception)
        {
            return this.beautify.Beautify(this.HtmlEncode(input));
        }
    }

    /// <summary>
    /// Reads the parts of a spam log entry (the entries are saved as json by the logger).
    /// </summary>
    /// <param name="description">The description of the entry.</param>
    /// <returns>The message, the ip address, the url, the user agent and if the entry has an exception.</returns>
    public (string Message, string UserIp, string Url, string UserAgent, bool HasException) GetSummary(string description)
    {
        if (!EventLogModel.TryReadDescription(description, out var json))
        {
            // an older entry (plain text)
            return (description, null, null, null, false);
        }

        return (EventLogModel.Value(json, "Message"), EventLogModel.Value(json, "UserIP"),
            EventLogModel.Value(json, "Url"), EventLogModel.Value(json, "UserAgent"),
            EventLogModel.Value(json, "ExceptionMessage").IsSet() || EventLogModel.Value(json, "ExceptionStackTrace").IsSet());
    }

    /// <summary>
    /// Delete Selected Event Log Entry
    /// </summary>
    public async Task OnPostDeleteAllAsync()
    {
        // only the spam entries of this board (not the whole event log)
        await this.GetRepository<EventLog>().DeleteBoardEntriesAsync(
            this.PageBoardContext.PageBoardID,
            spamOnly: true,
            includeGlobal: this.PageBoardContext.PageUser.UserFlags.IsHostAdmin);

        // re-bind controls
        this.BindData();
    }

    /// <summary>
    /// delete just this particular log entry
    /// </summary>
    /// <param name="id">The identifier.</param>
    public async Task OnPostDeleteAsync(int id)
    {
        // delete just this particular log entry (a spam entry of this board, the id is sent by the client)
        await this.GetRepository<EventLog>().DeleteBoardEntriesAsync(
            this.PageBoardContext.PageBoardID,
            id,
            true,
            this.PageBoardContext.PageUser.UserFlags.IsHostAdmin);

        // re-bind controls
        this.BindData();
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public void OnGet()
    {
        this.Input = new SpamLogInputModel();

        var ci = this.Get<ILocalization>().Culture;

        if (this.PageBoardContext.BoardSettings.UseFarsiCalender && ci.IsFarsiCulture())
        {
            // the smallest persian date (1/01/02) was read as 1401/01/02 (2022)
            this.Input.SinceDate = PersianDateConverter
                .ToPersianDate(DateTime.UtcNow.AddDays(-this.PageBoardContext.BoardSettings.EventLogMaxDays))
                .ToString("d");
            this.Input.ToDate = PersianDateConverter.ToPersianDate(PersianDate.Now).ToString("d");
        }
        else
        {
            this.Input.SinceDate = DateTime.UtcNow.AddDays(-this.PageBoardContext.BoardSettings.EventLogMaxDays)
                .ToString("yyyy-MM-dd");

            this.Input.ToDate = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");
        }

        // bind data to controls
        this.BindData();
    }

    /// <summary>
    /// Handles the Click event of the ApplyButton control.
    /// </summary>
    public void OnPostApplyButton()
    {
        this.BindData();
    }

    /// <summary>
    /// The page size on selected index changed.
    /// </summary>
    public void OnPost()
    {
        this.BindData();
    }

    /// <summary>
    /// Populates data source and binds data to controls.
    /// </summary>
    private void BindData()
    {
        this.PageSizeList = new SelectList(StaticDataHelper.PageEntries(), nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        var currentPageIndex = this.PageBoardContext.PageIndex;

        var sinceDate = DateTime.UtcNow.AddDays(-this.PageBoardContext.BoardSettings.EventLogMaxDays);
        var toDate = DateTime.UtcNow;

        var ci = this.Get<ILocalization>().Culture;

        if (this.Input.SinceDate.IsSet())
        {
            if (this.PageBoardContext.BoardSettings.UseFarsiCalender && ci.IsFarsiCulture())
            {
                // a value that is no date keeps the default
                try
                {
                    sinceDate = PersianDateConverter.ToGregorianDateTime(
                        new PersianDate(this.Input.SinceDate.PersianNumberToEnglish()));
                }
                catch (Exception)
                {
                    // the default
                }
            }
            else
            {
                if (DateTime.TryParse(this.Input.SinceDate, ci, DateTimeStyles.None, out var parsedSinceDate))
                {
                    sinceDate = parsedSinceDate;
                }
            }
        }

        if (this.Input.ToDate.IsSet())
        {
            if (this.PageBoardContext.BoardSettings.UseFarsiCalender && ci.IsFarsiCulture())
            {
                // a value that is no date keeps the default
                try
                {
                    toDate = PersianDateConverter.ToGregorianDateTime(
                        new PersianDate(this.Input.ToDate.PersianNumberToEnglish()));
                }
                catch (Exception)
                {
                    // the default
                }
            }
            else
            {
                if (DateTime.TryParse(this.Input.ToDate, ci, DateTimeStyles.None, out var parsedToDate))
                {
                    toDate = parsedToDate;
                }
            }
        }

        // list event for this board
        this.List = this.GetRepository<EventLog>()
            .ListPaged(
                this.PageBoardContext.PageBoardID,
                this.PageBoardContext.BoardSettings.EventLogMaxMessages,
                this.PageBoardContext.BoardSettings.EventLogMaxDays,
                currentPageIndex,
                this.Size,
                sinceDate,
                toDate.AddDays(1).AddMinutes(-1),
                null,
                true);
    }
}