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
using System.Threading.Tasks;

using YAF.Core.Logger;

/// <summary>
/// Sends the due mails of the mail queue every minute (the mails that are sent again later, after a restart of the
/// application, after the pause of a throttling mail server) and deletes the old entries once an hour.
/// </summary>
public class MailSendTask : IntermittentBackgroundTask
{
    /// <summary>
    /// When the old entries were deleted last.
    /// </summary>
    private DateTime lastCleanUp = DateTime.MinValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="MailSendTask"/> class.
    /// </summary>
    public MailSendTask()
    {
        this.RunPeriodMs = 60000;
        this.StartDelayMs = 15000;
    }

    /// <summary>
    /// Gets the task name.
    /// </summary>
    public override string TaskName => nameof(MailSendTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    public override string TaskDescription => "Sends the mails of the mail queue";

    /// <summary>
    /// Sends the due mails and, once an hour, deletes the old entries of the queue; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
    {
        try
        {
            var processor = this.Get<IMailQueueProcessor>();

            await processor.ProcessAsync();

            if (DateTime.UtcNow - this.lastCleanUp > TimeSpan.FromHours(1))
            {
                this.lastCleanUp = DateTime.UtcNow;

                await processor.CleanUpAsync();
            }
        }
        catch (Exception x)
        {
            this.Logger.TaskFailed(x, this.TaskName);
        }
    }
}
