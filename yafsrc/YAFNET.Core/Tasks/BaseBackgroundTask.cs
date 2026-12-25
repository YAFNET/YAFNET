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

using System.Threading;

namespace YAF.Core.Tasks;

using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using YAF.Types.Attributes;

/// <summary>
/// The base class of the background tasks: the name, the board and the running state of a task.
/// </summary>
public abstract class BaseBackgroundTask : IBackgroundTask, IHaveServiceLocator
{
    /// <summary>
    /// The id of the board the task runs for (the board of the current context when the task is created).
    /// </summary>
    protected int BoardId = BoardContext.Current.Get<ControlSettings>().BoardID;

    /// <summary>
    /// The value of <see cref="IsRunning"/>.
    /// </summary>
    protected bool isRunning;

    /// <summary>
    /// The lock that guards the running state.
    /// </summary>
    protected readonly Lock LockObject = new ();

    /// <summary>
    /// The time (UTC) the task was last started.
    /// </summary>
    protected DateTime started;

    /// <summary>
    /// Gets or sets the ServiceLocator.
    /// </summary>
    [Inject]
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets or sets the logger.
    /// </summary>
    [Inject]
    public ILogger<BaseBackgroundTask> Logger { get; set; }

    /// <summary>
    /// Gets or sets the clock of the task, e.g. to decide whether its work is due (the system clock, tests set their own).
    /// </summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>
    /// Gets or sets the name of the task.
    /// </summary>
    /// <value>
    /// The name of the task.
    /// </value>
    public virtual string TaskName { get; set; }

    /// <summary>
    /// Gets or sets the task description.
    /// </summary>
    /// <value>
    /// The task description.
    /// </value>
    public virtual string TaskDescription { get; set; }

    /// <summary>
    /// Gets or sets the data of the task: the board id.
    /// </summary>
    public virtual object Data
    {
        get => this.BoardId;

        set => this.BoardId = (int)value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the task is running. Setting it to <see langword="true"/> sets
    /// <see cref="Started"/>.
    /// </summary>
    public virtual bool IsRunning
    {
        get
        {
            lock (this.LockObject)
            {
                return this.isRunning;
            }
        }

        protected set
        {
            lock (this.LockObject)
            {
                if (!this.isRunning && value)
                {
                    this.started = this.TimeProvider.GetUtcNow().UtcDateTime;
                }

                this.isRunning = value;
            }
        }
    }

    /// <summary>
    /// Gets the time (UTC) the task was last started.
    /// </summary>
    public virtual DateTime Started => this.started;

    /// <summary>
    /// Runs the task once (<see cref="RunOnceAsync"/> is not awaited).
    /// </summary>
    public virtual void Run()
    {
        this.IsRunning = true;

        this.RunOnceAsync();

        this.IsRunning = false;
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Stops the task: it is no longer running.
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        this.IsRunning = false;
    }

    /// <summary>
    /// Does the work of the task once.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public abstract Task RunOnceAsync();
}