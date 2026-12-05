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


namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MimeKit;

using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// Sends the mails of the mail queue: a mail the mail server refuses for good is not sent again, a mail that could
/// not be sent now (not reachable, a temporary error) is sent again later (after 1, 5, 15, 30 minutes, 1, 2, then
/// every 4 hours, for 3 days), when the mail server throttles the sending no mail is sent for an hour.
/// </summary>
public class MailQueueProcessor : IMailQueueProcessor, IHaveServiceLocator
{
    /// <summary>
    /// The most mails of one connection.
    /// </summary>
    public const int BatchSize = 50;

    /// <summary>
    /// How long a mail that could not be sent is tried again.
    /// </summary>
    public static readonly TimeSpan GiveUpAfter = TimeSpan.FromDays(3);

    /// <summary>
    /// How long a sender keeps the mails it took (a sender that stopped leaves them to the next one).
    /// </summary>
    public static readonly TimeSpan LockTime = TimeSpan.FromMinutes(10);

    /// <summary>
    /// How long the sent mails are kept (without their content, for the limit per hour and the mail queue page).
    /// </summary>
    public static readonly TimeSpan KeepSent = TimeSpan.FromDays(2);

    /// <summary>
    /// How long the failed mails are kept (the admin can send them again).
    /// </summary>
    public static readonly TimeSpan KeepFailed = TimeSpan.FromDays(30);

    /// <summary>
    /// The minutes until the next attempt, by the number of attempts.
    /// </summary>
    private static readonly int[] RetryMinutes = [1, 5, 15, 30, 60, 120, 240];

    /// <summary>
    /// The transport.
    /// </summary>
    private readonly IMailSender transport;

    /// <summary>
    /// The mail configuration.
    /// </summary>
    private readonly MailConfiguration mailConfig;

    /// <summary>
    /// Only one sender at a time (in this application).
    /// </summary>
    private readonly SemaphoreSlim running = new(1, 1);

    /// <summary>
    /// 1 when the queue should be sent (again).
    /// </summary>
    private int pending;

