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

namespace YAF.Core.Logger;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

using EventLog = YAF.Types.Models.EventLog;

/// <summary>
/// Writes the event log entries in the background: the logger only queues an entry, the request does not wait for the
/// database. The entries are written in the order they were queued, up to <see cref="BatchSize"/> at once.
/// </summary>
/// <remarks>
/// The queue holds up to <see cref="Capacity"/> entries: when the database is too slow or not reachable (e.g. many
/// errors in a short time) the newer entries are dropped (<see cref="Dropped"/>) instead of using up the memory. An
/// entry that can't be written (e.g. without the database) is only written by the other loggers.
/// </remarks>
public sealed class EventLogWriter : IDisposable
{
    /// <summary>
    /// The most entries in the queue.
    /// </summary>
    public const int Capacity = 10000;

    /// <summary>
    /// The most entries that are written at once.
    /// </summary>
    public const int BatchSize = 100;

    /// <summary>
    /// How long the dispose (the stop of the application) waits for the queued entries.
    /// </summary>
    public static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The queue (TryWrite of a full queue returns false and does not wait, with DropWrite it would return true).
    /// </summary>
    private readonly Channel<EventLog> channel = Channel.CreateBounded<EventLog>(
        new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });

    /// <summary>
    /// Writes a batch of entries into the database.
    /// </summary>
    private readonly Action<IReadOnlyList<EventLog>> writeBatch;

    /// <summary>
    /// The lock of the start of the writer.
    /// </summary>
    private readonly Lock startLock = new();

    /// <summary>
    /// The task that writes the queued entries, started with the first entry.
    /// </summary>
    private Task worker;

    /// <summary>
    /// The entries that are queued or being written.
    /// </summary>
    private int pending;

    /// <summary>
    /// The entries that were dropped or could not be written.
    /// </summary>
    private long dropped;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventLogWriter"/> class.
    /// </summary>
    /// <param name="writeBatch">Writes a batch of entries into the database (in the background).</param>
    public EventLogWriter(Action<IReadOnlyList<EventLog>> writeBatch)
    {
        this.writeBatch = writeBatch;
    }

    /// <summary>
    /// Gets the number of the entries that were dropped (the queue was full) or could not be written.
    /// </summary>
    public long Dropped => Interlocked.Read(ref this.dropped);

    /// <summary>
    /// Gets the number of the entries that are queued or being written.
    /// </summary>
    public int Pending => Volatile.Read(ref this.pending);

    /// <summary>
    /// Queues an entry; it is dropped when the queue is full or the writer was disposed.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns><see langword="true"/> if the entry was queued.</returns>
    public bool Enqueue(EventLog entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        Interlocked.Increment(ref this.pending);

        if (!this.channel.Writer.TryWrite(entry))
        {
            Interlocked.Decrement(ref this.pending);
            Interlocked.Increment(ref this.dropped);
            ForumTelemetry.EventLogEntryDropped();

            return false;
        }

        this.EnsureStarted();

        return true;
    }

    /// <summary>
    /// Waits until the queued entries are written (e.g. a test that reads the event log).
    /// </summary>
    /// <param name="timeout">The longest time to wait.</param>
    /// <returns><see langword="true"/> if all entries are written.</returns>
    public bool Flush(TimeSpan timeout)
    {
        var watch = Stopwatch.StartNew();

        while (this.Pending > 0)
        {
            if (watch.Elapsed > timeout)
            {
                return false;
            }

            Thread.Sleep(1);
        }

        return true;
    }

    /// <summary>
    /// Stops the writer: the queued entries are written (at most for <see cref="StopTimeout"/>), new entries are dropped.
    /// </summary>
    public void Dispose()
    {
        this.channel.Writer.TryComplete();

        Task running;

        lock (this.startLock)
        {
            running = this.worker;
        }

        running?.Wait(StopTimeout);
    }

    /// <summary>
    /// Starts the task that writes the entries, if it is not running.
    /// </summary>
    private void EnsureStarted()
    {
        if (Volatile.Read(ref this.worker) is not null)
        {
            return;
        }

        lock (this.startLock)
        {
            if (this.worker is not null)
            {
                return;
            }

            // the task must not keep the context of the request that wrote the first entry (its HttpContext and
            // services end with the request)
            using (ExecutionContext.SuppressFlow())
            {
                this.worker = Task.Run(this.WriteQueuedEntriesAsync);
            }
        }
    }

    /// <summary>
    /// Writes the queued entries until the writer is disposed.
    /// </summary>
    /// <returns>A task that completes when the writer is disposed.</returns>
    private async Task WriteQueuedEntriesAsync()
    {
        var reader = this.channel.Reader;
        var batch = new List<EventLog>(BatchSize);

        while (await reader.WaitToReadAsync().ConfigureAwait(false))
        {
            while (batch.Count < BatchSize && reader.TryRead(out var entry))
            {
                batch.Add(entry);
            }

            try
            {
                this.writeBatch(batch);
            }
            catch (Exception ex)
            {
                // without the database the entries are lost, the other loggers wrote them
                Interlocked.Add(ref this.dropped, batch.Count);
                Debug.WriteLine($"{batch.Count} event log entries could not be written: {ex.Message}", nameof(EventLogWriter));
            }
            finally
            {
                Interlocked.Add(ref this.pending, -batch.Count);
                batch.Clear();
            }
        }
    }
}
