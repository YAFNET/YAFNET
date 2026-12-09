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

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// Locks the topics of the forums with an auto-lock setting: topics without a new post for the days of the forum
/// and solved topics (every hour).
/// </summary>
public class AutoLockTopicsTask : IntermittentBackgroundTask
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AutoLockTopicsTask"/> class.
    /// </summary>
    public AutoLockTopicsTask()
    {
        this.RunPeriodMs = 3600000;
        this.StartDelayMs = 60000;
    }

    /// <summary>
    /// Gets the task name.
    /// </summary>
    public override string TaskName => nameof(AutoLockTopicsTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    public override string TaskDescription => "Locks inactive and solved topics of the forums with an auto-lock setting";

    /// <summary>
    /// Locks the topics that are due; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
    {
        try
        {
            var locked = await this.GetRepository<Topic>().AutoLockAsync(DateTime.UtcNow);

            if (locked > 0)
            {
                this.Logger.Info($"{this.TaskName}: {locked} topics locked");
            }
        }
        catch (Exception x)
        {
            this.Logger.Error(x, $"Error In {this.TaskName} Task");
        }
    }
}
