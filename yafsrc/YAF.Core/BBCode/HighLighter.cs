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

namespace YAF.Core.BBCode;

using System;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// The high lighter.
/// </summary>
public class HighLighter
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "HighLighter" /> class.
    /// </summary>
    public HighLighter()
    {
        this.ReplaceEnter = false;
    }

    /// <summary>
    ///   Gets or sets a value indicating whether ReplaceEnter.
    /// </summary>
    public bool ReplaceEnter { get; set; }

    /// <summary>
    /// Colors the text.
    /// </summary>
    /// <param name="codeText">
    /// The code to highlight.
    /// </param>
    /// <param name="language">
    /// The language.
    /// </param>
    /// <returns>
    /// The color text.
    /// </returns>
#pragma warning disable S2325 // public API, callers use an instance
    public string ColorText(string codeText, string language)
#pragma warning restore S2325
    {
        language = language.ToLower();

        var highlight = string.Empty;

        // extract highlight (e.g. "cs;2-3"), before the language names are mapped
        if (language.Contains(";"))
        {
            highlight = language.Substring(language.IndexOf(";", StringComparison.Ordinal) + 1);
            language = language.Remove(language.IndexOf(";", StringComparison.Ordinal));
        }

        // only characters of language names and line numbers, they are used in html attributes
        language = Regex.Replace(language, "[^a-z0-9#+-]", string.Empty, RegexOptions.None, RegexHelper.Timeout);
        highlight = Regex.Replace(highlight, "[^0-9,-]", string.Empty, RegexOptions.None, RegexHelper.Timeout);

        language = language switch
            {
                "cs" => "csharp",
                "xml" => "markup",
                "plain" => "markup",
                "" => "markup",
                _ => language
            };

        var tmpOutput = new StringBuilder();

        // Create Output
        tmpOutput.AppendFormat(
            "<pre class=\"line-numbers language-{0}\"{1}><code class=\"language-{0}\">",
            language,
            highlight.IsSet() ? $" data-line=\"{highlight}\"" : string.Empty);

        tmpOutput.AppendFormat(
            "<!---->{0}<!---->",
            HttpUtility.HtmlDecode(codeText).Replace("<", "&lt;").Replace(">", "&gt;"));

        tmpOutput.AppendFormat("</code></pre>{0}", Environment.NewLine);

        return tmpOutput.ToString();
    }
}