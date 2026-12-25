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
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

using YAF.Core.Logger;

/// <summary>
/// A background task that runs <see cref="BaseBackgroundTask.RunOnceAsync"/> after a start delay and then again
/// after every run period, until it is disposed.
/// </summary>
public class IntermittentBackgroundTask : BaseBackgroundTask
{
    /// <summary>
    /// The run of the task that was started last, see <see cref="WaitForCurrentRunAsync"/>.
    /// </summary>
    private Task currentRun = Task.CompletedTask;

    /// <summary>
    /// Canceled when the task is disposed.
    /// </summary>
    private readonly CancellationTokenSource stopping = new();

    /// <summary>
    /// Whether the task was disposed.
    /// </summary>
    private bool isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="IntermittentBackgroundTask"/> class.
    /// </summary>
    public IntermittentBackgroundTask()
    {
        this.StoppingToken = this.stopping.Token;
    }

    /// <summary>
    /// Gets the token that is canceled when the task is disposed, e.g. when the application stops. A long run can
    /// check it to end early (also after the dispose).
    /// </summary>
    protected CancellationToken StoppingToken { get; }

    /// <summary>
    /// Gets or sets the delay in milliseconds before the first run.
    /// </summary>
    public long StartDelayMs { get; set; }

    /// <summary>
    /// Gets or sets the time in milliseconds between the runs; zero or less (e.g. <see cref="Timeout.Infinite"/>)
    /// runs the task only once.
    /// </summary>
    public long RunPeriodMs { get; set; }

    /// <summary>
    /// Does nothing; the derived tasks do their work here.
    /// </summary>
    /// <returns>A completed task.</returns>
    public override Task RunOnceAsync()
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Waits until the work the task does at the moment is done (and its error is logged). Disposing a task only
    /// prevents the next run: a run that was already started still uses the database.
    /// </summary>
    /// <returns>A task that is completed when no run is in progress.</returns>
    public Task WaitForCurrentRunAsync()
    {
        lock (this.LockObject)
        {
            return this.currentRun;
        }
    }

    /// <summary>
    /// Starts the task in the background, if it is not running yet.
    /// </summary>
    public override void Run()
    {
        if (this.IsRunning)
        {
            return;
        }

        // we're running this thread now...
        this.IsRunning = true;

        this.ExecuteTask();
    }

    /// <summary>
    /// Starts the loop of the runs on the thread pool: waits the start delay, then runs the task every run period
    /// while it is running. A failed run is logged and does not stop the task.
    /// </summary>
    public virtual void ExecuteTask()
    {
        StartInBackground(async () => {
            // both values are milliseconds: wait before the first run, then between the runs
            if (!await this.DelayAsync(this.StartDelayMs))
            {
                return;
            }

            // a disposed task is no longer running and stops
            while (this.TryBeginRun(out var run))
            {
                // a trace of every run (OpenTelemetry), not a child of the request that started the task
                Activity.Current = null;
                var activity = ForumTelemetry.StartTask(this.TaskName);

                try
                {
                    await this.RunOnceAsync();
                }
                catch (Exception ex)
                {
                    activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                    activity?.AddException(ex);

                    // a failed run must not stop the task for good
                    this.Logger?.TaskFailed(ex, this.TaskName);
                }
                finally
                {
                    activity?.Stop();
                    run.SetResult();
                }

                // no period (e.g. Timeout.Infinite) means the task runs only once
                if (this.RunPeriodMs <= 0)
                {
                    this.IsRunning = false;
                    return;
                }

                if (!await this.DelayAsync(this.RunPeriodMs))
                {
                    return;
                }
            }
        });
    }

    /// <summary>
    /// Waits, until the time is over or the task is disposed.
    /// </summary>
    /// <param name="milliseconds">The time in milliseconds.</param>
    /// <returns><see langword="false"/> if the task was disposed.</returns>
    protected async Task<bool> DelayAsync(long milliseconds)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Max(0, milliseconds)), this.StoppingToken);

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>
    /// Stops the task: it does not run again, a run in progress can end early (<see cref="StoppingToken"/>).
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        lock (this.LockObject)
        {
            if (!disposing || this.isDisposed)
            {
                return;
            }

            this.isDisposed = true;
        }

        this.stopping.Cancel();
        this.stopping.Dispose();
    }

    /// <summary>
    /// Begins a run, if the task was not disposed. Both are checked and set together: after the task was disposed
    /// <see cref="WaitForCurrentRunAsync"/> knows the last run.
    /// </summary>
    /// <param name="run">The run, its result must be set when the work is done.</param>
    /// <returns><see langword="true"/> if the task should run.</returns>
    protected bool TryBeginRun(out TaskCompletionSource run)
    {
        run = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        lock (this.LockObject)
        {
            if (!this.isRunning)
            {
                return false;
            }

            this.currentRun = run.Task;

            return true;
        }
    }

    /// <summary>
    /// Runs the work on the thread pool without the execution context of the caller: a task started by a
    /// request would see the HttpContext of that request (IHttpContextAccessor) and could create or replace
    /// the BoardContext of the request while the page uses it.
    /// </summary>
    /// <param name="work">The work.</param>
    /// <returns>The task of the work.</returns>
    protected static Task StartInBackground(Func<Task> work)
    {
        using (ExecutionContext.SuppressFlow())
        {
            return Task.Run(work);
        }
    }
}