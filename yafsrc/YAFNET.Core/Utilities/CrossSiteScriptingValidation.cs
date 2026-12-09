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

namespace YAF.Core.Utilities;

using System.Text.Json;

/// <summary>
/// Checks texts for HTML that could be dangerous (imported from the System.Web.CrossSiteScriptingValidation class),
/// and other helpers.
/// </summary>
public static class CrossSiteScriptingValidation
{
    /// <summary>
    /// The characters that can start dangerous markup.
    /// </summary>
    private readonly static char[] StartingChars = ['<', '&'];

    /// <summary>
    /// Determines whether the text contains markup that could be dangerous: a <c>&lt;</c> followed by a letter, <c>!</c>,
    /// <c>/</c> or <c>?</c> (a tag, comment or processing instruction), or <c>&amp;#</c> (a character reference).
    /// </summary>
    /// <param name="s">The text.</param>
    /// <param name="matchIndex">The index of the dangerous markup.</param>
    /// <returns><c>true</c> if the text contains dangerous markup; otherwise, <c>false</c>.</returns>
    public static bool IsDangerousString(string s, out int matchIndex)
    {
        matchIndex = 0;

        for (var i = 0; ;)
        {
            // Look for the start of one of our patterns
            var n = s.IndexOfAny(StartingChars, i);

            // If not found, the string is safe
            if (n < 0)
            {
                return false;
            }

            // If it's the last char, it's safe
            if (n == s.Length - 1)
            {
                return false;
            }

            matchIndex = n;

            switch (s[n])
            {
                case '<':
                    // If the < is followed by a letter or '!', it's unsafe (looks like a tag or HTML comment)
                    if (IsAtoZ(s[n + 1]) || s[n + 1] == '!' || s[n + 1] == '/' || s[n + 1] == '?')
                    {
                        return true;
                    }

                    break;
                case '&':
                    // If the & is followed by a #, it's unsafe (e.g. S)
                    if (s[n + 1] == '#')
                    {
                        return true;
                    }

                    break;
            }

            // Continue searching
            i = n + 1;
        }
    }

    /// <summary>
    /// Determines whether the character is an ASCII letter.
    /// </summary>
    /// <param name="c">The character.</param>
    /// <returns><c>true</c> if the character is a letter from a to z or A to Z; otherwise, <c>false</c>.</returns>
    private static bool IsAtoZ(char c)
    {
        return c is >= 'a' and <= 'z' or >= 'A' and <= 'Z';
    }

    /// <summary>
    /// Adds the <c>P3P</c> (privacy policy) header if it is not set.
    /// </summary>
    /// <param name="headers">The headers.</param>
    public static void AddHeaders(this IHeaderDictionary headers)
    {
        if (headers["P3P"].NullOrEmpty())
        {
            headers.Append("P3P", "CP=\"IDC DSP COR ADM DEVi TAIi PSA PSD IVAi IVDi CONi HIS OUR IND CNT\"");
        }
    }

    /// <summary>
    /// Serializes the value to JSON.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The JSON.</returns>
    public static string ToJson(this object value)
    {
        return JsonSerializer.Serialize(value);
    }
}