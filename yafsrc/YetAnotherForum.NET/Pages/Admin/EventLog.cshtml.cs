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

namespace YAF.Pages.Admin;

using StackTraceBeautify;

using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Mvc.Rendering;

using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Interfaces.Data;
using YAF.Types.Extensions;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The Admin Event Log Page.
/// </summary>
public class EventLogModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EventLogInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the list.
    /// </summary>
    /// <value>The list.</value>
    [BindProperty]
    public List<PagedEventLog> List { get; set; }

    /// <summary>
    /// Gets or sets the number of the entries of each type in the period of the filter.
    /// </summary>
    public Dictionary<int, int> TypeCounts { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether the filter is not the default filter (it stays open on small screens).
    /// </summary>
    public bool FilterActive { get; set; }

    private readonly StackTraceBeautify beautify;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventLogModel"/> class.
    /// </summary>
    public EventLogModel()
        : this("ADMIN_EVENTLOG", ForumPages.Admin_EventLog)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="EventLogModel"/> class for a page that lists a part of the event
    /// log (the audit log).
    /// </summary>
    /// <param name="transPage">The page of the texts.</param>
    /// <param name="page">The page.</param>
    protected EventLogModel(string transPage, ForumPages page)
        : base(transPage, page)
    {
        this.beautify = new StackTraceBeautify();
    }

    /// <summary>
    /// Gets a value indicating whether the page lists the audit log (what the administrators did, login failures,
    /// bans); the event log lists the other entries, its entries can be deleted.
    /// </summary>
    public virtual bool IsAuditLog => false;

    /// <summary>
    /// Gets the page of the texts of the title and of the empty list.
    /// </summary>
    public string TextPage => this.IsAuditLog ? "ADMIN_AUDITLOG" : "ADMIN_EVENTLOG";

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index second
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(this.GetText(this.TextPage, "TITLE"), string.Empty);
    }

    /// <summary>
    /// Formats the stack trace.
    /// </summary>
    /// <param name="input">The JSON input stack trace.</param>
    /// <param name="traceId">The trace id of the entry (shown with a link to all entries of its request), or <see langword="null"/>.</param>
    /// <returns>System.String.</returns>
    public string FormatStackTrace(string input, string traceId = null)
    {
        if (!TryReadDescription(input, out var json))
        {
            return this.beautify.Beautify(this.HtmlEncode(input));
        }

        try
        {
            var addressLink = this.HtmlEncode(
                string.Format(this.PageBoardContext.BoardSettings.IPInfoPageURL, Value(json, "UserIP")));

            var exceptionSource = Value(json, "ExceptionSource").IsSet() ?
                                      $"""<span class="badge bg-body-tertiary text-body-emphasis border m-1"><i class="fa-solid fa-code me-1"></i>{this.HtmlEncode(Value(json, "ExceptionSource"))}</span>"""
                                      : "";

            // the url of the request (path, query string) can contain any text
            var url = Value(json, "Url").IsSet()
                          ? $"""<span class="badge text-bg-secondary m-1"><i class="fa-solid fa-globe me-1"></i>{this.HtmlEncode(Value(json, "Url"))}</span>"""
                          : "";

            var userIp = Value(json, "UserIP").IsSet()
                             ? $"""<span class="badge text-bg-info m-1"><i class="fa-solid fa-desktop me-1"></i><a href="{addressLink}" target="_blank">{this.HtmlEncode(Value(json, "UserIP"))}</a></span>"""
                             : "";

            var userAgent = Value(json, "UserAgent").IsSet()
                                ? $"""<span class="badge text-bg-secondary m-1"><i class="fa-solid fa-computer me-1"></i>{this.HtmlEncode(Value(json, "UserAgent"))}</span>"""
                                : "";

            var trace = TraceBadge(this, traceId);

            return $"""
                    <h6 class="card-subtitle">{this.HtmlEncode(Value(json, "Message"))}</h6><h5>{userIp}{url}{exceptionSource}{userAgent}{trace}</h5><div>{this.HtmlEncode(Value(json, "ExceptionMessage"))}</div>
                                             <div>{this.beautify.Beautify(this.HtmlEncode(Value(json, "ExceptionStackTrace") ?? string.Empty))}</div>
                    """;
        }
        catch (Exception)
        {
            return this.beautify.Beautify(this.HtmlEncode(input));
        }
    }

    /// <summary>
    /// Gets the text of an entry for a bug report (Markdown, without the IP address, the user agent and the user), see
    /// <see cref="EventLogIssueReport"/>; the button "Copy as issue report" copies it.
    /// </summary>
    /// <param name="item">The entry.</param>
    /// <returns>The report.</returns>
    public string IssueReport(PagedEventLog item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return EventLogIssueReport.Create(
            (EventLogTypes)item.Type,
            item.Source,
            item.EventTime,
            item.Occurrences,
            item.FirstEventTime,
            item.Description,
            this.Get<BoardInfo>().AppVersionName,
            this.Get<IDbAccess>().Information.ProviderName);
    }

    /// <summary>
    /// Gets the badge of the trace id of an entry (the reference of the error page): its link lists all entries of
    /// the request in the event log.
    /// </summary>
    /// <param name="page">The page (the texts and the link).</param>
    /// <param name="traceId">The trace id of the entry, or <see langword="null"/>.</param>
    /// <returns>The html of the badge, an empty text for an entry without a trace id.</returns>
    public static string TraceBadge(ForumPage page, string traceId)
    {
        if (traceId.IsNotSet())
        {
            return string.Empty;
        }

        var title = page.HtmlEncode(page.Get<ILocalization>().GetText("ADMIN_EVENTLOG", "TRACEID"));
        var link = page.HtmlEncode(page.Get<ILinkBuilder>().GetLink(ForumPages.Admin_EventLog, new { trace = traceId }));

        return $"""<span class="badge text-bg-light border m-1 event-trace" title="{title}"><i class="fa-solid fa-fingerprint me-1"></i><a href="{link}">{page.HtmlEncode(traceId)}</a></span>""";
    }

    /// <summary>
    /// Reads the description of a log entry: the logger saves it as a json object, older entries are plain text.
    /// </summary>
    /// <param name="description">The description.</param>
    /// <param name="json">The json object of the description.</param>
    /// <returns>True if the description is a json object.</returns>
    public static bool TryReadDescription(string description, out JsonObject json)
    {
        json = null;

        if (description.IsNotSet())
        {
            return false;
        }

        try
        {
            json = JsonNode.Parse(description) as JsonObject;
        }
        catch (JsonException)
        {
            // plain text
        }

        return json is not null;
    }

    /// <summary>
    /// Gets a value of a log entry description as text.
    /// </summary>
    /// <param name="json">The description.</param>
    /// <param name="name">The name of the value.</param>
    /// <returns>The text, or null if the value is missing or null.</returns>
    public static string Value(JsonObject json, string name)
    {
        return json[name] switch
        {
            null => null,
            JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
            var node => node.ToJsonString()
        };
    }

    /// <summary>
    /// Delete Selected Event Log Entry
    /// </summary>
    public async Task OnPostDeleteAllAsync()
    {
        // the entries of the audit log can't be deleted, and its page deletes no entries of the event log
        if (this.IsAuditLog)
        {
            this.BindData();
            return;
        }

        // only the entries of this board (like they are listed), not the audit log
        await this.GetRepository<EventLog>().DeleteBoardEntriesAsync(
            this.PageBoardContext.PageBoardID,
            includeGlobal: this.PageBoardContext.PageUser.UserFlags.IsHostAdmin,
            audit: false);

        // re-bind controls
        this.BindData();
    }

    /// <summary>
    /// Gets the icon and the color of an event type.
    /// </summary>
    /// <param name="type">The event type.</param>
    /// <returns>The icon name and the color (a theme color like danger).</returns>
    public static (string Icon, string Color) GetTypeIcon(int type)
    {
        // an unknown type gets the icon of the default branch
        return (EventLogTypes)type switch
        {
            EventLogTypes.Error => ("radiation", "danger"),
            EventLogTypes.Debug or EventLogTypes.Warning or EventLogTypes.Trace or EventLogTypes.SqlError => (
                "exclamation-triangle", "warning"),
            EventLogTypes.Information => ("exclamation", "info"),
            EventLogTypes.UserSuspended => ("user-clock", "warning"),
            EventLogTypes.UserUnsuspended => ("user-check", "info"),
            EventLogTypes.LoginFailure => ("user-injured", "warning"),
            EventLogTypes.UserDeleted => ("user-alt-slash", "danger"),
            EventLogTypes.IpBanSet or EventLogTypes.IpBanDetected => ("hand-paper", "warning"),
            EventLogTypes.IpBanLifted => ("slash", "success"),
            EventLogTypes.RoleAssigned => ("user-plus", "info"),
            EventLogTypes.RoleRemoved => ("user-minus", "warning"),
            EventLogTypes.UserApproved => ("user-check", "success"),
            EventLogTypes.PasswordChangedByAdmin => ("key", "warning"),
            EventLogTypes.EmailChangedByAdmin => ("at", "info"),
            EventLogTypes.SpamBotReported => ("user-ninja", "warning"),
            EventLogTypes.SpamBotDetected => ("user-lock", "warning"),
            EventLogTypes.SpamMessageReported => ("flag", "success"),
            EventLogTypes.SpamMessageDetected => ("shield-alt", "warning"),
            _ => ("exclamation-circle", "primary")
        };
    }

    /// <summary>
    /// Gets the name of an event type (the words of the name, e.g. "Login Failure").
    /// </summary>
    /// <param name="type">The event type.</param>
    /// <returns>The name.</returns>
    public static string GetTypeName(int type)
    {
        // an unknown type shows its number
        if (!Enum.IsDefined(typeof(EventLogTypes), type))
        {
            return type.ToString();
        }

        // the translated name (the english name of the enum was shown in every language)
        return BoardContext.Current.Get<ILocalization>().GetText(
            "ADMIN_EVENTLOG",
            $"TYPE_{((EventLogTypes)type).ToString().ToUpperInvariant()}");
    }

    /// <summary>
    /// Gets the message of a log entry for the list (the details show the full entry).
    /// </summary>
    /// <param name="item">The log entry.</param>
    /// <returns>The message.</returns>
    public static string GetSummary(PagedEventLog item)
    {
        var text = item.Description ?? string.Empty;

        // no json: the text is shown
        if (TryReadDescription(text, out var json))
        {
            var message = Value(json, "Message");

            text = message.IsSet() ? message : Value(json, "ExceptionMessage") ?? text;
        }

        text = text.Trim();

        return text.Length > 200 ? $"{text[..200]}…" : text;
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="trace">
    /// The trace id of a request (e.g. the reference of the error page): only its entries are shown.
    /// </param>
    public void OnGet(string trace = null)
    {
        var (sinceDate, toDate) = this.GetDefaultDates();

        this.Input = new EventLogInputModel { SinceDate = sinceDate, ToDate = toDate, TraceId = trace };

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
    /// A chip of the types filters the list by its type.
    /// </summary>
    public void OnPostTypeFilter()
    {
        this.BindData();
    }

    /// <summary>
    /// delete just this particular log entry
    /// </summary>
    /// <param name="id">The identifier.</param>
    public async Task OnPostDeleteAsync(int id)
    {
        // the entries of the audit log can't be deleted, and its page deletes no entries of the event log
        if (this.IsAuditLog)
        {
            this.BindData();
            return;
        }

        // delete just this particular log entry (of this board, the id is sent by the client), not an entry of the
        // audit log
        await this.GetRepository<EventLog>().DeleteBoardEntriesAsync(
            this.PageBoardContext.PageBoardID,
            id,
            includeGlobal: this.PageBoardContext.PageUser.UserFlags.IsHostAdmin,
            audit: false);

        // re-bind controls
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
        // the entries are written in the background: the entries of the last moment are listed too
        this.Get<IServiceLocator>().FlushEventLog();

        this.PageSizeList = new SelectList(StaticDataHelper.PageEntries(), nameof(SelectListItem.Value), nameof(SelectListItem.Text));

        var currentPageIndex = this.PageBoardContext.PageIndex;

        var sinceDate = DateTime.UtcNow.AddDays(-this.MaxDays);
        var toDate = DateTime.UtcNow;

        var persian = this.PageBoardContext.BoardSettings.UseFarsiCalender
                      && this.Get<ILocalization>().Culture.IsFarsiCulture();

        // a value that is no date keeps the default
        if (DateTimeHelper.TryReadDateField(this.Input.SinceDate, persian, this.Get<ILocalization>().Culture, out var since))
        {
            sinceDate = since;
        }

        if (DateTimeHelper.TryReadDateField(this.Input.ToDate, persian, this.Get<ILocalization>().Culture, out var to))
        {
            toDate = to;
        }

        var (defaultSinceDate, defaultToDate) = this.GetDefaultDates();

        // only a valid trace id filters (letters, digits, colons, dots and dashes)
        var traceId = this.Input.TraceId?.Trim();

        if (!EventLogRepositoryExtensions.IsTraceId(traceId))
        {
            traceId = null;
        }

        this.FilterActive = this.Input.Type != -1 || this.Input.SinceDate != defaultSinceDate
                                                  || this.Input.ToDate != defaultToDate || traceId is not null;

        // the audit log or the other entries; the entries of a request (trace id) all
        bool? audit = null;

        if (this.IsAuditLog)
        {
            audit = true;
        }
        else if (traceId is null)
        {
            audit = false;
        }

        // the chips of the types count the entries of the period
        this.TypeCounts = this.GetRepository<EventLog>().CountByType(
            this.PageBoardContext.PageBoardID,
            this.PageBoardContext.GuestUserID,
            sinceDate,
            toDate.AddDays(1).AddMinutes(-1),
            traceId,
            audit);

        // list event for this board
        this.List = this.GetRepository<EventLog>()
            .ListPaged(
                this.PageBoardContext.PageBoardID,
                this.PageBoardContext.GuestUserID,
                currentPageIndex,
                this.Size,
                sinceDate,
                toDate.AddDays(1).AddMinutes(-1),
                this.Input.Type.Equals(-1) ? null : this.Input.Type,
                traceId: traceId,
                audit: audit);
    }

    /// <summary>
    /// Gets the days the entries of the page are kept (the default period of the filter).
    /// </summary>
    private int MaxDays =>
        this.IsAuditLog
            ? Math.Max(1, this.PageBoardContext.BoardSettings.AuditLogMaxDays)
            : this.PageBoardContext.BoardSettings.EventLogMaxDays;

    /// <summary>
    /// Gets the dates of the default filter (the days that are kept).
    /// </summary>
    /// <returns>The since date and the to date as they are shown in the fields.</returns>
    private (string SinceDate, string ToDate) GetDefaultDates()
    {
        // the date fields of the browser show and send yyyy-MM-dd (a persian date was shown as an empty field)
        return (
            DateTime.UtcNow.AddDays(-this.MaxDays)
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime.UtcNow.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }
}
