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
using System.Text.Json;
using System.Text.Json.Nodes;

using YAF.Types.Constants;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Writes the batches of the <see cref="EventLogWriter"/> into the event log table and saves a repeated error once:
/// the same error or warning (same type, board, source, message and exception) within <see cref="Window"/> after its
/// last occurrence increases the <see cref="EventLog.Occurrences"/> of the saved entry, which gets the time, the request
/// details and the trace id of the last occurrence. One broken page or bot no longer fills the event log (and pushes
/// the other entries out) with thousands of copies of one error.
/// </summary>
/// <remarks>
/// The entries of the last hour are remembered in the memory (at most <see cref="MaxRemembered"/>): after a restart of
/// the application a repeated error starts a new entry. Only used by the single reader of the writer, not thread safe.
/// </remarks>
public sealed class EventLogRepeats
{
    /// <summary>
    /// The time after the last occurrence in which the same entry is counted instead of saved again.
    /// </summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    /// <summary>
    /// The most entries that are remembered.
    /// </summary>
    public const int MaxRemembered = 1000;

    /// <summary>
    /// The most trace ids of earlier occurrences that a repeated entry keeps (<c>TraceIds</c> in its description):
    /// the reference a user got on the error page still finds the entry when the error occurred again.
    /// </summary>
    public const int MaxTraceIds = 100;

    /// <summary>
    /// The saved entries by their key.
    /// </summary>
    private readonly Dictionary<string, Saved> recent = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the key of an entry that is counted when it is repeated: errors and warnings (not the information, the
    /// audit and the spam entries, each of them is an event of its own), by their type, board, source, message and
    /// exception; <see langword="null"/> for an entry that is always saved.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The key, or <see langword="null"/>.</returns>
    public static string Key(EventLog entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.EventType is not (EventLogTypes.Error or EventLogTypes.SqlError or EventLogTypes.Warning))
        {
            return null;
        }

        string message, exception;

        try
        {
            if (JsonNode.Parse(entry.Description ?? string.Empty) is not JsonObject json)
            {
                return null;
            }

            message = json["Message"]?.ToString();
            exception = json["ExceptionStackTrace"]?.ToString();
        }
        catch (JsonException)
        {
            return null;
        }

        return string.Join('\n', entry.Type, entry.BoardID, entry.Source, message, exception);
    }

    /// <summary>
    /// Writes a batch of entries: the repeats in the batch are combined, an entry that was saved within the
    /// <see cref="Window"/> is counted, the others are inserted.
    /// </summary>
    /// <param name="repository">The repository of the event log.</param>
    /// <param name="batch">The entries, in the order they were written.</param>
    public void Write(IRepository<EventLog> repository, IReadOnlyList<EventLog> batch)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(batch);

        // the repeats in the batch: the last entry of each key with the number, the first time and the trace ids
        var groups = new List<Group>();
        var index = new Dictionary<string, Group>(StringComparer.Ordinal);

        foreach (var entry in batch)
        {
            var key = Key(entry);

            if (key is not null && index.TryGetValue(key, out var group))
            {
                group.Last = entry;
                group.Number++;
                AddTraceId(group.TraceIds, entry.TraceId);
                continue;
            }

            group = new Group { Fingerprint = key, Last = entry, Number = 1, First = entry.EventTime };
            AddTraceId(group.TraceIds, entry.TraceId);
            groups.Add(group);

            if (key is not null)
            {
                index[key] = group;
            }
        }

