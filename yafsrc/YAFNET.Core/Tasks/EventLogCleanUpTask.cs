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
using System.Linq;
using System.Threading.Tasks;

using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Models;

/// <summary>
/// Deletes the old entries of the event log (every hour): each board keeps its entries as many days as its setting
/// EventLogMaxDays says, at most EventLogMaxMessages entries are kept. The entries were only deleted when an admin
/// opened the event log or the spam log (with the settings of that board for the entries of all boards). After the
/// days of the setting EventLogAnonymizeDays the IP addresses and user agents of the visitors are removed.
/// </summary>
public class EventLogCleanUpTask : IntermittentBackgroundTask
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EventLogCleanUpTask"/> class.
    /// </summary>
    public EventLogCleanUpTask()
    {
        this.RunPeriodMs = 3600000;
        this.StartDelayMs = 60000;
    }

    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    public override string TaskName => nameof(EventLogCleanUpTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    public override string TaskDescription => "Deletes the old entries of the event log and of the audit log and removes the IP addresses of the visitors from the older entries.";

    /// <summary>
    /// Deletes the old entries with the settings of all boards; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
    {
        try
        {
            var boardIds = await this.GetRepository<Board>().GetAllBoardIdsAsync();

            var settings = boardIds.Distinct().ToDictionary(
                id => id,
                id => this.Get<BoardSettingsService>().LoadBoardSettings(id, null));

            if (settings.Count == 0)
            {
                return;
            }

            var eventLog = this.GetRepository<EventLog>();

            // the audit log has its own days (at least one)
            eventLog.DeleteOld(
                settings.ToDictionary(s => s.Key, s => s.Value.EventLogMaxDays),
                settings.Values.Max(s => s.EventLogMaxMessages),
                settings.ToDictionary(s => s.Key, s => Math.Max(1, s.Value.AuditLogMaxDays)));

            eventLog.AnonymizeOld(settings.ToDictionary(s => s.Key, s => s.Value.EventLogAnonymizeDays));
        }
        catch (Exception x)
        {
            this.Logger.TaskFailed(x, this.TaskName);
        }
    }
}
