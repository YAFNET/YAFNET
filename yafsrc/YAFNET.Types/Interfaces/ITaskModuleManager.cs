/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Types.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Manages the background tasks of the application.
/// </summary>
public interface ITaskModuleManager
{
    /// <summary>
    ///   Gets the number of tasks.
    /// </summary>
    int TaskCount { get; }

    /// <summary>
    ///   Gets the names of all tasks (running or not).
    /// </summary>
    /// <returns>The names of the tasks.</returns>
    IList<string> GetTaskManagerInstances();

    /// <summary>
    ///   Gets a copy of the tasks by name.
    /// </summary>
    IDictionary<string, IBackgroundTask> TaskManagerSnapshot { get; }

    /// <summary>
    /// Checks if a task is running.
    /// </summary>
    /// <param name="instanceName">
    /// The name of the task.
    /// </param>
    /// <returns>
    /// <c>true</c> if the task exists and is running.
    /// </returns>
    bool IsTaskRunning(string instanceName);

    /// <summary>
    /// Checks if any of the tasks is running.
    /// </summary>
    /// <param name="instanceName">
    /// The names of the tasks.
    /// </param>
    /// <returns>
    /// <c>true</c> if at least one of the tasks is running.
    /// </returns>
    bool AreTasksRunning(string[] instanceName);

    /// <summary>
    /// Starts a task, if no task with the name is running yet (a finished one is replaced).
    /// </summary>
    /// <param name="instanceName">
    /// Unique name of this task
    /// </param>
    /// <param name="startTask">
    /// The function that creates the task.
    /// </param>
    /// <returns>
    /// <c>true</c> if the task was started; <c>false</c> if a task with the name is running or the application stops.
    /// </returns>
    bool StartTask(string instanceName, Func<IBackgroundTask> startTask);

    /// <summary>
    /// Stops all tasks and waits for the runs in progress (when the application stops). No task can be started after it.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the runs are no longer awaited.</param>
    /// <returns>A task that completes when no run is in progress or the waiting was canceled.</returns>
    Task StopAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Tries to get a task.
    /// </summary>
    /// <param name="instanceName">Name of the instance.</param>
    /// <param name="task">Returns the task, or <c>null</c> if there is no task with the name.</param>
    /// <returns><c>true</c> if the task exists.</returns>
    bool TryGetTask(string instanceName, out IBackgroundTask task);

    /// <summary>
    /// Removes a task from the list (does not stop it).
    /// </summary>
    /// <param name="instanceName">
    /// The instance name.
    /// </param>
    /// <returns>
    /// <c>true</c> if the task was removed.
    /// </returns>
    bool TryRemoveTask(string instanceName);

    /// <summary>
    /// Removes a task from the list, unless another task has replaced it (does not stop it).
    /// </summary>
    /// <param name="instanceName">
    /// The instance name.
    /// </param>
    /// <param name="task">
    /// The task to remove.
    /// </param>
    /// <returns>
    /// <c>true</c> if the task was removed.
    /// </returns>
    bool TryRemoveTask(string instanceName, IBackgroundTask task);
}