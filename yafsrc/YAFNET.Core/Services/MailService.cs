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
using System.Threading.Tasks;

using MailKit.Security;

using Microsoft.Extensions.Logging;

using MimeKit;

using YAF.Core.Logger;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
///     Sends the mails of the forum: they are saved in the mail queue and sent by the <see cref="IMailQueueProcessor"/>,
///     so a mail is not lost when the mail server is not reachable or throttles the sending.
/// </summary>
public class MailService : IMailService, IHaveServiceLocator
{
    /// <summary>
    /// The transport.
    /// </summary>
    private readonly IMailSender transport;

    /// <summary>
    /// Initializes a new instance of the <see cref="MailService"/> class.
    /// </summary>
    /// <param name="transport">
    /// The transport (SMTP).
    /// </param>
    public MailService(IMailSender transport)
    {
        this.transport = transport;
    }

    /// <summary>
    ///     Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Gets or sets the clock (the system clock, tests set a fixed time).
    /// </summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>
    /// Gets the encryption of the connection to the mail server (see
    /// <see cref="SmtpMailSender.GetSecureSocketOptions"/>).
    /// </summary>
    /// <param name="mailConfiguration">The mail configuration.</param>
    /// <returns>The <see cref="SecureSocketOptions"/>.</returns>
    public static SecureSocketOptions GetSecureSocketOptions(MailConfiguration mailConfiguration)
    {
        return SmtpMailSender.GetSecureSocketOptions(mailConfiguration);
    }

    /// <summary>
    /// Queues the mails and starts sending them in the background.
    /// </summary>
    /// <param name="messages">
    ///     The messages.
    /// </param>
    public async Task SendAllAsync(IEnumerable<MimeMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);

        var mailMessages = messages.Where(m => m != null).ToList();

        if (mailMessages.Count == 0)
        {
            return;
        }

        var now = MailQueueProcessor.Truncate(this.TimeProvider.GetUtcNow().UtcDateTime);

        // the mail server throttles the sending: the mails wait for the end of the pause
        var nextAttempt = this.transport.PausedUntil is { } paused && paused.UtcDateTime > now
                              ? MailQueueProcessor.Truncate(paused.UtcDateTime)
                              : now;

        var queue = mailMessages.Select(m => MailQueueMessage.ToQueue(m, now, nextAttempt)).ToList();

        await this.GetRepository<MailQueue>().DbAccess.ExecuteAsync(
            async db =>
            {
                await db.InsertAllAsync(queue);
                return queue.Count;
            });

        this.Get<IMailQueueProcessor>().Wake();
    }

    /// <summary>
    /// Sends the mails at once, without the mail queue. When no mail was sent the error is thrown.
    /// </summary>
    /// <param name="messages">
    ///     The messages.
    /// </param>
    public async Task SendNowAsync(IEnumerable<MimeMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);

        var mailMessages = messages.Where(m => m != null).ToList();

        var sent = 0;
        Exception firstError = null;
        MailThrottledException throttled = null;

        await this.transport.SendAsync(
            mailMessages,
            (_, result) =>
            {
                switch (result.Outcome)
                {
                    case MailSendOutcome.Sent:
                        sent++;
                        break;
                    case MailSendOutcome.Throttled:
                        throttled ??= result.Error as MailThrottledException ?? new MailThrottledException(
                                          (this.transport.PausedUntil ?? this.TimeProvider.GetUtcNow()).ToLocalTime(),
                                          result.Error);
                        break;
                    default:
                        this.Get<ILogger<MailService>>().MailFailed(result.Error);
                        firstError ??= result.Error;
                        break;
                }

                return Task.CompletedTask;
            });

        if (throttled is not null)
        {
            this.Get<ILogger<MailService>>().MailThrottled(throttled.Message, throttled.InnerException?.Message);

            throw throttled;
        }

        // no mail was sent (e.g. the test mail): the caller reports the error
        if (sent == 0 && firstError is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstError).Throw();
        }
    }
}
