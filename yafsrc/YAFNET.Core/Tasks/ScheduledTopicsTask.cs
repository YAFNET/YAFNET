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
using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// Publishes the scheduled topics whose time has come and ends the priority (sticky, announcement) of topics whose
/// priority end has passed (every minute).
/// </summary>
public class ScheduledTopicsTask : IntermittentBackgroundTask
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScheduledTopicsTask"/> class.
    /// </summary>
    public ScheduledTopicsTask()
    {
        this.RunPeriodMs = 60000;
        this.StartDelayMs = 20000;
    }

    /// <summary>
    /// Gets the task name.
    /// </summary>
    public override string TaskName => nameof(ScheduledTopicsTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    public override string TaskDescription => "Publishes the scheduled topics and ends the priority of topics";

    /// <summary>
    /// Ends the expired topic priorities and publishes the due scheduled topics; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
    {
        try
        {
            var now = DateTime.UtcNow;

            await this.GetRepository<Topic>().EndPrioritiesAsync(now);
            await this.GetRepository<ScheduledTopic>().PublishDueAsync(now);
        }
        catch (Exception x)
        {
            this.Logger.TaskFailed(x, this.TaskName);
        }
    }
}
