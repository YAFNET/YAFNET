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
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Models;

/// <summary>
/// Starts the background tasks of the forum (all <see cref="IStartTasks"/>) with the application, without waiting for
/// a visitor, as soon as the forum is installed and its database has the current version. When the application stops,
/// the tasks are stopped and the runs in progress are finished.
/// </summary>
public class BackgroundTaskService : BackgroundService, IHaveServiceLocator
{
    /// <summary>
    /// The time between the checks whether the forum is installed and its database has the current version.
    /// </summary>
    private readonly static TimeSpan ReadyCheckPeriod = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The time between the calls of the <see cref="IStartTasks"/>: a task that exists already is not started again,
    /// only one that has finished or was turned on in the meantime.
    /// </summary>
    private readonly static TimeSpan StartPeriod = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The longest time to wait for the search index changes of the last runs when the application stops.
    /// </summary>
    private readonly static TimeSpan SearchIndexTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The task manager.
    /// </summary>
    private readonly ITaskModuleManager taskManager;

    /// <summary>
    /// The lifetime of the application.
    /// </summary>
    private readonly IHostApplicationLifetime lifetime;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<BackgroundTaskService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BackgroundTaskService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator of the application.</param>
    /// <param name="taskManager">The task manager.</param>
    /// <param name="lifetime">The lifetime of the application.</param>
    /// <param name="logger">The logger.</param>
    public BackgroundTaskService(
        IServiceLocator serviceLocator,
        ITaskModuleManager taskManager,
        IHostApplicationLifetime lifetime,
        ILogger<BackgroundTaskService> logger)
    {
        this.ServiceLocator = serviceLocator;
        this.taskManager = taskManager;
        this.lifetime = lifetime;
        this.logger = logger;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Calls every <see cref="IStartTasks"/>, one that fails is logged and skipped.
    /// </summary>
    public void StartTasks()
    {
        foreach (var instance in this.Get<IEnumerable<IStartTasks>>())
        {
            try
            {
                instance.Start(this.taskManager);
            }
            catch (Exception ex)
            {
                this.logger.AppInitTaskFailed(ex, instance.GetType().Name);
            }
        }
    }

    /// <summary>
    /// Stops the service, then the tasks: waits for the runs in progress and their search index changes, at most
    /// until the shutdown timeout of the application.
    /// </summary>
    /// <param name="cancellationToken">Canceled when the application no longer waits.</param>
    /// <returns>A task that completes when the tasks are stopped.</returns>
    public async override Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        await this.taskManager.StopAsync(cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            Search.WaitForPendingWrites(SearchIndexTimeout);
        }
    }

    /// <summary>
    /// Waits until the application has started and the forum is ready, then starts the tasks and checks them every minute.
    /// </summary>
    /// <param name="stoppingToken">Canceled when the application stops.</param>
    /// <returns>A task that completes when the application stops.</returns>
    protected async override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // the pipeline of the application (it sets the container and the configuration of the forum) is ready then
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var registration = this.lifetime.ApplicationStarted.Register(() => started.TrySetResult());

        await started.Task.WaitAsync(stoppingToken);

        var isReady = false;

        while (!stoppingToken.IsCancellationRequested)
        {
            // an exception that leaves this method would stop the whole application
            try
            {
                isReady = isReady || this.IsForumReady();

                if (isReady)
                {
                    this.StartTasks();
                }
            }
            catch (Exception ex)
            {
                this.logger.AppInitTaskFailed(ex, nameof(BackgroundTaskService));
            }

            await Task.Delay(isReady ? StartPeriod : ReadyCheckPeriod, stoppingToken);
        }
    }

    /// <summary>
    /// Checks if the tasks can use the database: the forum is installed and the database has the version of this
    /// application. The first request installs the forum or upgrades the database
    /// (<see cref="YAF.Core.Middleware.InitializeDb"/>).
    /// </summary>
    /// <returns><see langword="true"/> if the tasks can be started.</returns>
    private bool IsForumReady()
    {
        if (GlobalContainer.AutoFacContainer is null
            || this.Get<IConfiguration>().GetConnectionString("DefaultConnection") is null
            || this.Get<IDataCache>().Get("Install") != null
            || !this.Get<IDbAccess>().TestConnection(out _))
        {
            return false;
        }

        var registry = this.GetRepository<Registry>();

        if (!registry.TableExists())
        {
            return false;
        }

        // not the cached version: it would be the one from before an upgrade that is running now
        var version = registry.GetSingle(r => r.Name == "version")?.Value;

        return int.TryParse(version, CultureInfo.InvariantCulture, out var databaseVersion)
               && databaseVersion == this.Get<BoardInfo>().AppVersion
               && this.Get<InstallService>().IsForumInstalled;
    }
}
