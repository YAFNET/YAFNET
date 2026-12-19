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

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Lucene.Net.Index;

/// <summary>
/// The changes of a search index, written by one background worker: a request that saves a post only puts the change
/// in the queue, the worker opens the index writer once for all changes that are waiting, commits them and closes
/// the writer again (the write lock of the index is only held while it writes, like before).
/// </summary>
internal sealed class SearchIndexQueue
{
    /// <summary>
    /// Opens a writer of the index.
    /// </summary>
    private readonly Func<IndexWriter> openWriter;

    /// <summary>
    /// The lock of <see cref="pending"/>, <see cref="running"/> and <see cref="lastWrite"/>.
    /// </summary>
    private readonly Lock sync = new();

    /// <summary>
    /// The changes that are not written yet.
    /// </summary>
    private readonly List<Change> pending = [];

    /// <summary>
    /// Whether the worker runs.
    /// </summary>
    private bool running;

    /// <summary>
    /// The task of the last change that was queued.
    /// </summary>
    private Task<bool> lastWrite = Task.FromResult(true);

    /// <summary>
    /// The number of written batches, see <see cref="Commits"/>.
    /// </summary>
    private long commits;

    /// <summary>
    /// Initializes a new instance of the <see cref="SearchIndexQueue"/> class.
    /// </summary>
    /// <param name="openWriter">Opens a writer of the index.</param>
    public SearchIndexQueue(Func<IndexWriter> openWriter)
    {
        this.openWriter = openWriter;
    }

    /// <summary>
    /// Queues a change of the index.
    /// </summary>
    /// <param name="write">Writes the change with the writer (called again with a new writer if it fails).</param>
    /// <param name="failed">Called with the error if the change could not be written or committed.</param>
    /// <returns>A task that completes when the change is committed (<see langword="true"/>) or failed.</returns>
    public Task<bool> Enqueue(Action<IndexWriter> write, Action<Exception> failed)
    {
        var change = new Change(write, failed);

        lock (this.sync)
        {
            this.pending.Add(change);
            this.lastWrite = change.Done.Task;

            if (!this.running)
            {
                this.running = true;

                // the worker doesn't keep the context of the request that started it (e.g. its HttpContext)
                using (ExecutionContext.SuppressFlow())
                {
                    Task.Run(this.WriteAll);
                }
            }
        }

        return change.Done.Task;
    }

    /// <summary>
    /// Gets the number of batches that were written (the shared searchers of the index are refreshed when it
    /// changes); it is incremented before the changes of a batch are completed.
    /// </summary>
    public long Commits => Interlocked.Read(ref this.commits);

    /// <summary>
    /// Gets a task that completes when all changes that are queued now are written.
    /// </summary>
    /// <returns>The task.</returns>
    public Task WhenWritten()
    {
        lock (this.sync)
        {
            return this.lastWrite;
        }
    }

    /// <summary>
    /// Writes the queued changes until the queue is empty.
    /// </summary>
    private void WriteAll()
    {
        while (true)
        {
            List<Change> batch;

            lock (this.sync)
            {
                if (this.pending.Count == 0)
                {
                    this.running = false;
                    return;
                }

                batch = [.. this.pending];
                this.pending.Clear();
            }

            this.Write(batch);
        }
    }

    /// <summary>
    /// Writes and commits the changes with one writer.
    /// </summary>
    /// <param name="batch">The changes.</param>
    private void Write(List<Change> batch)
    {
        IndexWriter writer = null;

        try
        {
            writer = this.openWriter();

            foreach (var change in batch)
            {
                writer = this.Write(writer, change);
            }

            writer.Commit();

            // the searchers find the changes at once, closing the writer may still wait for merges
            Interlocked.Increment(ref this.commits);
        }
        catch (Exception ex)
        {
            // the writer can't be opened (e.g. the folder is not writable) or the changes can't be committed
            foreach (var change in batch)
            {
                change.Fail(ex);
            }
        }
        finally
        {
            Close(writer);
        }

        // also after an error: closing the writer may have committed changes
        Interlocked.Increment(ref this.commits);

        foreach (var change in batch)
        {
            change.Done.TrySetResult(true);
        }
    }

    /// <summary>
    /// Writes a change, a writer that failed (e.g. out of memory) is closed and the change is tried once more with a
    /// new one.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="change">The change.</param>
    /// <returns>The writer for the next changes.</returns>
    private IndexWriter Write(IndexWriter writer, Change change)
    {
        try
        {
            change.Write(writer);

            return writer;
        }
        catch (Exception)
        {
            Close(writer);
        }

        writer = this.openWriter();

        try
        {
            change.Write(writer);
        }
        catch (Exception ex)
        {
            change.Fail(ex);
        }

        return writer;
    }

    /// <summary>
    /// Closes a writer (it commits what is not committed yet), an error is ignored.
    /// </summary>
    /// <param name="writer">The writer.</param>
    private static void Close(IndexWriter writer)
    {
        try
        {
            writer?.Dispose();
        }
        catch (Exception)
        {
            // the changes are reported as failed already, or are committed
        }
    }

    /// <summary>
    /// A change of the index.
    /// </summary>
    /// <param name="Write">Writes the change.</param>
    /// <param name="Failed">Reports an error.</param>
    private sealed record Change(Action<IndexWriter> Write, Action<Exception> Failed)
    {
        /// <summary>
        /// Gets the completion of the change.
        /// </summary>
        public TaskCompletionSource<bool> Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Whether the error of the change is reported (only the worker uses it).
        /// </summary>
        private bool hasFailed;

        /// <summary>
        /// Reports the error of the change once and completes it as failed. The error is reported first: who waits
        /// for the change (e.g. the stop of the application) goes on when it is logged.
        /// </summary>
        /// <param name="exception">The error.</param>
        public void Fail(Exception exception)
        {
            if (this.hasFailed)
            {
                return;
            }

            this.hasFailed = true;

            try
            {
                this.Failed(exception);
            }
            catch (Exception)
            {
                // a logger that fails doesn't stop the queue
            }

            this.Done.TrySetResult(false);
        }
    }
}
