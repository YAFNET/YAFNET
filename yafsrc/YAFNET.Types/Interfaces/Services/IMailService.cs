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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using MimeKit;

/// <summary>
/// Sends the mails of the forum.
/// </summary>
public interface IMailService
{
    /// <summary>
    /// Queues the mails: they are saved in the mail queue and sent in the background, a mail the mail server can not
    /// take now (not reachable, throttled, a temporary error) is sent again later.
    /// </summary>
    /// <param name="messages">
    ///     The messages.
    /// </param>
    Task SendAllAsync(IEnumerable<MimeMessage> messages);

    /// <summary>
    /// Sends the mails at once, without the mail queue (e.g. the test mail of the admin, who wants to see the error
    /// of the mail server). When no mail was sent the error is thrown.
    /// </summary>
    /// <param name="messages">
    ///     The messages.
    /// </param>
    Task SendNowAsync(IEnumerable<MimeMessage> messages) => this.SendAllAsync(messages);
}