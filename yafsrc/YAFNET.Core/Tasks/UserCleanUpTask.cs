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
/// Ends the suspension of the users whose suspension is over (every hour).
/// </summary>
public class UserCleanUpTask : IntermittentBackgroundTask
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserCleanUpTask"/> class.
    /// </summary>
    public UserCleanUpTask()
    {
        // set interval values...
        this.RunPeriodMs = 3600000;
        this.StartDelayMs = 30000;
    }

    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    /// <value>
    /// The name of the task.
    /// </value>
    public override string TaskName => nameof(UserCleanUpTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    /// <value>
    /// The task description.
    /// </value>
    public override string TaskDescription => "(Un)suspend users after suspension time is over.";

    /// <summary>
    /// Ends the expired suspensions of the users of all boards; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
    {
        try
        {
            // get all boards...
            var boardIds = await this.GetRepository<Board>().GetAllBoardIdsAsync();

            // go through each board...
            foreach (var i in boardIds)
            {
                await Task.Run(() => this.CleanUpUsersAsync(i));
            }
        }
        catch (Exception x)
        {
            this.Logger.TaskFailed(x, this.TaskName);
        }
    }

    /// <summary>
    /// Ends the expired suspensions of the users of a board, sends each user the notification that the suspension
    /// ended and raises the <see cref="UpdateUserEvent"/>.
    /// </summary>
    /// <param name="boardId">The board identifier.</param>
    /// <returns>A task that represents the work.</returns>
    private async Task CleanUpUsersAsync(int boardId)
    {
        // Check for users ...
        var users = await this.GetRepository<User>().GetAsync(
                        u => u.BoardID == boardId && u.Suspended.HasValue && u.Suspended < DateTime.UtcNow);

        // un-suspend these users...
        foreach (var user in users)
        {
            await this.GetRepository<User>().SuspendAsync(user.ID);

            // like when the user visits the forum after the suspension (then the mail was only sent when the user
            // came back before this task ran)
            await this.Get<ISendNotification>().SendUserSuspensionEndedNotificationAsync(user);

            this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(user.ID));
        }
    }
}