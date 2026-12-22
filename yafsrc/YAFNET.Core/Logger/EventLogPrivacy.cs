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
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using YAF.Types.Extensions;

/// <summary>
/// Removes the personal data of the visitor from an event log entry (the board setting EventLogAnonymizeDays): the IP
/// address and the user agent of the request, and the IP addresses in the message (e.g. of a failed login or a banned
/// IP address).
/// </summary>
public static class EventLogPrivacy
{
    /// <summary>
    /// The text that replaces a removed IP address.
    /// </summary>
    public const string Removed = "(removed)";

    /// <summary>
    /// An IPv6 address (at least two colons), checked with <see cref="IPAddress.TryParse(string, out IPAddress)"/>.
    /// </summary>
    private static readonly Regex Ipv6Address = new(
        @"(?<![\w:])(?:[0-9A-Fa-f]{0,4}:){2,7}[0-9A-Fa-f]{0,4}(?![\w:])",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// An IPv4 address.
    /// </summary>
    private static readonly Regex Ipv4Address = new(
        @"(?<![\d.])\d{1,3}(?:\.\d{1,3}){3}(?!\d|\.\d)",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Replaces the IP addresses in a text with <see cref="Removed"/>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text without IP addresses.</returns>
    public static string RemoveIpAddresses(string text)
    {
        if (text.IsNotSet())
        {
            return text;
        }

        text = Ipv6Address.Replace(text, m => m.Value.Contains("::") || m.Value.Split(':').Length == 8 ? Replace(m.Value) : m.Value);

        return Ipv4Address.Replace(text, m => Replace(m.Value));
    }

    /// <summary>
    /// Removes the personal data from the description of an entry: the IP address and the user agent of the request
    /// are removed (null), the IP addresses in the message are replaced. A description that is no json object (of an
    /// older version) only gets its IP addresses replaced.
    /// </summary>
    /// <param name="description">The description (json) of the entry.</param>
    /// <returns>The description without the personal data.</returns>
    public static string Anonymize(string description)
    {
        if (description.IsNotSet())
        {
            return description;
        }

        JsonObject json;

        try
        {
            json = JsonNode.Parse(description) as JsonObject;
        }
        catch (JsonException)
        {
            json = null;
        }

        if (json is null)
        {
            return RemoveIpAddresses(description);
        }

        json["UserIP"] = null;
        json["UserAgent"] = null;

        if (json["Message"] is JsonValue message && message.TryGetValue<string>(out var text))
        {
            json["Message"] = RemoveIpAddresses(text);
        }

        return json.ToJsonString(DbLogger.DescriptionJsonOptions);
    }

    /// <summary>
    /// Replaces a match if it is an IP address.
    /// </summary>
    /// <param name="value">The match.</param>
    /// <returns><see cref="Removed"/> or the match.</returns>
    private static string Replace(string value)
    {
        return IPAddress.TryParse(value, out _) ? Removed : value;
    }
}
