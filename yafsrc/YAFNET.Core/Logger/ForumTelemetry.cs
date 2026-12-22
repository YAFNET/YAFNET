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

using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;

/// <summary>
/// The traces and the metrics of the forum itself (beside the ones of ASP.NET Core, the http client and the runtime):
/// a trace for every run of a background task, the metrics of the event log and of the mail queue. They cost (almost)
/// nothing without a listener, OpenTelemetry listens when it is configured (see
/// <see cref="YAF.Core.Extensions.OpenTelemetryExtensions"/>).
/// </summary>
public static class ForumTelemetry
{
    /// <summary>
    /// The name of the activity source and of the meter.
    /// </summary>
    public const string Name = "YAF.NET";

    /// <summary>
    /// Gets the source of the traces of the forum.
    /// </summary>
    public static ActivitySource Source { get; } = new(Name);

    /// <summary>
    /// Gets the meter of the metrics of the forum.
    /// </summary>
    public static Meter Meter { get; } = new(Name);

    /// <summary>
    /// The entries of the event log by their type (e.g. Error): how many errors the forum has, also when the same error
    /// is saved once.
    /// </summary>
    private static readonly Counter<long> EventLogEntries = Meter.CreateCounter<long>(
        "yaf.eventlog.entries",
        "{entry}",
        "The entries written to the event log, by their type.");

    /// <summary>
    /// The entries of the event log that were dropped because the queue was full (the database was too slow or not
    /// reachable).
    /// </summary>
    private static readonly Counter<long> EventLogDropped = Meter.CreateCounter<long>(
        "yaf.eventlog.dropped",
        "{entry}",
        "The event log entries that were dropped because the queue of the entries was full.");

    /// <summary>
    /// The mails the mail queue tried to send, by the outcome.
    /// </summary>
    private static readonly Counter<long> Mails = Meter.CreateCounter<long>(
        "yaf.mail.sent",
        "{mail}",
        "The mails the mail queue tried to send, by the outcome (sent, refused, retry, given_up, throttled).");

    /// <summary>
    /// Counts an entry of the event log.
    /// </summary>
    /// <param name="type">The type of the entry (e.g. Error).</param>
    public static void EventLogEntry(string type)
    {
        EventLogEntries.Add(1, new KeyValuePair<string, object>("type", type));
    }

    /// <summary>
    /// Counts a dropped entry of the event log.
    /// </summary>
    public static void EventLogEntryDropped()
    {
        EventLogDropped.Add(1);
    }

    /// <summary>
    /// Counts a mail of the mail queue.
    /// </summary>
    /// <param name="outcome">The outcome: sent, refused, retry, given_up or throttled.</param>
    public static void Mail(string outcome)
    {
        Mails.Add(1, new KeyValuePair<string, object>("outcome", outcome));
    }

    /// <summary>
    /// Starts the trace of a run of a background task, <see langword="null"/> without a listener.
    /// </summary>
    /// <param name="taskName">The name of the task.</param>
    /// <returns>The activity, or <see langword="null"/>.</returns>
    public static Activity StartTask(string taskName)
    {
        var activity = Source.StartActivity($"Task {taskName}", ActivityKind.Internal);

        activity?.SetTag("yaf.task", taskName);

        return activity;
    }
}
