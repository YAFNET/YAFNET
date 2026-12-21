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

namespace YAF.Core.BBCode;

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// The replace text of a BB code (html with the placeholders <c>${name}</c>). A value that is written into an html
/// attribute is encoded, so it can't end the attribute: the text of a message is encoded before the BB codes are
/// replaced, but it can contain the html of other BB codes.
/// </summary>
public class ReplaceTemplate
{
    /// <summary>
    /// The regular expression that matches a placeholder.
    /// </summary>
    private readonly static Regex Placeholder = new(@"\$\{(?<name>[^{}]+)\}", RegexOptions.CultureInvariant, Constants.RegexTimeout);

    /// <summary>
    /// The parts of the replace text: the text before a placeholder, the name of the placeholder (<c>null</c> for the
    /// last part) and whether the placeholder is inside of an html tag.
    /// </summary>
    private readonly List<(string Text, string Name, bool InTag)> parts = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="ReplaceTemplate"/> class.
    /// </summary>
    /// <param name="template">
    /// The replace text.
    /// </param>
    public ReplaceTemplate(string template)
    {
        template ??= string.Empty;

        var position = 0;
        var inTag = false;
        var quote = '\0';

        foreach (Match match in Placeholder.Matches(template))
        {
            var text = template.Substring(position, match.Index - position);

            foreach (var c in text)
            {
                ReadChar(c, ref inTag, ref quote);
            }

            this.parts.Add((text, match.Groups["name"].Value, inTag));
            position = match.Index + match.Length;
        }

        this.parts.Add((template.Substring(position), null, false));
    }

    /// <summary>
    /// Fills in the values of the placeholders.
    /// </summary>
    /// <param name="getValue">
    /// Gets the value of a placeholder by its name, <c>null</c> keeps the placeholder as text.
    /// </param>
    /// <returns>
    /// The replace text with the values.
    /// </returns>
    public string Fill(Func<string, string> getValue)
    {
        var result = new StringBuilder();

        foreach (var (text, name, inTag) in this.parts)
        {
            result.Append(text);

            if (name is null)
            {
                continue;
            }

            var value = getValue(name);

            if (value is null)
            {
                result.Append("${").Append(name).Append('}');
            }
            else
            {
                result.Append(inTag ? EncodeAttribute(value) : value);
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Encodes a value for an html attribute. The text is already html encoded (the ampersand is not encoded again).
    /// The square brackets are encoded too, because the custom BB codes with a module are rendered in the finished
    /// html (also inside of an attribute), and the first character of the placeholders of the
    /// <see cref="ReplaceBlocksCollection"/>, so no html is put into the attribute later.
    /// </summary>
    /// <param name="value">
    /// The value.
    /// </param>
    /// <returns>
    /// The encoded value.
    /// </returns>
    public static string EncodeAttribute(string value)
    {
        var result = new StringBuilder(value.Length);

        foreach (var c in value)
        {
            if (c is '"' or '\'' or '<' or '>' or '[' or ']' or '÷')
            {
                result.Append("&#").Append((int)c).Append(';');
            }
            else
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Reads the next character of the html.
    /// </summary>
    /// <param name="c">The character.</param>
    /// <param name="inTag">Whether the position is inside of a tag.</param>
    /// <param name="quote">The quote character of the current attribute value, or <c>\0</c>.</param>
    private static void ReadChar(char c, ref bool inTag, ref char quote)
    {
        if (!inTag)
        {
            inTag = c == '<';
        }
        else if (quote != '\0')
        {
            if (c == quote)
            {
                quote = '\0';
            }
        }
        else if (c is '"' or '\'')
        {
            quote = c;
        }
        else if (c == '>')
        {
            inTag = false;
        }
    }
}
