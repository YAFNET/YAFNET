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
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using YAF.Types.Constants;

/// <summary>
/// The text of an event log entry for a bug report (e.g. an issue on GitHub): Markdown with the versions of the
/// forum, the database provider, .NET and the operating system, the message, the url and the exception, in English.
/// Without the IP address, the user agent and the user of the request (the report is published).
/// </summary>
public static class EventLogIssueReport
{
    /// <summary>
    /// Creates the report of an entry.
    /// </summary>
    /// <param name="type">The type of the entry.</param>
    /// <param name="source">The source of the entry.</param>
    /// <param name="eventTime">The time of the (last) occurrence (UTC).</param>
    /// <param name="occurrences">How often the entry was written.</param>
    /// <param name="firstEventTime">The time of the first occurrence of a repeated entry (UTC), or <see langword="null"/>.</param>
    /// <param name="description">The description of the entry (json, older entries text).</param>
    /// <param name="appVersion">The version of the forum.</param>
    /// <param name="databaseProvider">The name of the database provider.</param>
    /// <returns>The report.</returns>
    public static string Create(
        EventLogTypes type,
        string source,
        DateTime eventTime,
        int occurrences,
        DateTime? firstEventTime,
        string description,
        string appVersion,
        string databaseProvider)
    {
        string message = null, url = null, exceptionMessage = null, exception = null;

        try
        {
            if (JsonNode.Parse(description ?? string.Empty) is JsonObject json)
            {
                message = json["Message"]?.ToString();
                url = Path(json["Url"]?.ToString());
                exceptionMessage = json["ExceptionMessage"]?.ToString();
                exception = json["ExceptionStackTrace"]?.ToString();
            }
            else
            {
                message = description;
            }
        }
        catch (JsonException)
        {
            message = description;
        }

        var report = new StringBuilder();

        var occurred = occurrences > 1
                           ? $", {occurrences} times since {Time(firstEventTime ?? eventTime)}"
                           : string.Empty;

        report.Append(CultureInfo.InvariantCulture, $"**{type}** in the event log ({Time(eventTime)}{occurred})").AppendLine().AppendLine();

        report.AppendLine("| | |").AppendLine("|---|---|");
        Row(report, "YAF.NET", appVersion);
        Row(report, "Database", databaseProvider);
        Row(report, ".NET", RuntimeInformation.FrameworkDescription);
        Row(report, "OS", RuntimeInformation.OSDescription);
        Row(report, "Source", source);
        Row(report, "Url", url);
        report.AppendLine();

        if (!string.IsNullOrWhiteSpace(message))
        {
            report.Append("**Message:** ").AppendLine(OneLine(message)).AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(exception))
        {
            CodeBlock(report, exception);
        }
        else if (!string.IsNullOrWhiteSpace(exceptionMessage))
        {
            report.Append("**Exception:** ").AppendLine(OneLine(exceptionMessage)).AppendLine();
        }

        return report.ToString().TrimEnd() + Environment.NewLine;
    }

    /// <summary>
    /// The path and the query of the url of the request, without the host (the address of the forum).
    /// </summary>
    /// <param name="url">The url (e.g. forum.example.com/Posts/5).</param>
    /// <returns>The path, or <see langword="null"/>.</returns>
    private static string Path(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var scheme = url.IndexOf("://", StringComparison.Ordinal);
        var path = url.IndexOf('/', scheme < 0 ? 0 : scheme + 3);

        return path < 0 ? "/" : url[path..];
    }

    /// <summary>
    /// A time for the report.
    /// </summary>
    /// <param name="time">The time (UTC).</param>
    /// <returns>The text.</returns>
    private static string Time(DateTime time)
    {
        return time.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Adds a row of the table, a row without a value is left out.
    /// </summary>
    /// <param name="report">The report.</param>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    private static void Row(StringBuilder report, string name, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        report.Append("| ").Append(name).Append(" | ").Append(OneLine(value).Replace("|", "\\|", StringComparison.Ordinal))
            .AppendLine(" |");
    }

    /// <summary>
    /// A text in one line.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text without line breaks.</returns>
    private static string OneLine(string text)
    {
        return text.ReplaceLineEndings(" ").Trim();
    }

    /// <summary>
    /// Adds a code block, with a fence that is longer than the backticks in the text.
    /// </summary>
    /// <param name="report">The report.</param>
    /// <param name="text">The text.</param>
    private static void CodeBlock(StringBuilder report, string text)
    {
        // the longest run of backticks in the text
        int longest = 0, run = 0;

        foreach (var c in text)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', Math.Max(3, longest + 1));

        report.Append(fence).AppendLine("text").AppendLine(text.TrimEnd()).AppendLine(fence);
    }
}