        foreach (var group in groups)
        {
            var entry = group.Last;

            if (group.Fingerprint is not null && this.recent.TryGetValue(group.Fingerprint, out var saved)
                && group.First - saved.Last <= Window)
            {
                var traceIds = new List<string>(saved.TraceIds);
                group.TraceIds.ForEach(traceId => AddTraceId(traceIds, traceId));

                if (Count(repository, saved, entry, group.Number, traceIds))
                {
                    this.recent[group.Fingerprint] = saved with { Last = entry.EventTime, TraceIds = traceIds };
                    continue;
                }
            }

            if (group.Number > 1)
            {
                entry.Occurrences = group.Number;
                entry.FirstEventTime = group.First;
                entry.Description = WithTraceIds(entry, group.TraceIds);
            }

            var id = repository.Insert(entry);

            if (group.Fingerprint is not null)
            {
                this.Remember(group.Fingerprint, new Saved(id, group.First, entry.EventTime, group.TraceIds));
            }
        }
    }

    /// <summary>
    /// Adds a trace id to the trace ids of a repeated entry, at most the last <see cref="MaxTraceIds"/>.
    /// </summary>
    /// <param name="traceIds">The trace ids.</param>
    /// <param name="traceId">The trace id, or <see langword="null"/>.</param>
    private static void AddTraceId(List<string> traceIds, string traceId)
    {
        if (string.IsNullOrEmpty(traceId) || traceIds.Contains(traceId))
        {
            return;
        }

        traceIds.Add(traceId);

        if (traceIds.Count > MaxTraceIds)
        {
            traceIds.RemoveAt(0);
        }
    }

    /// <summary>
    /// Gets the description of the last occurrence with the trace ids of the earlier occurrences (<c>TraceIds</c>).
    /// </summary>
    /// <param name="last">The last occurrence.</param>
    /// <param name="traceIds">The trace ids of all occurrences.</param>
    /// <returns>The description.</returns>
    private static string WithTraceIds(EventLog last, List<string> traceIds)
    {
        var earlier = traceIds.Where(traceId => traceId != last.TraceId).ToList();

        if (earlier.Count == 0 || JsonNode.Parse(last.Description) is not JsonObject json)
        {
            return last.Description;
        }

        json["TraceIds"] = new JsonArray([.. earlier.Select(traceId => (JsonNode)traceId)]);

        return json.ToJsonString(DbLogger.DescriptionJsonOptions);
    }

    /// <summary>
    /// Counts the repeats of a saved entry: the number of occurrences is increased, the entry gets the time, the
    /// details, the user and the trace id of the last occurrence and the trace ids of the earlier ones.
    /// </summary>
    /// <param name="repository">The repository.</param>
    /// <param name="saved">The saved entry.</param>
    /// <param name="last">The last occurrence.</param>
    /// <param name="count">The number of new occurrences.</param>
    /// <param name="traceIds">The trace ids of all occurrences.</param>
    /// <returns><see langword="false"/> if the saved entry no longer exists (e.g. deleted by an admin).</returns>
    private static bool Count(IRepository<EventLog> repository, Saved saved, EventLog last, int count, List<string> traceIds)
    {
        var id = saved.Id;

        if (repository.UpdateAdd(() => new EventLog { Occurrences = count }, e => e.ID == id) == 0)
        {
            return false;
        }

        var first = saved.First;
        var description = WithTraceIds(last, traceIds);

        repository.UpdateOnly(
            () => new EventLog
            {
                EventTime = last.EventTime,
                FirstEventTime = first,
                Description = description,
                UserID = last.UserID,
                TraceId = last.TraceId
            },
            e => e.ID == id);

        return true;
    }

    /// <summary>
    /// Remembers a saved entry; the entries older than the <see cref="Window"/> are forgotten when there are too many.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="saved">The saved entry.</param>
    private void Remember(string key, Saved saved)
    {
        if (this.recent.Count >= MaxRemembered && !this.recent.ContainsKey(key))
        {
            var limit = saved.Last - Window;

            foreach (var old in this.recent.Where(r => r.Value.Last < limit).Select(r => r.Key).ToList())
            {
                this.recent.Remove(old);
            }

            if (this.recent.Count >= MaxRemembered)
            {
                this.recent.Clear();
            }
        }

        this.recent[key] = saved;
    }

    /// <summary>
    /// A saved entry: its id, the first and the last occurrence and the trace ids of the occurrences.
    /// </summary>
    /// <param name="Id">The id of the entry.</param>
    /// <param name="First">The time of the first occurrence.</param>
    /// <param name="Last">The time of the last occurrence.</param>
    /// <param name="TraceIds">The trace ids of the occurrences.</param>
    private sealed record Saved(int Id, DateTime First, DateTime Last, List<string> TraceIds);

    /// <summary>
    /// The repeats of an entry in a batch.
    /// </summary>
    private sealed class Group
    {
        /// <summary>
        /// Gets or sets the key (see <see cref="EventLogRepeats.Key"/>), <see langword="null"/> for an entry that is always saved.
        /// </summary>
        public string Fingerprint { get; set; }

        /// <summary>
        /// Gets or sets the last occurrence.
        /// </summary>
        public EventLog Last { get; set; }

        /// <summary>
        /// Gets or sets the number of occurrences.
        /// </summary>
        public int Number { get; set; }

        /// <summary>
        /// Gets or sets the time of the first occurrence.
        /// </summary>
        public DateTime First { get; set; }

        /// <summary>
        /// Gets the trace ids of the occurrences.
        /// </summary>
        public List<string> TraceIds { get; } = [];
    }
}
