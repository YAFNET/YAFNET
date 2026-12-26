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

namespace YAF.Core.Utilities.StringUtils;

using System.Collections.Generic;

/// <summary>
/// Encodes HTML: only the characters needed against XSS.
/// </summary>
public class UnicodeEncoder
{
    /// <summary>
    /// The characters encoded by <see cref="XSSEncode"/> (quotes, <c>&lt;</c>, <c>&gt;</c> and <c>ÿ</c>).
    /// </summary>
    private readonly List<HtmlCode> htmlSimpleCodes = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="UnicodeEncoder"/> class.
    /// </summary>
    public UnicodeEncoder()
    {
        // All relevant Chars to prevent XSS
        this.htmlSimpleCodes.Add(new HtmlCode("&quot;", "\""));
        this.htmlSimpleCodes.Add(new HtmlCode("&#39;", "'"));
        this.htmlSimpleCodes.Add(new HtmlCode("&lt;", "<"));
        this.htmlSimpleCodes.Add(new HtmlCode("&gt;", ">"));
        this.htmlSimpleCodes.Add(new HtmlCode("&#255;", "ÿ"));
    }

    /// <summary>
    /// Encodes only the characters needed to prevent XSS: double and single quotes, <c>&lt;</c>, <c>&gt;</c> (and <c>ÿ</c>);
    /// <c>&amp;</c> is not encoded.
    /// </summary>
    /// <param name="inputString">The input string.</param>
    /// <returns>The encoded string.</returns>
    public string XSSEncode(string inputString)
    {
        return this.htmlSimpleCodes.Aggregate(
            inputString,
            (current, htmlCode) => current.Replace(htmlCode.Symbol, htmlCode.HTMLNumber));
    }

    /// <summary>
    /// A character and its HTML character reference.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="HtmlCode"/> class.
    /// </remarks>
    /// <param name="htmlNumber">The character reference (e.g. <c>&amp;#192;</c>).</param>
    /// <param name="symbol">The symbol.</param>
    public class HtmlCode(string htmlNumber, string symbol)
    {
        /// <summary>
        /// Gets or sets the character.
        /// </summary>
        /// <value>
        /// The character.
        /// </value>
        public string Symbol { get; set; } = symbol;

        /// <summary>
        /// Gets or sets the character reference.
        /// </summary>
        /// <value>
        /// The character reference (e.g. <c>&amp;#192;</c>).
        /// </value>
        public string HTMLNumber { get; set; } = htmlNumber;
    }
}