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
using System.IO;
using System.Linq;

using MimeKit;

using YAF.Types.Models;

/// <summary>
/// Saves a mail in the mail queue and reads it again.
/// </summary>
public static class MailQueueMessage
{
    /// <summary>
    /// Creates the queue entry of a mail.
    /// </summary>
    /// <param name="message">The mail.</param>
    /// <param name="now">When the mail is queued (UTC).</param>
    /// <param name="nextAttempt">When the mail is sent (UTC).</param>
    /// <returns>The <see cref="MailQueue"/>.</returns>
    public static MailQueue ToQueue(MimeMessage message, DateTime now, DateTime nextAttempt)
    {
        ArgumentNullException.ThrowIfNull(message);

        // the same mail when it is sent again (the receiving servers see a resent mail as the same mail)
        if (message.MessageId.IsNotSet())
        {
            message.MessageId = MimeKit.Utils.MimeUtils.GenerateMessageId();
        }

        var recipients = string.Join(
            ", ",
            message.To.Mailboxes.Concat(message.Cc.Mailboxes).Concat(message.Bcc.Mailboxes).Select(m => m.Address));

        return new MailQueue
               {
                   Created = now,
                   NextAttempt = nextAttempt,
                   Status = (int)MailQueueStatus.Pending,
                   ToEmail = Cut(recipients, 255) ?? string.Empty,
                   Subject = Cut(message.Subject, 255),
                   Message = Serialize(message)
               };
    }

    /// <summary>
    /// Writes the mail as text (7 bit: the text parts are encoded, so the text is the same when it is read again).
    /// </summary>
    /// <param name="message">The mail.</param>
    /// <returns>The mail as text.</returns>
    public static string Serialize(MimeMessage message)
    {
        message.Prepare(EncodingConstraint.SevenBit);

        using var stream = new MemoryStream();

        message.WriteTo(FormatOptions.Default, stream);

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// Reads a saved mail.
    /// </summary>
    /// <param name="text">The mail as text.</param>
    /// <returns>The <see cref="MimeMessage"/>.</returns>
    public static MimeMessage Deserialize(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        return MimeMessage.Load(stream);
    }

    /// <summary>
    /// The text without what is longer than the column.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The length of the column.</param>
    /// <returns>The text.</returns>
    private static string Cut(string text, int length)
    {
        return text is null || text.Length <= length ? text : text[..length];
    }
}
