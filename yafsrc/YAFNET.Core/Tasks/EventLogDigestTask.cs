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

namespace YAF.Core.Tasks;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using MimeKit;

using ServiceStack.OrmLite;

using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Models;

/// <summary>
/// Sends the administrators of the board once a day a mail with the most frequent errors and warnings of the event
/// log since the last mail (at most a day), when <see cref="BoardSettings.EventLogDigest"/> is on; nothing is sent on
/// a day without errors and warnings. Each administrator gets the mail in the own language.
/// </summary>
public class EventLogDigestTask : IntermittentBackgroundTask
{
    /// <summary>
    /// The most errors and warnings a mail lists (the most frequent ones).
    /// </summary>
    public const int MaxEntries = 10;

    /// <summary>
    /// The longest message of an error in the mail, longer ones are shortened.
    /// </summary>
    public const int MaxMessageLength = 200;

    /// <summary>
    /// The time between two mails.
    /// </summary>
    public static readonly TimeSpan Period = TimeSpan.FromDays(1);

    /// <summary>
    /// Initializes a new instance of the <see cref="EventLogDigestTask"/> class: it checks every hour whether the
    /// mail is due.
    /// </summary>
    public EventLogDigestTask()
    {
        this.RunPeriodMs = 3600000;
        this.StartDelayMs = 300000;
    }

    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    public override string TaskName => nameof(EventLogDigestTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    public override string TaskDescription => "Sends the daily mail with the errors and warnings of the event log to the administrators.";

    /// <summary>
    /// Gets or sets the clock that decides whether the mail is due (the system clock, tests set a fixed time).
    /// </summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>
    /// Groups the errors and warnings by their type, source and message: the number of their occurrences (a
    /// repeated error is one entry with its occurrences) and the time of the last one, the most frequent first.
    /// </summary>
    /// <param name="entries">The entries of the event log.</param>
    /// <returns>The groups.</returns>
    public static List<DigestEntry> Summarize(IEnumerable<EventLog> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return
        [
            .. entries.GroupBy(e => (e.Type, e.Source, Message: MessageOf(e.Description)))
                .Select(g => new DigestEntry(
                    g.Key.Type,
                    g.Key.Source,
                    g.Key.Message,
                    g.Sum(e => Math.Max(1, e.Occurrences)),
                    g.Max(e => e.EventTime)))
                .OrderByDescending(e => e.Count).ThenByDescending(e => e.LastTime)
        ];
    }

    /// <summary>
    /// Gets the message of an entry: the message of its details (JSON) or its description, shortened to
    /// <see cref="MaxMessageLength"/> characters on one line.
    /// </summary>
    /// <param name="description">The description of the entry.</param>
    /// <returns>The message.</returns>
    public static string MessageOf(string description)
    {
        var message = description ?? string.Empty;

        try
        {
            if (JsonNode.Parse(message) is JsonObject json && json["Message"] is JsonValue value)
            {
                message = value.ToString();
            }
        }
        catch (JsonException)
        {
            // a plain text
        }

        message = string.Join(' ', message.Split((char[])['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)).Trim();

        return message.Length > MaxMessageLength ? $"{message[..(MaxMessageLength - 1)]}…" : message;
    }

    /// <summary>
    /// Sends the mail if it is due; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
    {
        try
        {
            await this.SendDigestAsync();
        }
        catch (Exception x)
        {
            this.Get<ILogger<EventLogDigestTask>>().TaskFailed(x, this.TaskName);
        }
    }

    /// <summary>
    /// Sends the mail of the own board to its administrators, when it is on and the last mail is a day ago: the
    /// application serves one board (the board id of the configuration), the mail has its name and links.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    private async Task SendDigestAsync()
    {
        var boardSettings = BoardContext.Current.BoardSettings;

        if (!boardSettings.EventLogDigest)
        {
            return;
        }

        var now = this.TimeProvider.GetUtcNow().UtcDateTime;

        DateTime? lastSend = DateTime.TryParse(
                                 boardSettings.LastEventLogDigestSend,
                                 CultureInfo.InvariantCulture,
                                 DateTimeStyles.RoundtripKind,
                                 out var time)
                                 ? time
                                 : null;

        if (lastSend > now - Period)
        {
            return;
        }

        // saved before the send, so the mail is not sent twice; the mail has the entries since the last mail, which
        // is a little more than a day as the task checks every hour (at most two days after a pause)
        var since = lastSend > now - (2 * Period) ? lastSend.Value : now - Period;

        boardSettings.LastEventLogDigestSend = now.ToString("o", CultureInfo.InvariantCulture);
        this.Get<BoardSettingsService>().SaveRegistry(boardSettings);

        var boardId = BoardContext.Current.PageBoardID;
        int[] types = [(int)EventLogTypes.Error, (int)EventLogTypes.SqlError, (int)EventLogTypes.Warning];

        // the entries without a board are errors of the application (e.g. of a background task)
        var entries = Summarize(
            await this.GetRepository<EventLog>().GetAsync(
                e => (e.BoardID == boardId || e.BoardID == null) && Sql.In(e.Type, types) && e.EventTime > since));

        if (entries.Count == 0)
        {
            return;
        }

        var admins = (await this.GetRepository<User>().ListAdminsAsync(boardId)).Where(u => u.Email.IsSet())
            .DistinctBy(u => u.Email, StringComparer.OrdinalIgnoreCase).ToList();

        var boardEmail = new MailboxAddress(boardSettings.Name, boardSettings.ForumEmail);
        var link = this.Get<ILinkBuilder>().GetAbsoluteLink(ForumPages.Admin_EventLog);
        var total = entries.Sum(e => e.Count);
        var messages = new List<MimeMessage>();

        foreach (var admin in admins)
        {
            messages.Add(
                await this.CreateMailAsync(admin, boardEmail, boardSettings, entries, total, link));
        }

        await this.Get<IMailService>().SendAllAsync(messages);

        this.Get<ILogger<EventLogDigestTask>>().EventLogDigestQueued(total, messages.Count);
    }

    /// <summary>
    /// Creates the mail of an administrator in the own language.
    /// </summary>
    /// <param name="admin">The administrator.</param>
    /// <param name="boardEmail">The address of the board.</param>
    /// <param name="boardSettings">The settings of the board (its name and language).</param>
    /// <param name="entries">The errors and warnings, the most frequent first.</param>
    /// <param name="total">The number of all errors and warnings.</param>
    /// <param name="link">The link to the event log.</param>
    /// <returns>The mail.</returns>
    private async Task<MimeMessage> CreateMailAsync(
        User admin,
        MailboxAddress boardEmail,
        BoardSettings boardSettings,
        List<DigestEntry> entries,
        int total,
        string link)
    {
        // the language of the administrator or of the board: the task has no request with the current language
        var language = admin.LanguageFile.IsSet() ? admin.LanguageFile : boardSettings.Language;
        var localization = this.Get<ILocalization>();

        var lines = entries.Take(MaxEntries).Select(
            e => $"{e.Count.ToString(CultureInfo.InvariantCulture)}× {TypeName(e.Type)} · {e.Source}: {e.Message}").ToList();

        if (entries.Count > MaxEntries)
        {
            lines.Add(
                string.Format(
                    CultureInfo.InvariantCulture,
                    localization.GetText("COMMON", "EVENTLOG_DIGEST_MORE", language),
                    entries.Count - MaxEntries));
        }

        var mail = new TemplateEmail("EVENTLOG_DIGEST")
                       {
                           TemplateLanguageFile = language,
                           TemplateParams =
                               {
                                   ["{count}"] = total.ToString(CultureInfo.InvariantCulture),
                                   ["{entries}"] = entries.Count.ToString(CultureInfo.InvariantCulture),
                                   ["{list}"] = string.Join("\r\n\r\n", lines),
                                   ["{link}"] = link
                               }
                       };

        var subject = string.Format(
            CultureInfo.InvariantCulture,
            localization.GetText("COMMON", "EVENTLOG_DIGEST_SUBJECT", language),
            boardSettings.Name,
            total);

        return await mail.CreateEmailAsync(boardEmail, new MailboxAddress(admin.DisplayOrUserName(), admin.Email), subject);

        string TypeName(int type) =>
            localization.GetText("ADMIN_EVENTLOG", $"TYPE_{((EventLogTypes)type).ToString().ToUpperInvariant()}", language);
    }

    /// <summary>
    /// An error or warning of the mail: the entries with the same type, source and message.
    /// </summary>
    /// <param name="Type">The type (<see cref="EventLogTypes"/>).</param>
    /// <param name="Source">The source.</param>
    /// <param name="Message">The message.</param>
    /// <param name="Count">The number of occurrences.</param>
    /// <param name="LastTime">The time of the last occurrence.</param>
    public sealed record DigestEntry(int Type, string Source, string Message, int Count, DateTime LastTime);
}
