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

using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// Removes and checks HTML tags in texts.
/// </summary>
public static class HtmlTagHelper
{
    /// <summary>
    /// Strip Html Tags from String
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <returns>
    /// Returns the cleaned string
    /// </returns>
    public static string StripHtml(string text)
    {
        return text.IsNotSet() ? text : Regex.Replace(text, @"<(.|\n)*?>", string.Empty, RegexOptions.None, Constants.RegexTimeout);
    }

    /// <summary>
    /// Replaces the line breaks (<c>&lt;br /&gt;</c>) and the non-breaking spaces with spaces and decodes the
    /// quotes (<c>&amp;quot;</c>).
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <returns>
    /// The text with the replacements.
    /// </returns>
    public static string CleanHtmlString(string text)
    {
        text = text.Replace("<br />", " ");
        text = text.Replace("&quot;", "\"");
        text = text.Replace("&nbsp;", " ");

        return text;
    }

    /// <summary>
    /// Validates a html tag against the allowedTags. Also check that
    /// it doesn't have any "extra" features such as javascript in it.
    /// </summary>
    /// <param name="tag">
    /// The tag without the opening <c>&lt;</c> (e.g. <c>b class="x"</c> or <c>/b</c>).
    /// </param>
    /// <param name="allowedTags">
    /// The names of the allowed tags.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the tag name is allowed and the tag contains no <c>javascript</c>,
    /// <c>vbscript</c> or <c>onclick</c>.
    /// </returns>
    public static bool IsValidTag(string tag, IEnumerable<string> allowedTags)
    {
        if (tag.Contains("javascript"))
        {
            return false;
        }

        if (tag.Contains("vbscript"))
        {
            return false;
        }

        if (tag.Contains("onclick"))
        {
            return false;
        }

        var endChars = new[] { ' ', '>', '/', '\t' };

        var pos = tag.IndexOfAny(endChars, 1);
        if (pos > 0)
        {
            tag = tag[..pos];
        }

        if (tag[0] == '/')
        {
            tag = tag[1..];
        }

        // check if it's a valid tag
        return allowedTags.Any(allowedTag => tag == allowedTag);
    }
}