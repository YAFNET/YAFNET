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

namespace YAF.Core.Tasks;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
///     The base class of the task managers: keeps the background tasks of the application by their names.
/// </summary>
public abstract class BaseTaskModuleManager : ITaskModuleManager
{
    /// <summary>
    /// The tasks of the application by their names.
    /// </summary>
    protected readonly ConcurrentDictionary<string, IBackgroundTask> TaskManager = new();

    /// <summary>
    ///     Gets the number of tasks in the task manager.
    /// </summary>
    public virtual int TaskCount => TaskManager.Count;

    /// <summary>
    ///     Gets the names of all tasks in the task manager (they may not be running).
    /// </summary>
    /// <returns>The names of the tasks.</returns>
    public virtual IList<string> GetTaskManagerInstances()
    {
        return [.. TaskManager.Keys];
    }

    /// <summary>
    ///     Gets a copy of the tasks by their names.
    /// </summary>
    public virtual IDictionary<string, IBackgroundTask> TaskManagerSnapshot => TaskManager.ToDictionary(k => k.Key, v => v.Value);

    /// <summary>
    /// Checks if one of the tasks is running.
    /// </summary>
    /// <param name="instanceName">
    /// The names of the tasks.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if at least one of the tasks is running.
    /// </returns>
    public virtual bool AreTasksRunning(string[] instanceName)
    {
        var isRunning = false;

        foreach (var s in instanceName)
        {
            isRunning = this.TryGetTask(s, out var task) && task.IsRunning;
            if (isRunning)
            {
                break;
            }
        }

        return isRunning;
    }

    /// <summary>
    ///     Checks if a task is running.
    /// </summary>
    /// <param name="instanceName">
    /// The name of the task.
    /// </param>
    /// <returns>
    ///     <see langword="true"/> if the task exists and is running.
    /// </returns>
    public virtual bool IsTaskRunning(string instanceName)
    {
        return this.TryGetTask(instanceName, out var task) && task.IsRunning;
    }

    /// <summary>
    /// Starts a task that is not running yet.
    /// </summary>
    /// <param name="instanceName">
    /// Unique name of this task
    /// </param>
    /// <param name="startTask">
    /// Creates the task to run
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task was started.
    /// </returns>
    public abstract bool StartTask(string instanceName, Func<IBackgroundTask> startTask);

    /// <summary>
    /// Stops all tasks and waits for the runs in progress. No task can be started after it.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the runs are no longer awaited.</param>
    /// <returns>A task that completes when no run is in progress or the waiting was canceled.</returns>
    public abstract Task StopAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Checks if a task exists in the task manager. It may not be running.
    /// </summary>
    /// <param name="instanceName">
    /// The name of the task.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task exists.
    /// </returns>
    public virtual bool TaskExists(string instanceName)
    {
        return TaskManager.ContainsKey(instanceName);
    }

    /// <summary>
    /// Tries to get a task by its name.
    /// </summary>
    /// <param name="instanceName">
    /// The name of the task.
    /// </param>
    /// <param name="task">
    /// The task, <see langword="null"/> if it does not exist.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task exists.
    /// </returns>
    public virtual bool TryGetTask(string instanceName, out IBackgroundTask task)
    {
        return TaskManager.TryGetValue(instanceName, out task);
    }

    /// <summary>
    /// Removes a task from the task manager (the task is not stopped or disposed).
    /// </summary>
    /// <param name="instanceName">
    /// The name of the task.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task was removed.
    /// </returns>
    public virtual bool TryRemoveTask(string instanceName)
    {
        return TaskManager.TryRemove(instanceName, out _);
    }

    /// <summary>
    /// Removes a task from the task manager, unless another task has replaced it (the task is not stopped or disposed).
    /// </summary>
    /// <param name="instanceName">
    /// The name of the task.
    /// </param>
    /// <param name="task">
    /// The task to remove.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task was removed.
    /// </returns>
    public virtual bool TryRemoveTask(string instanceName, IBackgroundTask task)
    {
        return TaskManager.TryRemove(new KeyValuePair<string, IBackgroundTask>(instanceName, task));
    }
}