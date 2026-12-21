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

namespace YAF.Tests.Services;

using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using Lucene.Net.Analysis.Standard;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Store;
using Lucene.Net.Util;

using YAF.Core.Services;

/// <summary>
/// The queue that writes the changes of the search index: a change that fails doesn't stop the other changes.
/// </summary>
[TestFixture]
public class SearchIndexQueueTests
{
    private RAMDirectory directory;

    private int openedWriters;

    /// <summary>
    /// The queue is internal.
    /// </summary>
    private object queue;

    [SetUp]
    public void SetUp()
    {
        this.directory = new RAMDirectory();
        this.openedWriters = 0;

        Func<IndexWriter> openWriter = () =>
        {
            Interlocked.Increment(ref this.openedWriters);

            return new IndexWriter(
                this.directory,
                new IndexWriterConfig(LuceneVersion.LUCENE_48, new StandardAnalyzer(LuceneVersion.LUCENE_48)));
        };

        this.queue = Activator.CreateInstance(QueueType, openWriter);
    }

    [TearDown]
    public void TearDown()
    {
        this.directory.Dispose();
    }

    private static Type QueueType => typeof(Search).Assembly.GetType("YAF.Core.Services.SearchIndexQueue", true);

    [Test]
    [Description("A change that fails once is written with a new writer")]
    public async Task Failed_Change_Is_Written_Again_Test()
    {
        var attempts = 0;
        var errors = new List<Exception>();

        var written = await this.Enqueue(
            writer =>
            {
                if (++attempts == 1)
                {
                    throw new InvalidOperationException("the writer is broken");
                }

                Add(writer, "second attempt");
            },
            errors.Add);

        written.Should().BeTrue();
        errors.Should().BeEmpty();
        attempts.Should().Be(2);
        this.openedWriters.Should().Be(2);
        this.Documents().Should().Be(1);
    }

    [Test]
    [Description("A change that can't be written is reported, the changes before and after it are written; an error of the report doesn't stop the queue")]
    public async Task Failed_Change_Does_Not_Stop_Others_Test()
    {
        var errors = new List<Exception>();

        // the other changes are added while the worker waits in the first one
        using var enqueued = new ManualResetEventSlim();

        var first = this.Enqueue(
            writer =>
            {
                enqueued.Wait(TimeSpan.FromSeconds(10));
                Add(writer, "first");
            },
            errors.Add);
        var before = this.Enqueue(writer => Add(writer, "before"), errors.Add);
        var failed = this.Enqueue(
            _ => throw new InvalidOperationException("broken change"),
            ex =>
            {
                errors.Add(ex);

                throw new InvalidOperationException("broken logger");
            });
        var after = this.Enqueue(writer => Add(writer, "after"), errors.Add);

        enqueued.Set();

        (await Task.WhenAll(first, before, failed, after)).Should().Equal(true, true, false, true);
        errors.Should().ContainSingle().Which.Message.Should().Be("broken change");
        this.Documents().Should().Be(3);
    }

    [Test]
    [Description("If the changes can't be committed all of them are reported, each only once")]
    public async Task Failed_Commit_Test()
    {
        var errors = new List<string>();

        // the worker writes the first change alone, the next ones together
        using var started = new ManualResetEventSlim();
        using var enqueued = new ManualResetEventSlim();

        var first = this.Enqueue(
            _ =>
            {
                started.Set();
                enqueued.Wait(TimeSpan.FromSeconds(10));
            },
            _ => errors.Add("first"));

        started.Wait(TimeSpan.FromSeconds(10)).Should().BeTrue();

        var broken = this.Enqueue(_ => throw new InvalidOperationException("broken"), _ => errors.Add("broken"));

        // closes the writer: the commit fails
        var closing = this.Enqueue(writer => writer.Dispose(), _ => errors.Add("closing"));

        enqueued.Set();

        (await first).Should().BeTrue();
        (await Task.WhenAll(broken, closing)).Should().Equal(false, false);
        errors.Should().Equal("broken", "closing");

        // the queue goes on
        (await this.Enqueue(writer => Add(writer, "next"), _ => errors.Add("next"))).Should().BeTrue();
        this.Documents().Should().Be(1);
    }

    private static void Add(IndexWriter writer, string text)
    {
        writer.AddDocument([new TextField("Message", text, Field.Store.YES)]);
    }

    private Task<bool> Enqueue(Action<IndexWriter> write, Action<Exception> failed)
    {
        return (Task<bool>)QueueType.GetMethod("Enqueue", BindingFlags.Public | BindingFlags.Instance)!
            .Invoke(this.queue, [write, failed]);
    }

    private int Documents()
    {
        using var reader = DirectoryReader.Open(this.directory);

        return reader.NumDocs;
    }
}
