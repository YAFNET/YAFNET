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

using StackTraceBeautify;

using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;

/// <summary>
/// Renders the content of a <c>[code=language]</c> block as a <c>pre</c>/<c>code</c> block for the Prism syntax highlighter.
/// </summary>
public partial class HighLighter
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "HighLighter" /> class.
    /// </summary>
    public HighLighter()
    {
        this.ReplaceEnter = false;
    }

    /// <summary>
    /// Gets or sets a value indicating whether to replace line breaks (not used).
    /// </summary>
    public bool ReplaceEnter { get; set; }

    /// <summary>
    /// Renders the code as <c>&lt;pre class="line-numbers language-{language}"&gt;&lt;code&gt;</c> (a stack trace is
    /// beautified in a card), with the lines to highlight in <c>data-line</c>.
    /// </summary>
    /// <param name="codeText">
    /// The html encoded code to highlight, it is shown as text (never as html).
    /// </param>
    /// <param name="language">
    /// The language, optionally with the lines to highlight after a semicolon (e.g. <c>cs;2-3</c>);
    /// <c>cs</c> becomes <c>csharp</c>, <c>xml</c>, <c>plain</c> and an empty language become <c>markup</c>.
    /// </param>
    /// <returns>
    /// The HTML of the code block.
    /// </returns>
    public string ColorText(string codeText, string language)
    {
        language = language.ToLower();

        var highlight = string.Empty;

        // extract highlight (e.g. "cs;2-3"), before the language names are mapped
        if (language.Contains(';'))
        {
            highlight = language[(language.IndexOf(';') + 1)..];
            language = language[..language.IndexOf(';')];
        }

        // only characters of language names and line numbers, they are used in html attributes
        language = LanguageCleaner().Replace(language, string.Empty);
        highlight = HighlightCleaner().Replace(highlight, string.Empty);

        language = language switch
            {
                "cs" => "csharp",
                "xml" => "markup",
                "plain" => "markup",
                "" => "markup",
                _ => language
            };

        var tmpOutput = new StringBuilder();

        if (language == "stacktrace")
        {
            var beautify = new StackTraceBeautify();
            // Create Output
            tmpOutput.Append(
                $"<div class=\"card\"><div class=\"card-body\"><pre class=\"line-numbers {language}\"{(highlight.IsSet() ? $" data-line=\"{highlight}\"" : string.Empty)}><code>");

            // the beautifier encodes the text itself
            tmpOutput.Append(
                $"<!---->{beautify.Beautify(HttpUtility.HtmlDecode(codeText))}<!---->");

            tmpOutput.Append($"</code></pre></div></div>{Environment.NewLine}");
        }
        else
        {
            // Create Output
            tmpOutput.AppendFormat(
                "<pre class=\"line-numbers language-{0}\"{1}><code class=\"language-{0}\">",
                language,
                highlight.IsSet() ? $" data-line=\"{highlight}\"" : string.Empty);

            tmpOutput.Append(
                $"<!---->{DecodeCode(codeText)}<!---->");

            tmpOutput.Append($"</code></pre>{Environment.NewLine}");
        }


        return tmpOutput.ToString();
    }

    /// <summary>
    /// Decodes the code of a code block once: the message is html encoded before the rules run and
    /// the code of a post is saved encoded (<see cref="Helpers.BBCodeHelper.EncodeCodeBlocks"/>).
    /// Tags are never decoded to html: code that was not saved encoded (e.g. a post of the html editor of older versions,
    /// the board announcement) stays text.
    /// </summary>
    /// <param name="codeText">The html encoded code.</param>
    /// <returns>The code as html text, without tags.</returns>
    private static string DecodeCode(string codeText)
    {
        return HttpUtility.HtmlDecode(codeText).Replace("<", "&lt;").Replace(">", "&gt;");
    }

    [GeneratedRegex("[^a-z0-9#+-]")]
    private static partial Regex LanguageCleaner();

    [GeneratedRegex("[^0-9,-]")]
    private static partial Regex HighlightCleaner();
}
