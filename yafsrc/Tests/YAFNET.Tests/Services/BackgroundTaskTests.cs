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

namespace YAF.Tests.Services;

using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging.Abstractions;

using YAF.Core.Events;
using YAF.Core.Tasks;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;

/// <summary>
/// The background task base classes (start delay / run period, run once, errors, dispose) and the
/// <see cref="AppInitTaskManager"/> that starts and tracks them.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BackgroundTaskTests
{
    private TestBoardContext board;

    private readonly List<IBackgroundTask> started = [];

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext();
    }

    [TearDown]
    public void TearDown()
    {
        this.started.ForEach(t => t.Dispose());
        this.started.Clear();

        this.board?.Dispose();
    }

    [Test]
    [Description("An intermittent task waits the start delay (ms) before the first run and then runs every period (ms)")]
    public async Task Start_Delay_And_Period_Test()
    {
        var task = this.Start(new CountingTask { StartDelayMs = 300, RunPeriodMs = 20 });

        task.IsRunning.Should().BeTrue();
        task.Runs.Should().Be(0, "the first run waits for the start delay");

        await WaitUntil(() => task.Runs >= 3);

        task.Started.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(10));
    }

    [Test]
    [Description("Starting a running task again does nothing")]
    public async Task Run_Twice_Test()
    {
        var task = this.Start(new CountingTask { StartDelayMs = 0, RunPeriodMs = 1000 });
        task.Run();

        await WaitUntil(() => task.Runs >= 1);
        await Task.Delay(200);

        task.Runs.Should().Be(1, "only one loop runs");
    }

    [Test]
    [Description("Without a period the task runs once and is then finished")]
    public async Task Run_Once_Test()
    {
        var task = this.Start(new CountingTask { StartDelayMs = 0, RunPeriodMs = Timeout.Infinite });

        await WaitUntil(() => !task.IsRunning);
        await Task.Delay(100);

        task.Runs.Should().Be(1);
    }

    [Test]
    [Description("A failing run is logged and the task keeps running")]
    public async Task Failing_Run_Test()
    {
        var task = this.Start(new CountingTask { StartDelayMs = 0, RunPeriodMs = 10, FailFirstRuns = 2 });

        await WaitUntil(() => task.Runs >= 4);

        task.IsRunning.Should().BeTrue();
    }

    [Test]
    [Description("Every run of a task is a trace of its own (OpenTelemetry), a failed run is marked as an error")]
    public async Task Every_Run_Is_A_Trace_Test()
    {
        var activities = new System.Collections.Concurrent.ConcurrentQueue<Activity>();

        using var listener = new ActivityListener();
        listener.ShouldListenTo = source => source.Name == YAF.Core.Logger.ForumTelemetry.Name;
        listener.Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded;
        listener.ActivityStopped = activities.Enqueue;
        ActivitySource.AddActivityListener(listener);

        using (new Activity("request").Start())
        {
            var task = this.Start(new CountingTask { StartDelayMs = 0, RunPeriodMs = 10, FailFirstRuns = 1 });

            await WaitUntil(() => task.Runs >= 2 && activities.Count >= 2);
        }

        var runs = activities.Where(a => a.DisplayName == "Task test-counting").Take(2).ToList();

        runs.Select(a => a.Status).Should().Equal(ActivityStatusCode.Error, ActivityStatusCode.Unset);
        runs.Should().OnlyContain(a => a.Parent == null, "a run is no part of the request that started the task");
        runs.Should().OnlyContain(a => (string)a.GetTagItem("yaf.task") == "test-counting");
        runs[0].Events.Should().Contain(e => e.Name == "exception");
    }

    [Test]
    [Description("A disposed task stops running")]
    public async Task Dispose_Stops_Task_Test()
    {
        var task = this.Start(new CountingTask { StartDelayMs = 0, RunPeriodMs = 10 });
        await WaitUntil(() => task.Runs >= 2);

        task.Dispose();
        task.IsRunning.Should().BeFalse();

        await Task.Delay(100);
        var runs = task.Runs;
        await Task.Delay(200);

        task.Runs.Should().Be(runs);
    }

    [Test]
    [Description("A long task runs once in the background and is only finished when its work is done")]
    public async Task Long_Task_Test()
    {
        var release = new TaskCompletionSource();
        var task = this.Start(new LongTask(release.Task));

        task.IsRunning.Should().BeTrue();
        await Task.Delay(100);
        task.IsRunning.Should().BeTrue("the work is still running");

        release.SetResult();

        await WaitUntil(() => !task.IsRunning);
        task.Runs.Should().Be(1);
    }

    [TestCase(false)]
    [TestCase(true)]
    [Description("The run that is in progress when a task is disposed can be awaited (its database is deleted after it in the upgrade tests)")]
    public async Task Wait_For_Current_Run_Of_Disposed_Task_Test(bool isLongTask)
    {
        var release = new TaskCompletionSource();

        IntermittentBackgroundTask task = isLongTask
                                              ? new LongTask(release.Task)
                                              : new WaitingTask(release.Task) { StartDelayMs = 0, RunPeriodMs = 10 };

        task.WaitForCurrentRunAsync().IsCompleted.Should().BeTrue("the task was not started");

        this.Start(task);

        await WaitUntil(() => !task.WaitForCurrentRunAsync().IsCompleted);

        task.Dispose();

        var run = task.WaitForCurrentRunAsync();

        await Task.Delay(100);
        run.IsCompleted.Should().BeFalse("the work is still running");

        release.SetResult();

        await run.WaitAsync(TimeSpan.FromSeconds(10));

        await Task.Delay(100);
        task.WaitForCurrentRunAsync().Should().BeSameAs(run, "a disposed task does not run again");
    }

    [Test]
    [Description("Waiting for the run of a disposed task that waits for its start or its next run does not wait for the delay")]
    public async Task Wait_For_Current_Run_Without_Run_Test()
    {
        var waiting = this.Start(new CountingTask { StartDelayMs = 60000, RunPeriodMs = 60000 });
        var between = this.Start(new CountingTask { StartDelayMs = 0, RunPeriodMs = 60000, FailFirstRuns = 1 });

        await WaitUntil(() => between.Runs == 1);

        waiting.Dispose();
        between.Dispose();

        await Task.WhenAll(waiting.WaitForCurrentRunAsync(), between.WaitForCurrentRunAsync()).WaitAsync(TimeSpan.FromSeconds(10));

        waiting.Runs.Should().Be(0);
    }

    [Test]
    [Description("A long task waits the start delay before it runs (e.g. the search index update 30 seconds after the first request)")]
    public async Task Long_Task_Start_Delay_Test()
    {
        var task = this.Start(new LongTask(Task.CompletedTask) { StartDelayMs = 300 });

        await Task.Delay(100);
        task.Runs.Should().Be(0, "the start delay has not passed");
        task.IsRunning.Should().BeTrue("the task is waiting for its run");

        await WaitUntil(() => !task.IsRunning);
        task.Runs.Should().Be(1);
    }

    [Test]
    [Description("A long task that is disposed while it waits for its start does not run (it ran with the application and the database that were started after it)")]
    public async Task Long_Task_Disposed_Before_Start_Test()
    {
        var task = this.Start(new LongTask(Task.CompletedTask) { StartDelayMs = 200 });

        task.Dispose();

        await Task.Delay(600);

        task.Runs.Should().Be(0);
        task.IsRunning.Should().BeFalse();
    }

    [Test]
    [Description("The task manager starts every name only once, the clean up task removes the finished tasks")]
    public async Task Task_Manager_Test()
    {
        var manager = this.NewManager();

        manager.StartTask(nameof(CleanUpTask), () => new CleanUpTask { TaskManager = manager }).Should().BeTrue();

        var release = new TaskCompletionSource();
        manager.StartTask("test-long", () => new LongTask(release.Task)).Should().BeTrue();
        manager.StartTask("test-long", () => new LongTask(release.Task)).Should().BeFalse("the task exists already");

        manager.TaskExists("test-long").Should().BeTrue();
        manager.IsTaskRunning("test-long").Should().BeTrue();
        manager.AreTasksRunning(["test-unknown", "test-long"]).Should().BeTrue();
        manager.AreTasksRunning(["test-unknown"]).Should().BeFalse();
        manager.GetTaskManagerInstances().Should().Contain("test-long");
        manager.TaskManagerSnapshot.Should().ContainKey("test-long");
        manager.TaskCount.Should().BeGreaterThanOrEqualTo(2);

        // the clean up task removes finished tasks
        release.SetResult();
        await WaitUntil(() => !manager.TaskExists("test-long"));

        manager.TryRemoveTask("test-unknown").Should().BeFalse();
        FluentActions.Invoking(() => manager.StartTask(null, () => new CountingTask())).Should().Throw<ArgumentNullException>();

        await manager.StopAsync(CancellationToken.None);
    }

    [Test]
    [Description("A finished task that is not cleaned up yet does not block a new one with the same name, and only the finished one is removed by the clean up")]
    public async Task Finished_Task_Is_Replaced_Test()
    {
        var manager = this.NewManager();
        var release = new TaskCompletionSource();

        var first = new LongTask(Task.CompletedTask);
        var second = new LongTask(release.Task);

        manager.StartTask("test-long", () => first).Should().BeTrue();
        await WaitUntil(() => !first.IsRunning);

        manager.TaskExists("test-long").Should().BeTrue("no clean up task runs");
        manager.StartTask("test-long", () => second).Should().BeTrue("the first task is finished");

        manager.TryRemoveTask("test-long", first).Should().BeFalse("it was replaced");
        manager.TryGetTask("test-long", out var current).Should().BeTrue();
        current.Should().BeSameAs(second);
        manager.StartTask("test-long", () => new LongTask(release.Task)).Should().BeFalse("the second task is running");

        release.SetResult();
        await WaitUntil(() => !second.IsRunning);
        second.Runs.Should().Be(1);

        manager.TryRemoveTask("test-long", second).Should().BeTrue();
        manager.TaskCount.Should().Be(0);
    }

    [Test]
    [Description("When the application stops the task manager waits for the runs in progress and starts no more tasks")]
    public async Task Stop_Waits_For_Runs_Test()
    {
        var manager = this.NewManager();
        var release = new TaskCompletionSource();
        var working = new LongTask(release.Task) { StartDelayMs = 0 };
        var waiting = new CountingTask { StartDelayMs = 60000, RunPeriodMs = 60000 };

        manager.StartTask("test-working", () => working).Should().BeTrue();
        manager.StartTask("test-waiting", () => waiting).Should().BeTrue();

        await WaitUntil(() => !working.WaitForCurrentRunAsync().IsCompleted);

        var stop = manager.StopAsync(CancellationToken.None);

        await Task.Delay(100);
        stop.IsCompleted.Should().BeFalse("a run is in progress");

        release.SetResult();
        await stop.WaitAsync(TimeSpan.FromSeconds(10));

        working.Runs.Should().Be(1);
        waiting.Runs.Should().Be(0);
        manager.TaskCount.Should().Be(0);
        manager.StartTask("test-after", () => new CountingTask()).Should().BeFalse("the application stops");
    }

    [Test]
    [Description("The task manager does not wait longer for a run than the shutdown timeout of the application")]
    public async Task Stop_Timeout_Test()
    {
        var manager = this.NewManager();
        var release = new TaskCompletionSource();
        var working = new LongTask(release.Task) { StartDelayMs = 0 };

        manager.StartTask("test-working", () => working);

        await WaitUntil(() => !working.WaitForCurrentRunAsync().IsCompleted);

        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await manager.StopAsync(timeout.Token).WaitAsync(TimeSpan.FromSeconds(10));

        working.WaitForCurrentRunAsync().IsCompleted.Should().BeFalse();
        release.SetResult();
    }

    [Test]
    [Description("All tasks of the forum are started once, the backup only when it is turned on")]
    public async Task Forum_Tasks_Test()
    {
        var manager = this.NewManager();
        var tasks = new ForumTasks();

        tasks.Start(manager);

        var count = manager.TaskCount;

        manager.GetTaskManagerInstances().Should().Contain(
                [nameof(MailSendTask), nameof(DigestSendTask), nameof(UpdateSearchIndexTask), nameof(ScheduledTopicsTask)])
            .And.NotContain(nameof(DatabaseBackupTask));

        this.board.BoardSettings.DatabaseBackupEnabled = true;
        tasks.Start(manager);

        manager.TaskExists(nameof(DatabaseBackupTask)).Should().BeTrue();
        manager.TaskCount.Should().Be(count + 1);

        await manager.StopAsync(CancellationToken.None);
    }

    private AppInitTaskManager NewManager()
    {
        return new AppInitTaskManager(NullLogger<AppInitTaskManager>.Instance, this.board.Resolve<IInjectServices>());
    }

    [Test]
    [Description("A task started by a request does not get the execution context of the request (the HttpContext of IHttpContextAccessor is an AsyncLocal), it could use the BoardContext of the request concurrently")]
    public async Task No_Execution_Context_Of_Caller_Test()
    {
        Caller.Value = "request";

        var intermittent = this.Start(new ContextTask { StartDelayMs = 0, RunPeriodMs = Timeout.Infinite });
        var longTask = this.Start(new LongContextTask());

        Caller.Value = null;

        await WaitUntil(() => intermittent.Seen != ContextTask.NotRun && longTask.Seen != ContextTask.NotRun);

        intermittent.Seen.Should().BeNull();
        longTask.Seen.Should().BeNull();
    }

    private T Start<T>(T task)
        where T : IBackgroundTask
    {
        this.started.Add(task);
        task.Run();

        return task;
    }

    private async static Task WaitUntil(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();

        while (!condition())
        {
            if (watch.Elapsed > TimeSpan.FromSeconds(10))
            {
                Assert.Fail("The condition was not met in time.");
            }

            await Task.Delay(10);
        }
    }

    private readonly static AsyncLocal<string> Caller = new();

    private class ContextTask : IntermittentBackgroundTask
    {
        public const string NotRun = "not run";

        public string Seen { get; private set; } = NotRun;

        public override string TaskName => "test-context";

        public override Task RunOnceAsync()
        {
            this.Seen = Caller.Value;

            return Task.CompletedTask;
        }
    }

    private class LongContextTask : LongBackgroundTask
    {
        public string Seen { get; private set; } = ContextTask.NotRun;

        public override Task RunOnceAsync()
        {
            this.Seen = Caller.Value;

            return Task.CompletedTask;
        }
    }

    private class CountingTask : IntermittentBackgroundTask
    {
        private int runs;

        public int FailFirstRuns { get; set; }

        public int Runs => Volatile.Read(ref this.runs);

        public override string TaskName => "test-counting";

        public override Task RunOnceAsync()
        {
            var run = Interlocked.Increment(ref this.runs);

            if (run <= this.FailFirstRuns)
            {
                throw new InvalidOperationException("failing run");
            }

            return Task.CompletedTask;
        }
    }

    private class WaitingTask(Task work) : IntermittentBackgroundTask
    {
        public override Task RunOnceAsync()
        {
            return work;
        }
    }

    private class LongTask(Task work) : LongBackgroundTask
    {
        public int Runs { get; private set; }

        public async override Task RunOnceAsync()
        {
            await work;
            this.Runs++;
        }
    }
}
