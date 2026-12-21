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

namespace YAF.Core.BBCode.ReplaceRules;

using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web;

/// <summary>
/// A rule with variables: <c>${name}</c> in the replace text is the group of the same name of the match (or its
/// default value); a variable <c>name:encode</c> or <c>name:decode</c> HTML-encodes or decodes the value.
/// <c>${inner}</c> and <c>${innertrunc}</c> are the <c>inner</c> group (not truncated).
/// </summary>
public class VariableRegexReplaceRule : SimpleRegexReplaceRule
{
    /// <summary>
    ///   The default values of the variables (same order as <see cref="Variables"/>), or <c>null</c>.
    /// </summary>
    protected readonly string[] VariableDefaults;

    /// <summary>
    ///   The names of the variables, optionally with a handling (<c>name:encode</c>, <c>name:decode</c>).
    /// </summary>
    protected readonly string[] Variables;

    /// <summary>
    /// Initializes a new instance of the <see cref="VariableRegexReplaceRule"/> class.
    /// </summary>
    /// <param name="regExSearch">
    /// The Search Regex.
    /// </param>
    /// <param name="regExReplace">
    /// The Replace Regex.
    /// </param>
    /// <param name="variables">
    /// The variables.
    /// </param>
    /// <param name="defaults">
    /// The defaults.
    /// </param>
    public VariableRegexReplaceRule(Regex regExSearch, string regExReplace, string[] variables, string[] defaults)
        : base(regExSearch, regExReplace)
    {
        this.Variables = variables;
        this.VariableDefaults = defaults;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="VariableRegexReplaceRule"/> class.
    /// </summary>
    /// <param name="regExSearch">
    /// The Search Regex.
    /// </param>
    /// <param name="regExReplace">
    /// The Replace Regex.
    /// </param>
    /// <param name="variables">
    /// The variables.
    /// </param>
    public VariableRegexReplaceRule(Regex regExSearch, string regExReplace, string[] variables)
        : base(regExSearch, regExReplace)
    {
        this.Variables = variables;
        this.VariableDefaults = null;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="VariableRegexReplaceRule"/> class.
    /// </summary>
    /// <param name="regExSearch">
    /// The Search Regex.
    /// </param>
    /// <param name="regExReplace">
    /// The Replace Regex.
    /// </param>
    /// <param name="regExOptions">
    /// The Regex options.
    /// </param>
    /// <param name="variables">
    /// The variables.
    /// </param>
    /// <param name="defaults">
    /// The defaults.
    /// </param>
    public VariableRegexReplaceRule(
        string regExSearch,
        string regExReplace,
        RegexOptions regExOptions,
        string[] variables,
        string[] defaults)
        : base(regExSearch, regExReplace, regExOptions)
    {
        this.Variables = variables;
        this.VariableDefaults = defaults;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="VariableRegexReplaceRule"/> class.
    /// </summary>
    /// <param name="regExSearch">
    /// The Search Regex.
    /// </param>
    /// <param name="regExReplace">
    /// The Replace Regex.
    /// </param>
    /// <param name="regExOptions">
    /// The Regex options.
    /// </param>
    /// <param name="variables">
    /// The variables.
    /// </param>
    public VariableRegexReplaceRule(
        string regExSearch,
        string regExReplace,
        RegexOptions regExOptions,
        string[] variables)
        : base(regExSearch, regExReplace, regExOptions)
    {
        this.Variables = variables;
        this.VariableDefaults = null;
    }

    /// <summary>
    /// Replaces every match with the replace text with the variables filled in; the HTML of the result is kept out
    /// of the other rules.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="replacement">
    /// The replacement blocks that keep the generated HTML out of the text until the end.
    /// </param>
    public override void Replace(ref string text, IReplaceBlocks replacement)
    {
        var sb = new StringBuilder(text);

        var m = this.RegExSearch.Match(text);
        while (m.Success)
        {
            var values = new Dictionary<string, string>();
            var i = 0;

            this.Variables.ForEach(
                tVar =>
                    {
                        var varName = tVar;
                        var handlingValue = string.Empty;

                        if (varName.Contains(':'))
                        {
                            // has handling section
                            var tmpSplit = varName.Split(':');
                            varName = tmpSplit[0];
                            handlingValue = tmpSplit[1];
                        }

                        var tValue = m.Groups[varName].Value;

                        if (this.VariableDefaults != null && tValue.Length == 0)
                        {
                            // use default instead
                            tValue = this.VariableDefaults[i];
                        }

                        if (!values.ContainsKey(varName))
                        {
                            values.Add(varName, this.ManageVariableValue(varName, tValue, handlingValue));
                        }

                        i++;
                    });

            foreach (var name in new[] { "inner", "innertrunc" }.Where(name => !values.ContainsKey(name)))
            {
                values.Add(name, m.Groups["inner"].Value);
            }

            // all values at once: a value is never searched for the placeholders of the other values
            var innerReplace = new StringBuilder(
                this.Template.Fill(name => values.TryGetValue(name, out var value) ? value : null));

            // pulls the html's into the replacement collection before it's inserted back into the main text
            replacement.ReplaceHtmlFromText(ref innerReplace);

            // remove old bbcode...
            sb.Remove(m.Groups[0].Index, m.Groups[0].Length);

            // insert replaced value(s)
            sb.Insert(m.Groups[0].Index, innerReplace.ToString());

            m = this.RegExSearch.Match(sb.ToString());
        }

        text = sb.ToString();
    }

    /// <summary>
    /// Gets the value of a variable: HTML-decoded or encoded if the handling is <c>decode</c> or <c>encode</c>.
    /// Override to change the handling.
    /// </summary>
    /// <param name="variableName">
    /// The variable Name.
    /// </param>
    /// <param name="variableValue">
    /// The variable Value.
    /// </param>
    /// <param name="handlingValue">
    /// variable transformation desired
    /// </param>
    /// <returns>
    /// The value of the variable.
    /// </returns>
    protected virtual string ManageVariableValue(string variableName, string variableValue, string handlingValue)
    {
        if (!handlingValue.IsSet())
        {
            return variableValue;
        }

        variableValue = handlingValue.ToLower() switch
            {
                "decode" => HttpUtility.HtmlDecode(variableValue),
                "encode" => HttpUtility.HtmlEncode(variableValue),
                _ => variableValue
            };

        return variableValue;
    }
}