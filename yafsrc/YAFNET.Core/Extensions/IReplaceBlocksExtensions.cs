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

namespace YAF.Core.Extensions;

using System.Text.RegularExpressions;

/// <summary>
/// Extensions for the <see cref="IReplaceBlocks"/>.
/// </summary>
public static class IReplaceBlocksExtensions
{
    /// <summary>
    /// The options of the regular expressions.
    /// </summary>
    private readonly static RegexOptions _options = RegexOptions.IgnoreCase | RegexOptions.Multiline;

    /// <summary>
    /// The regular expression that matches an html tag.
    /// </summary>
    private readonly static Regex _regExHtml = new(
        """</?\w+((\s+[\w:-]+(\s*=\s*(?:"[^"]*"|'[^']*'|[^'">\s]+))?)+\s*|\s*)/?>""",
        _options | RegexOptions.Compiled,
        Constants.RegexTimeout);

    /// <param name="replaceBlocks">
    /// The replace Blocks.
    /// </param>
    extension(IReplaceBlocks replaceBlocks)
    {
        /// <summary>
        /// Replaces the html tags in the text with placeholders and keeps the tags in the replace blocks, so that
        /// they can be put back later.
        /// </summary>
        /// <param name="strText">
        /// The text.
        /// </param>
        public void ReplaceHtmlFromText(ref string strText)
        {
            var sb = new StringBuilder(strText);

            replaceBlocks.ReplaceHtmlFromText(ref sb);

            strText = sb.ToString();
        }

        /// <summary>
        /// Replaces the html tags in the text with placeholders and keeps the tags in the replace blocks, so that
        /// they can be put back later.
        /// </summary>
        /// <param name="sb">
        /// The text.
        /// </param>
        public void ReplaceHtmlFromText(ref StringBuilder sb)
        {
            var m = _regExHtml.Match(sb.ToString());

            while (m.Success)
            {
                // add it to the list...
                var index = replaceBlocks.Add(m.Groups[0].Value);

                // replacement lookup code
                var replace = replaceBlocks.Get(index);

                // remove the replaced item...
                sb.Remove(m.Groups[0].Index, m.Groups[0].Length);

                // insert the replaced value back in...
                sb.Insert(m.Groups[0].Index, replace);

                m = _regExHtml.Match(sb.ToString());
            }
        }
    }
}