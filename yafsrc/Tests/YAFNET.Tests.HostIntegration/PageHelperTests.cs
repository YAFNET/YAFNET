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
namespace YAF.Tests.HostIntegration;

using YAF.Pages.Admin;
using YAF.Types.Constants;

/// <summary>
/// Static helpers of the admin pages (no forum needed): the durations of the running tasks on the dashboard, the
/// icons of the event log types and the descriptions of the log entries.
/// </summary>
[TestFixture]
public class PageHelperTests
{
    [Test]
    public void Duration_Of_A_Task()
    {
        AdminModel.FormatDuration(DateTime.UtcNow.AddSeconds(-3725)).Should().Be("01:02:05");
        AdminModel.FormatDuration(DateTime.UtcNow.AddDays(-2).AddSeconds(-61)).Should().Be("2.00:01:01");
        AdminModel.FormatDuration(DateTime.UtcNow.AddMinutes(5)).Should().Be("00:00:00", "a start in the future (another clock) is no negative time");
    }

    [Test]
    public void Icon_Of_An_Event_Type()
    {
        EventLogModel.GetTypeIcon((int)EventLogTypes.Error).Should().Be(("radiation", "danger"));
        EventLogModel.GetTypeIcon(9999).Should().Be(("exclamation-circle", "primary"), "an unknown type");
    }

    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase("plain text", false)]
    [TestCase("[1, 2]", false)]
    [TestCase("{\"Message\": \"Failed\", \"Count\": 3}", true)]
    public void Description_Of_A_Log_Entry(string description, bool isJson)
    {
        EventLogModel.TryReadDescription(description, out var json).Should().Be(isJson);

        if (isJson)
        {
            EventLogModel.Value(json, "Message").Should().Be("Failed");
            EventLogModel.Value(json, "Count").Should().Be("3", "a number as text");
            EventLogModel.Value(json, "Missing").Should().BeNull();
        }
    }
}
