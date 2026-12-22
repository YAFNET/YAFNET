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

using YAF.Core.Tasks;
using YAF.Types.Constants;
using YAF.Types.Models;

/// <summary>
/// <see cref="EventLogDigestTask"/>: the errors and warnings of the daily mail of the event log.
/// </summary>
[TestFixture]
public class EventLogDigestTaskTests
{
    [Test]
    [Description("The entries are grouped by type, source and message, the occurrences are added, the most frequent first")]
    public void Summarize_Test()
    {
        var now = DateTime.UtcNow;

        var entries = EventLogDigestTask.Summarize(
        [
            Entry(EventLogTypes.Warning, "A", "slow", now.AddHours(-1)),
            Entry(EventLogTypes.Error, "B", """{"Message":"failed","ExceptionStackTrace":"at X"}""", now.AddHours(-3), 4),
            Entry(EventLogTypes.Error, "B", """{"Message":"failed","ExceptionStackTrace":"at Y"}""", now.AddHours(-2)),
            Entry(EventLogTypes.Error, "C", "failed", now.AddHours(-2)),
            Entry(EventLogTypes.Warning, "A", "slow", now.AddHours(-5), 0)
        ]);

        entries.Select(e => (e.Type, e.Source, e.Message, e.Count)).Should().Equal(
            ((int)EventLogTypes.Error, "B", "failed", 5),
            ((int)EventLogTypes.Warning, "A", "slow", 2),
            ((int)EventLogTypes.Error, "C", "failed", 1));

        entries[0].LastTime.Should().Be(now.AddHours(-2), "the time of the last occurrence");
    }

    [Test]
    [Description("The message of an entry is the message of its details, on one line and shortened")]
    public void Message_Test()
    {
        EventLogDigestTask.MessageOf("""{"Message":"The\r\nfailure"}""").Should().Be("The failure");
        EventLogDigestTask.MessageOf("{broken").Should().Be("{broken");
        EventLogDigestTask.MessageOf("""{"Message":["no","text"]}""").Should().StartWith("{");
        EventLogDigestTask.MessageOf(null).Should().BeEmpty();

        var message = EventLogDigestTask.MessageOf(new string('x', 500));

        message.Should().HaveLength(EventLogDigestTask.MaxMessageLength).And.EndWith("…");

    }

    private static EventLog Entry(EventLogTypes type, string source, string description, DateTime time, int occurrences = 1)
    {
        return new EventLog
                   {
                       Type = (int)type, Source = source, Description = description, EventTime = time, Occurrences = occurrences
                   };
    }
}