    /// <summary>
    /// Initializes a new instance of the <see cref="MailQueueProcessor"/> class.
    /// </summary>
    /// <param name="transport">The transport.</param>
    /// <param name="mailConfiguration">The mail configuration.</param>
    public MailQueueProcessor(IMailSender transport, IOptions<MailConfiguration> mailConfiguration)
    {
        this.transport = transport;
        this.mailConfig = mailConfiguration.Value ?? new MailConfiguration();
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Gets or sets the clock (the system clock, tests set a fixed time).
    /// </summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>
    /// Gets the time until the next attempt of a mail.
    /// </summary>
    /// <param name="tries">The attempts so far (1 or more).</param>
    /// <returns>The time until the next attempt.</returns>
    public static TimeSpan RetryDelay(int tries)
    {
        return TimeSpan.FromMinutes(RetryMinutes[Math.Clamp(tries, 1, RetryMinutes.Length) - 1]);
    }

    /// <summary>
    /// Sends the due mails in the background.
    /// </summary>
    public void Wake()
    {
        // without the execution context of the request (see IntermittentBackgroundTask.StartInBackground)
        using (ExecutionContext.SuppressFlow())
        {
            _ = Task.Run(
                async () =>
                {
                    try
                    {
                        await this.ProcessAsync();
                    }
                    catch (Exception ex)
                    {
                        // the mails stay in the queue, the task sends them
                        this.Get<ILogger<MailQueueProcessor>>().Error(ex, "Error in the mail queue");
                    }
                });
        }
    }

    /// <summary>
    /// Sends the due mails.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of mails the mail server accepted.</returns>
    public async Task<int> ProcessAsync(CancellationToken cancellationToken = default)
    {
        // a call while the queue is sent lets the running sender look again for new mails
        Interlocked.Exchange(ref this.pending, 1);

        var sent = 0;

        while (Volatile.Read(ref this.pending) == 1)
        {
            if (!await this.running.WaitAsync(0, cancellationToken))
            {
                return sent;
            }

            try
            {
                Interlocked.Exchange(ref this.pending, 0);

                bool more;

                do
                {
                    (var batchSent, more) = await this.SendBatchAsync(cancellationToken);

                    sent += batchSent;
                }
                while (more && !cancellationToken.IsCancellationRequested);
            }
            finally
            {
                this.running.Release();
            }
        }

        return sent;
    }

    /// <summary>
    /// Deletes the sent mails after two days and the failed mails after 30 days.
    /// </summary>
    /// <returns>The task.</returns>
    public Task CleanUpAsync()
    {
        var now = this.Now();

        return this.GetRepository<MailQueue>().CleanUpAsync(now - KeepSent, now - KeepFailed);
    }

    /// <summary>
    /// Sends one batch of due mails in one connection.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of sent mails, and whether more mails can be sent now.</returns>
    private async Task<(int Sent, bool More)> SendBatchAsync(CancellationToken cancellationToken)
    {
        if (this.transport.PausedUntil.HasValue)
        {
            return (0, false);
        }

        var repository = this.GetRepository<MailQueue>();
        var now = this.Now();
        var size = BatchSize;

        // the limit of the hoster: the other mails are sent in the next hour
        if (this.mailConfig.MaxMailsPerHour > 0)
        {
            var sentLastHour = await repository.CountSentSinceAsync(now.AddHours(-1));
            var allowed = this.mailConfig.MaxMailsPerHour - (int)sentLastHour;

            if (allowed <= 0)
            {
                return (0, false);
            }

            size = Math.Min(size, allowed);
        }

        var mails = await repository.ClaimDueAsync(now, now + LockTime, size);

        if (mails.Count == 0)
        {
            return (0, false);
        }

        var logger = this.Get<ILogger<MailQueueProcessor>>();

        var rows = new List<MailQueue>();
        var messages = new List<MimeMessage>();

        foreach (var mail in mails)
        {
            try
            {
                messages.Add(MailQueueMessage.Deserialize(mail.Message));
                rows.Add(mail);
            }
            catch (Exception ex)
            {
                // can never be sent
                await repository.MarkFailedAsync(mail.ID, mail.Tries, ex.Message);
                logger.Error(ex, $"The mail {mail.ID} of the mail queue can not be read");
            }
        }

        var tried = new HashSet<int>();
        var sent = 0;
        var stop = false;
        Exception temporaryError = null;
        var temporaryCount = 0;
        DateTime? throttledUntil = null;
        Exception throttleError = null;

        await this.transport.SendAsync(
            messages,
            async (index, result) =>
            {
                tried.Add(index);

                var row = rows[index];
                var at = this.Now();
                var tries = row.Tries + 1;

                switch (result.Outcome)
                {
                    case MailSendOutcome.Sent:
                        await repository.MarkSentAsync(row.ID, tries, at);
                        sent++;
                        break;

                    case MailSendOutcome.Permanent:
                        await repository.MarkFailedAsync(row.ID, tries, result.Error?.Message);
                        logger.Warn(
                            "{0}",
                            $"The mail to {row.ToEmail} (\"{row.Subject}\") was refused by the mail server and is not sent again: {result.Error?.Message}");
                        break;

                    case MailSendOutcome.Throttled:
                        // the attempt does not count, the mail is sent after the pause
                        stop = true;
                        throttledUntil = this.transport.PausedUntil?.UtcDateTime ?? at + SmtpMailSender.ThrottlePause;
                        throttleError ??= result.Error;
                        await repository.RetryLaterAsync(
                            row.ID,
                            row.Tries,
                            Truncate(throttledUntil.Value),
                            result.Error?.Message);
                        break;

                    default:
                        stop = true;

                        if (row.Created < at - GiveUpAfter)
                        {
                            await repository.MarkFailedAsync(row.ID, tries, result.Error?.Message);
                            logger.Warn(
                                "{0}",
                                $"The mail to {row.ToEmail} (\"{row.Subject}\") could not be sent for {GiveUpAfter.TotalDays} days and is not sent again: {result.Error?.Message}");
                        }
                        else
                        {
                            await repository.RetryLaterAsync(row.ID, tries, at + RetryDelay(tries), result.Error?.Message);
                            temporaryError ??= result.Error;
                            temporaryCount++;
                        }

                        break;
                }
            },
            cancellationToken);

        // the mails after a lost connection or a throttle were not tried
        for (var i = 0; i < rows.Count; i++)
        {
            if (!tried.Contains(i))
            {
                await repository.ReleaseAsync(rows[i].ID);
                stop = true;
            }
        }

        if (throttledUntil.HasValue)
        {
            // the other waiting mails too, also after a restart of the application
            await repository.PauseAsync(Truncate(throttledUntil.Value));

            logger.Warn(
                "{0}",
                $"The mail server throttles the sending ({throttleError?.Message}), the waiting mails are sent after {throttledUntil.Value:u}.");
        }

        if (temporaryError is not null)
        {
            // one entry for the run, not one for every mail
            logger.Warn(
                "{0}",
                $"{temporaryCount} mail(s) could not be sent, they are sent again later: {temporaryError.Message}");
        }

        return (sent, !stop && mails.Count == size);
    }

    /// <summary>
    /// The time without the fractions of a second (SQLite compares the times as text).
    /// </summary>
    /// <returns>The time (UTC).</returns>
    private DateTime Now()
    {
        return Truncate(this.TimeProvider.GetUtcNow().UtcDateTime);
    }

    /// <summary>
    /// The time without the fractions of a second.
    /// </summary>
    /// <param name="time">The time (UTC).</param>
    /// <returns>The time.</returns>
    internal static DateTime Truncate(DateTime time)
    {
        return new DateTime(time.Ticks - (time.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
    }
}
