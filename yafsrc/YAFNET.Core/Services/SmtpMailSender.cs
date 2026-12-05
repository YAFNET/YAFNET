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
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

using Microsoft.Extensions.Options;

using MimeKit;

using YAF.Types.Objects;

/// <summary>
/// Sends mails to the mail server (SMTP) and tells for every mail whether it was sent, refused for good, failed for
/// now or throttled.
/// </summary>
public class SmtpMailSender : IMailSender
{
    /// <summary>
    /// How long no mails are sent after the mail server throttled the sending (hosters limit the mails per hour).
    /// </summary>
    public static readonly TimeSpan ThrottlePause = TimeSpan.FromHours(1);

    /// <summary>
    /// The words of a mail server error that tell the sending is throttled.
    /// </summary>
    private static readonly string[] ThrottleWords =
    [
        "throttl", "messaging limit", "sending limit", "message limit", "rate limit", "too many messages"
    ];

    /// <summary>
    /// The mail config.
    /// </summary>
    private readonly MailConfiguration mailConfig;

    /// <summary>
    /// Until when no mails are sent (the transport is a single instance).
    /// </summary>
    private DateTimeOffset pausedUntil = DateTimeOffset.MinValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="SmtpMailSender"/> class.
    /// </summary>
    /// <param name="mailConfiguration">The mail configuration.</param>
    public SmtpMailSender(IOptions<MailConfiguration> mailConfiguration)
    {
        this.mailConfig = mailConfiguration.Value;
    }

    /// <summary>
    /// Gets or sets the clock of the throttle pause (the system clock, tests set a fixed time).
    /// </summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>
    /// Gets until when the mail server throttles the sending, or null.
    /// </summary>
    public DateTimeOffset? PausedUntil =>
        this.TimeProvider.GetUtcNow() < this.pausedUntil ? this.pausedUntil : null;

    /// <summary>
    /// Gets the encryption of the connection to the mail server: the configured one, or Auto (SSL on connect for port
    /// 465, otherwise STARTTLS when the server offers it). Only STARTTLS was used, a server on port 465 (SSL only)
    /// could not be used.
    /// </summary>
    /// <param name="mailConfiguration">The mail configuration.</param>
    /// <returns>The <see cref="SecureSocketOptions"/>.</returns>
    public static SecureSocketOptions GetSecureSocketOptions(MailConfiguration mailConfiguration)
    {
        return Enum.TryParse<SecureSocketOptions>(mailConfiguration?.Security, true, out var options)
               && Enum.IsDefined(options)
                   ? options
                   : SecureSocketOptions.Auto;
    }

    /// <summary>
    /// Tells what an error of the mail server means for the mail: throttled (a limit of the hoster), refused for
    /// good (5xx, a mail MailKit can not send at all) or temporary (4xx, the connection, the login).
    /// </summary>
    /// <param name="ex">The error.</param>
    /// <returns>The <see cref="MailSendOutcome"/>.</returns>
    public static MailSendOutcome Classify(Exception ex)
    {
        switch (ex)
        {
            case SmtpCommandException command when IsThrottled(command):
                return MailSendOutcome.Throttled;
            case SmtpCommandException command:
                return (int)command.StatusCode >= 500 ? MailSendOutcome.Permanent : MailSendOutcome.Temporary;
            case AuthenticationException:
            case SmtpProtocolException:
            case ServiceNotConnectedException:
            case IOException:
            case SocketException:
            case TimeoutException:
            case OperationCanceledException:
                return MailSendOutcome.Temporary;
            case ArgumentException:
            case InvalidOperationException:
            case FormatException:
                // e.g. a mail without recipients or with an address MailKit can not send
                return MailSendOutcome.Permanent;
            default:
                return MailSendOutcome.Temporary;
        }
    }

    /// <summary>
    /// Sends the mails in one connection, one after the other.
    /// </summary>
    /// <param name="messages">The mails.</param>
    /// <param name="onResult">Gets the index and the result of a mail.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    public async Task SendAsync(
        IReadOnlyList<MimeMessage> messages,
        Func<int, MailSendResult, Task> onResult,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(onResult);

        if (messages.Count == 0)
        {
            return;
        }

        // the mail server throttled the sending: no new connection (each would fail)
        if (this.PausedUntil is { } paused)
        {
            var error = new MailThrottledException(paused.ToLocalTime());

            for (var i = 0; i < messages.Count; i++)
            {
                await onResult(i, new MailSendResult(MailSendOutcome.Throttled, error));
            }

            return;
        }

        using var smtpClient = new SmtpClient();

        try
        {
            await smtpClient.ConnectAsync(
                this.mailConfig.Host,
                this.mailConfig.Port,
                GetSecureSocketOptions(this.mailConfig),
                cancellationToken);

            if (this.mailConfig.Password.IsSet() && this.mailConfig.UserName.IsSet())
            {
                await smtpClient.AuthenticateAsync(this.mailConfig.UserName, this.mailConfig.Password, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // the mail server is not reachable or the login failed: no mail could be sent, all are tried again
            var outcome = Classify(ex) == MailSendOutcome.Throttled ? this.Pause() : MailSendOutcome.Temporary;

            for (var i = 0; i < messages.Count; i++)
            {
                await onResult(i, new MailSendResult(outcome, ex));
            }

            return;
        }

        for (var i = 0; i < messages.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await smtpClient.SendAsync(messages[i], cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                var outcome = Classify(ex);

                if (outcome == MailSendOutcome.Throttled)
                {
                    // e.g. the hourly mail limit of the hoster: the other mails are not tried
                    await onResult(i, new MailSendResult(this.Pause(), ex));
                    break;
                }

                await onResult(i, new MailSendResult(outcome, ex));

                // the connection is lost: the other mails are not tried
                if (!smtpClient.IsConnected)
                {
                    break;
                }

                continue;
            }

            await onResult(i, new MailSendResult(MailSendOutcome.Sent));
        }

        if (smtpClient.IsConnected)
        {
            try
            {
                await smtpClient.DisconnectAsync(true, cancellationToken);
            }
            catch (Exception)
            {
                // the mails are sent, a failed QUIT does not matter
            }
        }
    }

    /// <summary>
    /// Determines whether the mail server throttles the sending (e.g. "You have exceeded your session messaging limits",
    /// "Sender is throttled"): a temporary (4xx) refusal of the sender, or a refusal that names a limit.
    /// </summary>
    /// <param name="command">The error of the mail server.</param>
    /// <returns>Returns if the sending is throttled.</returns>
    private static bool IsThrottled(SmtpCommandException command)
    {
        if (command.ErrorCode == SmtpErrorCode.SenderNotAccepted && (int)command.StatusCode is >= 400 and < 500)
        {
            return true;
        }

        return ThrottleWords.Any(w => command.Message.Contains(w, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Pauses the sending for <see cref="ThrottlePause"/>.
    /// </summary>
    /// <returns><see cref="MailSendOutcome.Throttled"/>.</returns>
    private MailSendOutcome Pause()
    {
        this.pausedUntil = this.TimeProvider.GetUtcNow().Add(ThrottlePause);

        return MailSendOutcome.Throttled;
    }
}
