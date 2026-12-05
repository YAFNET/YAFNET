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


namespace YAF.Types.Objects;

/// <summary>
/// What happened to a mail the mail server was asked to send.
/// </summary>
public enum MailSendOutcome
{
    /// <summary>
    /// The mail server accepted the mail.
    /// </summary>
    Sent,

    /// <summary>
    /// The mail is refused for good (5xx, e.g. an unknown recipient, the mail is too large): it is not sent again.
    /// </summary>
    Permanent,

    /// <summary>
    /// The mail could not be sent now (4xx, the mail server is not reachable, the login failed): it is sent again
    /// later.
    /// </summary>
    Temporary,

    /// <summary>
    /// The mail server throttles the sending (e.g. the hourly limit of the hoster): no mail is sent until the pause
    /// is over.
    /// </summary>
    Throttled
}

/// <summary>
/// The result of one mail.
/// </summary>
/// <param name="Outcome">What happened to the mail.</param>
/// <param name="Error">The error (null when the mail was sent).</param>
public sealed record MailSendResult(MailSendOutcome Outcome, Exception Error = null);
