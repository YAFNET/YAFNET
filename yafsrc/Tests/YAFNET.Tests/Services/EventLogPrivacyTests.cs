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

using System.Text.Json.Nodes;

using YAF.Core.Logger;

/// <summary>
/// <see cref="EventLogPrivacy"/> removes the IP addresses and user agents of the visitors from event log entries.
/// </summary>
[TestFixture]
public class EventLogPrivacyTests
{
    [TestCase("Login Failure for User: bob with the IP Address: 203.0.113.10", "Login Failure for User: bob with the IP Address: (removed)")]
    [TestCase("Ending Response for Banned User at IP \"198.51.100.7\"", "Ending Response for Banned User at IP \"(removed)\"")]
    [TestCase("banned by IP 2001:db8::1, and ::1.", "banned by IP (removed), and (removed).")]
    [TestCase("full 2001:0db8:0000:0000:0000:ff00:0042:8329 address", "full (removed) address")]
    [TestCase("at 12:30:45 on 2026-12-22, version 4.2.3.1 of 999.1.1.1", "at 12:30:45 on 2026-12-22, version (removed) of 999.1.1.1")]
    [TestCase("no address", "no address")]
    [TestCase(null, null)]
    [Description("The IP addresses (IPv4 and IPv6) in a text are replaced, times, dates and invalid addresses are kept")]
    public void Remove_Ip_Addresses_Test(string text, string expected)
    {
        EventLogPrivacy.RemoveIpAddresses(text).Should().Be(expected);
    }

    [Test]
    [Description("The IP address and the user agent of the request are removed, the IP addresses in the message replaced, the other values and the format are kept")]
    public void Anonymize_Json_Test()
    {
        const string Description =
            """{"Message":"Login Failure with the IP Address: 203.0.113.10 – Grüße","UserIP":"203.0.113.10","Url":"forum.example.com/Account/Login","UserAgent":"Agent/1.0","ExceptionMessage":null,"ExceptionStackTrace":null,"ExceptionSource":null,"TraceId":"abc"}""";

        var anonymized = EventLogPrivacy.Anonymize(Description);

        anonymized.Should().Be(
            """{"Message":"Login Failure with the IP Address: (removed) – Grüße","UserIP":null,"Url":"forum.example.com/Account/Login","UserAgent":null,"ExceptionMessage":null,"ExceptionStackTrace":null,"ExceptionSource":null,"TraceId":"abc"}""");

        EventLogPrivacy.Anonymize(anonymized).Should().Be(anonymized, "a second run changes nothing");
    }

    [TestCase("Plain text of an old version from 203.0.113.10", "Plain text of an old version from (removed)")]
    [TestCase("{broken", "{broken")]
    [TestCase("[1, 2]", "[1, 2]")]
    [TestCase("", "")]
    [Description("A description that is no json object only gets its IP addresses replaced")]
    public void Anonymize_Not_Json_Test(string description, string expected)
    {
        EventLogPrivacy.Anonymize(description).Should().Be(expected);
    }

    [Test]
    [Description("A message that is no text (e.g. a number) stays as it is")]
    public void Anonymize_Message_Not_Text_Test()
    {
        var json = JsonNode.Parse(EventLogPrivacy.Anonymize("""{"Message":5,"UserIP":"10.0.0.1"}"""))!;

        json["Message"]!.GetValue<int>().Should().Be(5);
        json["UserIP"].Should().BeNull();
    }
}
