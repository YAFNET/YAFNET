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

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Sends the mails of the mail queue.
/// </summary>
public interface IMailQueueProcessor
{
    /// <summary>
    /// Sends the due mails in the background (right after mails were queued); when the queue is already being sent
    /// it is sent again afterwards.
    /// </summary>
    void Wake();

    /// <summary>
    /// Sends the due mails (until none is due, the mail server fails or throttles, or the limit per hour is reached).
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The number of mails the mail server accepted.</returns>
    Task<int> ProcessAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the sent mails after two days and the failed mails after 30 days.
    /// </summary>
    /// <returns>The task.</returns>
    Task CleanUpAsync();
}
