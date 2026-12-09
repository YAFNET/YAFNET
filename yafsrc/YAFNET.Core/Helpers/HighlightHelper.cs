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

namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Highlights the search words in a post (the search result links carry them in the parameter "highlight").
/// </summary>
public static partial class HighlightHelper
{
    /// <summary>
    /// The query parameter with the search words.
    /// </summary>
    public const string QueryParameter = "highlight";

    /// <summary>
    /// The most words that are highlighted.
    /// </summary>
    private const int MaxWords = 10;

    /// <summary>
    /// The shortest word that is highlighted (shorter words would mark parts of almost every word).
    /// </summary>
    private const int MinLength = 3;

    /// <summary>
    /// The elements whose text is never highlighted (code blocks, scripts, styles, form fields).
    /// </summary>
    private static readonly HashSet<string> SkippedElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "pre", "code", "script", "style", "textarea"
    };

    /// <summary>
    /// Gets the words of a search input (at most 10): letters and digits, without the operators of the search (AND, OR, NOT,
    /// quotes, wildcards) and without too short words.
    /// </summary>
    /// <param name="searchText">The search input.</param>
    /// <returns>The words, the longest first.</returns>
    public static List<string> GetWords(string searchText)
    {
        if (searchText.IsNotSet())
        {
            return [];
        }

        return
        [
            .. WordRegex().Matches(searchText).Select(m => m.Value)
                .Where(w => w.Length >= MinLength && w is not ("AND" or "OR" or "NOT"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(w => w.Length)
                .Take(MaxWords)
        ];
    }

    /// <summary>
    /// Marks the words in the text of a formatted post (not in its tags, attributes, entities and code blocks).
    /// </summary>
    /// <param name="html">The formatted post.</param>
    /// <param name="words">The words (letters and digits, see <see cref="GetWords"/>).</param>
    /// <returns>The post with the words in a mark element with the class "highlight".</returns>
    public static string HighlightHtml(string html, IEnumerable<string> words)
    {
        var list = words?.Where(w => w.IsSet() && w.Length >= MinLength && WordRegex().Match(w).Value == w).ToList() ?? [];

        if (html.IsNotSet() || list.Count == 0)
        {
            return html;
        }

        try
        {
            // an entity is matched first, so a word is never marked inside of it (e.g. "amp" in "&amp;")
            var pattern = new Regex(
                $"&#?[a-z0-9]+;|{string.Join("|", list.OrderByDescending(w => w.Length).Select(Regex.Escape))}",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                Constants.RegexTimeout);

            var result = new StringBuilder(html.Length + 64);
            var skipped = 0;

            foreach (Match part in PartRegex().Matches(html))
            {
                if (part.Groups["tag"].Success)
                {
                    var name = part.Groups["name"].Value;

                    if (SkippedElements.Contains(name) && !part.Value.EndsWith("/>", StringComparison.Ordinal))
                    {
                        skipped = Math.Max(0, skipped + (part.Groups["close"].Success ? -1 : 1));
                    }

                    result.Append(part.Value);
                }
                else if (skipped > 0)
                {
                    result.Append(part.Value);
                }
                else
                {
                    result.Append(
                        pattern.Replace(
                            part.Value,
                            m => m.Value.StartsWith('&') ? m.Value : $"""<mark class="highlight">{m.Value}</mark>"""));
                }
            }

            return result.ToString();
        }
        catch (RegexMatchTimeoutException)
        {
            // the post is shown without the highlighting
            return html;
        }
    }

    /// <summary>
    /// A word of the search input.
    /// </summary>
    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordRegex();

    /// <summary>
    /// A tag (with its name and whether it closes an element) or the text between the tags.
    /// </summary>
    [GeneratedRegex(@"(?<tag><(?<close>/)?(?<name>[a-zA-Z][a-zA-Z0-9]*)?[^>]*>)|[^<]+|<")]
    private static partial Regex PartRegex();
}
