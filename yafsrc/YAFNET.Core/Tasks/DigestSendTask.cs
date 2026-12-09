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
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using MimeKit;

using YAF.Types.Models;

/// <summary>
/// Sends the digest emails of the board to the users who want the digest, when it is time (every
/// <see cref="BoardSettings.DigestSendEveryXHours"/> hours, at night before 6 am) or when the send is forced.
/// </summary>
public class DigestSendTask : LongBackgroundTask
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "DigestSendTask" /> class.
    /// </summary>
    public DigestSendTask()
    {
        this.RunPeriodMs = 300 * 1000;
        this.StartDelayMs = 30 * 1000;
    }

    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    /// <value>
    /// The name of the task.
    /// </value>
    public override string TaskName => nameof(DigestSendTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    /// <value>
    /// The task description.
    /// </value>
    public override string TaskDescription => "Sends digest emails.";

    /// <summary>
    /// Gets or sets the clock that decides whether the digest is due (the system clock, tests set a fixed time).
    /// </summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>
    /// Sends the digest if it is time.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public override Task RunOnceAsync()
    {
        return this.SendDigestAsync();
    }

    /// <summary>
    /// Determines whether it is time to send the digest of the board: the digest is allowed, it was not sent in the
    /// last hours and it is night (in debug builds at any time), or the send is forced. If so, the time of the send
    /// is saved and the forced send is reset, so the digest is not sent twice.
    /// </summary>
    /// <param name="boardSettings">The board settings.</param>
    /// <returns>
    /// <see langword="true"/> if the digest is to be sent now.
    /// </returns>
    private bool IsTimeToSendDigestForBoard(BoardSettings boardSettings)
    {
        ArgumentNullException.ThrowIfNull(boardSettings);

        if (!boardSettings.AllowDigestEmail)
        {
            return false;
        }

        var now = this.TimeProvider.GetLocalNow().DateTime;
        var lastSend = DateTime.MinValue;
        var sendEveryXHours = boardSettings.DigestSendEveryXHours;

        if (boardSettings.LastDigestSend.IsSet())
        {
            try
            {
                lastSend = Convert.ToDateTime(boardSettings.LastDigestSend, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                lastSend = DateTime.MinValue;
            }
        }

#if (DEBUG)
        // haven't sent in X hours or more and it's 12 to 5 am.
        var sendDigest = lastSend < now.AddHours(-sendEveryXHours);
#else
        // haven't sent in X hours or more and it's 12 to 5 am.
        var sendDigest = lastSend < now.AddHours(-sendEveryXHours)
                         && now < now.Date.AddHours(6);
#endif
        if (!sendDigest && !boardSettings.ForceDigestSend)
        {
            return false;
        }

        // we're good to send -- update latest send so no duplication...
        boardSettings.LastDigestSend = now.ToString(CultureInfo.InvariantCulture);
        boardSettings.ForceDigestSend = false;

        BoardContext.Current.Get<BoardSettingsService>().SaveRegistry(boardSettings);

        return true;
    }

    /// <summary>
    /// Sends the digest to the users of the board who want it, if it is time; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    private async Task SendDigestAsync()
    {
        try
        {
            // only the own board: the application serves one board (the board id of the configuration), the digest
            // has its topics, name and links; the other boards send their digests in their own application
            var boardId = BoardContext.Current.PageBoardID;
            var boardSettings = BoardContext.Current.BoardSettings;

            if (!IsTimeToSendDigestForBoard(boardSettings))
            {
                return;
            }

            // get users with digest enabled...
            var usersWithDigest = await this.GetRepository<User>().GetAsync(
                u => u.BoardID == boardId && (u.Flags & 2) == 2 && (u.Flags & 4) != 4
                     && (u.Flags & 32) != 32 && u.DailyDigest);

            if (usersWithDigest.HasItems())
            {
                // start sending...
                await this.SendDigestToUsersAsync(usersWithDigest, boardSettings);
            }
            else
            {
                this.Get<ILogger<DigestSendTask>>().Info("no user found");
            }
        }
        catch (Exception ex)
        {
            this.Get<ILogger<DigestSendTask>>().Error(ex, $"Error In {this.TaskName} Task");
        }
    }

    /// <summary>
    /// Creates the digest email of each user and queues the emails for sending (a user without provider key is skipped).
    /// </summary>
    /// <param name="usersWithDigest">The users with digest.</param>
    /// <param name="boardSettings">The board settings.</param>
    /// <returns>A task that represents the work.</returns>
    private async Task SendDigestToUsersAsync(IEnumerable<User> usersWithDigest, BoardSettings boardSettings)
    {
        var mailMessages = new List<MimeMessage>();

        var boardEmail = new MailboxAddress(boardSettings.Name, boardSettings.ForumEmail);

        foreach (var user in usersWithDigest)
        {
            try
            {
                if (user.ProviderUserKey == null)
                {
                    continue;
                }

                var digestMail = this.Get<IDigestService>().CreateDigest(
                    user,
                    boardEmail,
                    user.Email,
                    user.DisplayOrUserName());

                mailMessages.Add(digestMail);
            }
            catch (Exception e)
            {
                this.Get<ILogger<DigestSendTask>>().Error(e, $"Error In Creating Digest for PageUser {user.ID}");
            }
        }

        await this.Get<IMailService>().SendAllAsync(mailMessages);

        this.Get<ILogger<DigestSendTask>>().Info($"Digest queued for {mailMessages.Count} user(s)");
    }
}