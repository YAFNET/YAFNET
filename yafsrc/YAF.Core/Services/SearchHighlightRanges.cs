/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>
/// The parts of a post in which a found word is not marked, because the mark would break the formatting of the post:
/// the BB code tags, the values of BB codes (e.g. the id of an attachment), web addresses and the names of emojis.
/// </summary>
internal static class SearchHighlightRanges
{
    /// <summary>
    /// Gets the parts of the post in which no word is marked.
    /// </summary>
    /// <param name="text">The text of the post.</param>
    /// <param name="isHtml">Whether the post was written with the html editor of older versions.</param>
    /// <returns>The start and the end (exclusive) of the parts.</returns>
    public static List<(int Start, int End)> Get(string text, bool isHtml)
    {
        var matches = BBCodeRegex.Matches(text).Cast<Match>().ToList();

        // text in brackets, e.g. [solved], is only a tag if it is opened and closed
        var closed = GetNames(matches, "close");
        closed.IntersectWith(GetNames(matches, "open"));

        var ranges = matches.Where(match => !match.Groups["name"].Success || closed.Contains(match.Groups["name"].Value));

        if (isHtml)
        {
            ranges = ranges.Concat(HtmlRegex.Matches(text).Cast<Match>());
        }

        return [.. ranges.Select(match => (match.Index, match.Index + match.Length))];
    }

    /// <summary>
    /// Gets the names of the opening or closing tags.
    /// </summary>
    /// <param name="matches">The matches.</param>
    /// <param name="group">The group of the opening or closing tags.</param>
    /// <returns>The names.</returns>
    private static HashSet<string> GetNames(List<Match> matches, string group)
    {
        return matches.Where(match => match.Groups[group].Success).Select(match => match.Groups["name"].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A BB code whose content is a value and no text, a web address (the text of an [url] can be marked), the name of an
    /// emoji (e.g. :fox:) or a tag.
    /// </summary>
    private readonly static Regex BBCodeRegex = new(
        """
        \[(?<value>albumimg|attach|audio|dailymotion|facebook|img|instagram|media|twitter|userlink|vimeo|youtube)(?:=[^\]\r\n]*)?\].*?\[/\k<value>\]
        |(?<!\[url(?:=[^\]\r\n]*)?\])\b(?:https?|ftp)://[^\s\[\]<>"]+
        |:(?=[0-9_+-]*[a-z])[a-z0-9_+-]+:
        |\[(?:(?<close>/)|(?<open>))(?<name>[a-z][a-z0-9_-]*)(?:=[^\]\r\n]*)?\]
        """,
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.IgnorePatternWhitespace | RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// A html tag or entity.
    /// </summary>
    private readonly static Regex HtmlRegex = new(
        "</?[a-z][^>]*>|&#?[a-z0-9]+;",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));
}
