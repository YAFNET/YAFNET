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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using System.Collections.Concurrent;

using MimeKit;

using YAF.Types.Interfaces.Services;

/// <summary>
/// An <see cref="IMailService"/> that records the mails instead of sending them (the test host has no mail server).
/// </summary>
public class RecordingMailService : IMailService
{
    private readonly ConcurrentQueue<MimeMessage> sent = new();

    /// <summary>
    /// Gets the sent mails.
    /// </summary>
    public IReadOnlyList<MimeMessage> Sent => [.. this.sent];

    /// <inheritdoc />
    /// <summary>
    /// Gets or sets the recipient address whose mails fail like a mail server that refuses them (null: none).
    /// </summary>
    public string FailingAddress { get; set; }

    public Task SendAllAsync(IEnumerable<MimeMessage> messages)
    {
        foreach (var message in messages)
        {
            if (this.FailingAddress != null && message.To.Mailboxes.Any(m => m.Address == this.FailingAddress))
            {
                throw new InvalidOperationException($"The mail server refused {this.FailingAddress}");
            }

            this.sent.Enqueue(message);
        }

        return Task.CompletedTask;
    }
}
