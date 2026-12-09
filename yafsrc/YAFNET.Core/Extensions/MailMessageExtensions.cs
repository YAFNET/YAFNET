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

using System;

namespace YAF.Core.Extensions;

using MimeKit;

/// <summary>
/// Extensions for the <see cref="MimeMessage"/>.
/// </summary>
public static class MailMessageExtensions
{
    /// <summary>
    /// Fills the mail message: adds the recipient and the sender, sets the subject and a body with a text and an
    /// html part.
    /// </summary>
    /// <param name="mailMessage">The mail message.</param>
    /// <param name="fromAddress">The from address.</param>
    /// <param name="toAddress">The to address.</param>
    /// <param name="senderAddress">The sender address (optional).</param>
    /// <param name="subject">The subject.</param>
    /// <param name="bodyText">The plain text body.</param>
    /// <param name="bodyHtml">The html body.</param>
    public static void Populate(
        this MimeMessage mailMessage,
        MailboxAddress fromAddress,
        MailboxAddress toAddress,
        MailboxAddress senderAddress,
        string subject,
        string bodyText,
        string bodyHtml)
    {
        ArgumentNullException.ThrowIfNull(mailMessage);
        ArgumentNullException.ThrowIfNull(fromAddress);
        ArgumentNullException.ThrowIfNull(toAddress);

        mailMessage.To.Add(toAddress);
        mailMessage.From.Add(fromAddress);

        mailMessage.Sender = senderAddress;

        mailMessage.Subject = subject;

        var builder = new BodyBuilder { TextBody = bodyText, HtmlBody = bodyHtml };

        mailMessage.Body = builder.ToMessageBody();
    }
}