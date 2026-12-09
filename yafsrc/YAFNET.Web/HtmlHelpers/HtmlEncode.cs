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

namespace YAF.Web.HtmlHelpers;

using System.Net;

/// <summary>
/// HTML helpers for encoded texts.
/// </summary>
public static class HtmlEncodeHtmlHelper
{
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    extension(IHtmlHelper htmlHelper)
    {
        /// <summary>
        /// HTML-encodes the value (with the encoder of the forum page) and returns it as HTML, so Razor does not encode
        /// it a second time.
        /// </summary>
        /// <param name="input">
        /// The value to encode.
        /// </param>
        /// <returns>
        /// The encoded text, or nothing if <paramref name="input"/> is <c>null</c>.
        /// </returns>
        public IHtmlContent HtmlEncode(object input)
        {
            if (input is null)
            {
                return HtmlString.Empty;
            }

            // already encoded html: as a string, Razor would encode it again ("O'Brien" was shown as "O&#39;Brien")
            return new HtmlString(
                BoardContext.Current is null
                    ? new UnicodeEncoder().XSSEncode(input.ToString())
                    : BoardContext.Current.CurrentForumPage.HtmlEncode(input.ToString()));
        }

        /// <summary>
        /// A text that is stored html encoded (e.g. album titles and image captions), decoded for the output
        /// with <c>@</c> - Razor encodes it once, otherwise e.g. "&amp;amp;" is shown instead of "&amp;".
        /// </summary>
        /// <param name="storedText">The stored (encoded) text.</param>
        /// <returns>The decoded text (encode it once for the output).</returns>
        public string StoredText(string storedText)
        {
            return storedText is null ? string.Empty : WebUtility.HtmlDecode(storedText);
        }
    }
}