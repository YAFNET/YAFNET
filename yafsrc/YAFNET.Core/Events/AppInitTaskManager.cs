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

namespace YAF.Core.Events;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Core.Tasks;
using YAF.Types.Attributes;

/// <summary>
/// The task manager of the application. The <see cref="BackgroundTaskService"/> starts the tasks of the forum with it
/// and stops them when the application stops.
/// </summary>
[ExportService(ServiceLifetimeScope.Singleton)]
public class AppInitTaskManager : BaseTaskModuleManager, IHaveServiceLocator
{
    /// <summary>
    /// Only one task is started at a time, and none while the application stops.
    /// </summary>
    private readonly Lock startLock = new();

    /// <summary>
    /// The application stops, no task is started anymore.
    /// </summary>
    private bool isStopping;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppInitTaskManager"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="logger">
    /// The logger.
    /// </param>
    public AppInitTaskManager(IServiceLocator serviceLocator, ILogger<AppInitTaskManager> logger)
    {
        this.ServiceLocator = serviceLocator;
        this.Logger = logger;
    }

    /// <summary>
    /// Gets or sets the logger.
    /// </summary>
    public ILogger Logger { get; set; }

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Starts a task that is not running yet: creates it, injects its services and runs it.
    /// </summary>
    /// <param name="instanceName">
    /// Unique name of this task
    /// </param>
    /// <param name="startTask">
    /// Creates the task to run
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task was started; <see langword="false"/> if the application stops or a task
    /// with this name exists already.
    /// </returns>
    public override bool StartTask(string instanceName, Func<IBackgroundTask> startTask)
    {
        ArgumentNullException.ThrowIfNull(instanceName);
        ArgumentNullException.ThrowIfNull(startTask);

        lock (this.startLock)
        {
            if (this.isStopping || this.TaskExists(instanceName))
            {
                return false;
            }

            var task = startTask();

            this.Get<IInjectServices>().Inject(task);

            // added when it runs: the clean up task removes the tasks that are not running
            task.Run();

            return this.TaskManager.TryAdd(instanceName, task);
        }
    }

    /// <summary>
    /// Stops all tasks and waits for the runs in progress; the ones that are not finished in time are logged.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the runs are no longer awaited.</param>
    /// <returns>A task that completes when no run is in progress or the waiting was canceled.</returns>
    public async override Task StopAsync(CancellationToken cancellationToken)
    {
        lock (this.startLock)
        {
            this.isStopping = true;
        }

        var tasks = this.TaskManager.ToArray();

        foreach (var (name, task) in tasks)
        {
            task.Dispose();
            this.TryRemoveTask(name);
        }

        var runs = tasks.Where(t => t.Value is IntermittentBackgroundTask)
            .Select(t => (Name: t.Key, Run: ((IntermittentBackgroundTask)t.Value).WaitForCurrentRunAsync())).ToList();

        try
        {
            await Task.WhenAll(runs.Select(r => r.Run)).WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            this.Logger.TasksNotFinished(string.Join(", ", runs.Where(r => !r.Run.IsCompleted).Select(r => r.Name)));
        }
    }
}
