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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.Services;

using System.Collections.Concurrent;
using System.Threading;

using YAF.Core.Logger;
using YAF.Types.Models;

/// <summary>
/// <see cref="EventLogWriter"/> writes the event log entries in the background.
/// </summary>
[TestFixture]
public class EventLogWriterTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Test]
    [Description("The entries are written in the order they were queued, in batches of at most BatchSize")]
    public void Order_And_Batches_Test()
    {
        var batches = new ConcurrentQueue<List<string>>();
        using var gate = new ManualResetEventSlim();

        using var writer = new EventLogWriter(
            batch =>
                {
                    // the first batch waits: the other entries are queued meanwhile
                    gate.Wait(Timeout);
                    batches.Enqueue([.. batch.Select(e => e.Source)]);
                });

        for (var i = 0; i < 250; i++)
        {
            writer.Enqueue(new EventLog { Source = i.ToString() }).Should().BeTrue();
        }

        gate.Set();

        writer.Flush(Timeout).Should().BeTrue();

        batches.Should().OnlyContain(b => b.Count <= EventLogWriter.BatchSize);
        batches.SelectMany(b => b).Should().Equal(Enumerable.Range(0, 250).Select(i => i.ToString()));
        writer.Pending.Should().Be(0);
        writer.Dropped.Should().Be(0);
    }

    [Test]
    [Description("Enqueue does not wait for the database")]
    public void Enqueue_Does_Not_Wait_Test()
    {
        using var gate = new ManualResetEventSlim();
        using var writer = new EventLogWriter(_ => gate.Wait(Timeout));

        var watch = System.Diagnostics.Stopwatch.StartNew();

        writer.Enqueue(new EventLog());
        writer.Enqueue(new EventLog());

        watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1));
        writer.Flush(TimeSpan.FromMilliseconds(50)).Should().BeFalse("the database is still writing");

        gate.Set();

        writer.Flush(Timeout).Should().BeTrue();
    }

    [Test]
    [Description("A batch that can't be written is counted as dropped, the next entries are written")]
    public void Failed_Batch_Test()
    {
        var written = new ConcurrentQueue<string>();
        var calls = 0;

        using var writer = new EventLogWriter(
            batch =>
                {
                    if (Interlocked.Increment(ref calls) == 1)
                    {
                        throw new InvalidOperationException("no database");
                    }

                    batch.ForEach(e => written.Enqueue(e.Source));
                });

        writer.Enqueue(new EventLog { Source = "lost" });
        writer.Flush(Timeout).Should().BeTrue();

        writer.Enqueue(new EventLog { Source = "written" });
        writer.Flush(Timeout).Should().BeTrue();

        writer.Dropped.Should().Be(1);
        written.Should().Equal("written");
    }

    [Test]
    [Description("When the queue is full the new entries are dropped instead of using up the memory")]
    public void Full_Queue_Test()
    {
        using var gate = new ManualResetEventSlim();
        using var writer = new EventLogWriter(_ => gate.Wait(Timeout));

        var queued = Enumerable.Range(0, EventLogWriter.Capacity + EventLogWriter.BatchSize + 50)
            .Count(_ => writer.Enqueue(new EventLog()));

        queued.Should().BeLessThan(EventLogWriter.Capacity + EventLogWriter.BatchSize + 50);
        writer.Dropped.Should().BeGreaterThan(0);

        gate.Set();

        writer.Flush(Timeout).Should().BeTrue();
    }

    [Test]
    [Description("Dispose (the stop of the application) writes the queued entries, later entries are dropped")]
    public void Dispose_Writes_Queued_Entries_Test()
    {
        var written = new ConcurrentQueue<string>();
        using var gate = new ManualResetEventSlim();

        var writer = new EventLogWriter(
            batch =>
                {
                    gate.Wait(Timeout);
                    batch.ForEach(e => written.Enqueue(e.Source));
                });

        writer.Enqueue(new EventLog { Source = "a" });
        writer.Enqueue(new EventLog { Source = "b" });

        gate.Set();
        writer.Dispose();

        written.Should().Equal("a", "b");
        writer.Enqueue(new EventLog { Source = "late" }).Should().BeFalse();
        writer.Dropped.Should().Be(1);

        FluentActions.Invoking(writer.Dispose).Should().NotThrow();
    }

    [Test]
    [Description("The writer does not keep the context of the request that wrote the first entry")]
    public void No_Request_Context_Test()
    {
        var context = new AsyncLocal<string> { Value = "request" };
        string seen = "not called";

        using var writer = new EventLogWriter(_ => seen = context.Value);

        writer.Enqueue(new EventLog());
        writer.Flush(Timeout).Should().BeTrue();

        seen.Should().BeNull();
    }
}
