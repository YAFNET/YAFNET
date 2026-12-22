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

namespace YAF.Core.Events;

using System;
using System.Collections.Generic;

using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Types.Attributes;

/// <summary>
/// The task manager of the application: starts the clean up task and all <see cref="IStartTasks"/> modules
/// when the first <see cref="HttpContextInitEvent"/> is raised.
/// </summary>
[ExportService(ServiceLifetimeScope.Singleton)]
public class AppInitTaskManager : BaseTaskModuleManager, IHandleEvent<HttpContextInitEvent>, IHaveServiceLocator
{
    /// <summary>
    ///   The http context of the event that initialized the task manager, tasks only start after it is set.
    /// </summary>
    private HttpContext appInstance;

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
    ///   Gets the order in which the handler runs (handlers with lower values run first).
    /// </summary>
    public int Order => 5;

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Starts a task that is not running yet: creates it, injects its services and runs it.
    /// Nothing is started before the task manager was initialized by the <see cref="HttpContextInitEvent"/>.
    /// </summary>
    /// <param name="instanceName">
    /// Unique name of this task
    /// </param>
    /// <param name="startTask">
    /// Creates the task to run
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the task was started; <see langword="false"/> if the task manager is not
    /// initialized yet or a task with this name exists already.
    /// </returns>
    public override bool StartTask(string instanceName, Func<IBackgroundTask> startTask)
    {
        ArgumentNullException.ThrowIfNull(instanceName);
        ArgumentNullException.ThrowIfNull(startTask);

        if (this.appInstance == null)
        {
            return false;
        }

        // add and start this module...
        if (this.TaskExists(instanceName))
        {
            return false;
        }

        var injectServices = this.Get<IInjectServices>();

        TaskManager.AddOrUpdate(
            instanceName,
            _ =>
                {
                    var task = startTask();
                    injectServices.Inject(task);
                    task.Run();
                    return task;
                },
            (_, task) =>
                {
                    task?.Dispose();

                    var newTask = startTask();
                    injectServices.Inject(newTask);
                    newTask.Run();
                    return newTask;
                });

        return true;
    }

    /// <summary>
    /// Initializes the task manager with the http context of the event, starts the <see cref="CleanUpTask"/>
    /// and calls every <see cref="IStartTasks"/> module (a module that fails is logged and skipped).
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(HttpContextInitEvent @event)
    {
        this.appInstance = @event.HttpContext;

        // create intermittent cleanup task...
        this.StartTask(nameof(CleanUpTask), () => new CleanUpTask { TaskManager = this });

        this.Get<IEnumerable<IStartTasks>>().ForEach(
            instance =>
                {
                    try
                    {
                        instance.Start(this);
                    }
                    catch (Exception ex)
                    {
                        this.Logger.AppInitTaskFailed(ex, instance.GetType().Name);
                    }
                });
    }
}