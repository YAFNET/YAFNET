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
/// Deletes a forum in the background, or moves its topics to another forum and deletes it.
/// </summary>
public class ForumDeleteTask : LongBackgroundTask, ICriticalBackgroundTask
{
    /// <summary>
    /// The names of the tasks that must not run while a forum is deleted.
    /// </summary>
    private readonly static string[] BlockingTaskNames = Constants.ForumRebuild.BlockingTaskNames;

    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    /// <value>
    /// The name of the task.
    /// </value>
    public override string TaskName => nameof(ForumDeleteTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    /// <value>
    /// The task description.
    /// </value>
    public override string TaskDescription => "Deletes the selected forums.";

    /// <summary>
    /// Gets or sets the id of the forum to delete.
    /// </summary>
    public int ForumId { get; set; }

    /// <summary>
    /// Gets or sets the id of the forum the topics are moved to; <c>-1</c> deletes the topics with the forum.
    /// </summary>
    public int ForumNewId { get; set; }

    /// <summary>
    /// Starts the task that deletes a forum with its topics.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="failureMessage">
    /// The failure message - is empty if task is launched successfully.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task was started; <see langword="false"/> if there is no task manager or a blocking task is running.
    /// </returns>
    public static bool Start(int boardId, int forumId, out string failureMessage)
    {
        failureMessage = string.Empty;
        if (BoardContext.Current.Get<ITaskModuleManager>() == null)
        {
            return false;
        }

        // the task is not started while another delete is running (or not yet cleaned up)
        if (!BoardContext.Current.Get<ITaskModuleManager>().AreTasksRunning(BlockingTaskNames)
            && BoardContext.Current.Get<ITaskModuleManager>().StartTask(
                nameof(ForumDeleteTask),
                () => new ForumDeleteTask { Data = boardId, ForumId = forumId, ForumNewId = -1 }))
        {
            return true;
        }

        failureMessage =
            $"You can't delete forum while blocking {BlockingTaskNames.ToDelimitedString(",")} tasks are running.";
        return false;
    }

    /// <summary>
    /// Starts the task that moves the topics of a forum to another forum and deletes the forum.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="forumOldId">
    /// The id of the forum to delete.
    /// </param>
    /// <param name="forumNewId">
    /// The id of the forum the topics are moved to.
    /// </param>
    /// <param name="failureMessage">
    /// The failure message - is empty if task is launched successfully.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task was started; <see langword="false"/> if there is no task manager or a blocking task is running.
    /// </returns>
    public static bool Start(int boardId, int forumOldId, int forumNewId, out string failureMessage)
    {
        failureMessage = string.Empty;
        if (BoardContext.Current.Get<ITaskModuleManager>() == null)
        {
            return false;
        }

        // the task is not started while another delete is running (or not yet cleaned up)
        if (!BoardContext.Current.Get<ITaskModuleManager>().AreTasksRunning(BlockingTaskNames)
            && BoardContext.Current.Get<ITaskModuleManager>().StartTask(
                nameof(ForumDeleteTask),
                () => new ForumDeleteTask { Data = boardId, ForumId = forumOldId, ForumNewId = forumNewId }))
        {
            return true;
        }

        failureMessage =
            $"You can't delete forum while blocking {BlockingTaskNames.ToDelimitedString(",")} tasks are running.";
        return false;
    }

    /// <summary>
    /// Deletes the forum, or moves its topics and deletes it; a failure is logged.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
    {
        try
        {
            if (this.ForumNewId.Equals(-1))
            {
                await this.GetRepository<Forum>().DeleteAsync(this.ForumId);
                this.Logger.Info($"Forum (ID: {this.ForumId}) Delete Task Complete.");
            }
            else
            {
                await this.GetRepository<Forum>().MoveAsync(this.ForumId, this.ForumNewId);

                this.Logger.Info(
                    $"Forum (ID: {this.ForumId}) Delete Task Complete, and Topics has been moved to Forum (ID: {this.ForumNewId})");
            }
        }
        catch (Exception x)
        {
            this.Logger.Error(x, $"Error In (ID: {this.ForumId}) Delete Task");
        }
    }
}