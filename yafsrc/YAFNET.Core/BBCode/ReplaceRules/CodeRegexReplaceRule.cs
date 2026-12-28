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

namespace YAF.Core.BBCode.ReplaceRules;

using System.Text.RegularExpressions;

/// <summary>
/// The rule of the <c>[noparse]</c> block: the content is escaped (BB code brackets, tags, tabs and line breaks) and
/// kept out of the other rules. It runs before the rules of the code blocks (rank 0), so a code block inside of it
/// stays text.
/// </summary>
public class CodeRegexReplaceRule : SimpleRegexReplaceRule
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CodeRegexReplaceRule"/> class.
    /// </summary>
    /// <param name="regExSearch">
    /// The Search Regex
    /// </param>
    /// <param name="regExReplace">
    /// The Replace Regex.
    /// </param>
    public CodeRegexReplaceRule(Regex regExSearch, string regExReplace)
        : base(regExSearch, regExReplace)
    {
        // before the code blocks (SyntaxHighlighterRegexReplaceRule)
        this.RuleRank = 0;
    }

    /// <summary>
    /// Replaces every match with a placeholder of the escaped content; a match without the <c>inner</c> group (a code
    /// block, its content belongs to the code) is kept as it is.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="replacement">
    /// The replacement blocks that keep the generated HTML out of the text until the end.
    /// </param>
    public override void Replace(ref string text, IReplaceBlocks replacement)
    {
        text = this.RegExSearch.Replace(
            text,
            match =>
            {
                var inner = match.Groups["inner"];

                return inner.Success
                    ? replacement.Get(
                        replacement.Add(this.RegExReplace.Replace("${inner}", this.GetInnerValue(inner.Value))))
                    : match.Value;
            });
    }

    /// <summary>
    /// Escapes the code: tabs become spaces, <c>[</c>, <c>]</c>, <c>&lt;</c> and <c>&gt;</c> become entities and line breaks become <c>&lt;br /&gt;</c>.
    /// </summary>
    /// <param name="innerValue">The inner value.</param>
    /// <returns>
    /// The escaped code.
    /// </returns>
    protected override string GetInnerValue(string innerValue)
    {
        innerValue = innerValue.Replace("\t", "&nbsp; &nbsp;&nbsp;");
        innerValue = innerValue.Replace("[", "&#91;");
        innerValue = innerValue.Replace("]", "&#93;");
        innerValue = innerValue.Replace("<", "&lt;");
        innerValue = innerValue.Replace(">", "&gt;");
        innerValue = innerValue.Replace("\r\n", "<br />");
        return innerValue;
    }
}