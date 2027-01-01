/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;

/// <summary>
/// Finds, removes and encodes BB codes in message texts.
/// </summary>
public static partial class BBCodeHelper
{
    /// <summary>
    /// The BBCode extensions the forum itself needs: the attachments of the posts ([attach], inserted by the
    /// editor), the embedded media ([media], the media button of the editor), the member links of the mentions
    /// ([userlink], @ in the editor) and the album images ([albumimg]).
    /// They can't be deleted.
    /// </summary>
    public static readonly IReadOnlyList<string> RequiredExtensions = ["ATTACH", "MEDIA", "USERLINK", "ALBUMIMG"];

    /// <summary>
    /// Is the BBCode extension one the forum itself needs (it can't be deleted)?
    /// </summary>
    /// <param name="name">The name of the extension.</param>
    /// <returns>True if the forum needs it.</returns>
    public static bool IsRequiredExtension(string name)
    {
        return name != null && RequiredExtensions.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Finds the names of the users quoted in the text (<c>[quote=name;messageId]...[/quote]</c>).
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <returns>
    /// The names of the quoted users, as written in the quotes.
    /// </returns>
    public static List<string> FindUserQuoting(string text)
    {
        var mentions = Regex.Matches(
            text,
            @"\[quote\=(?<user>.+?);(?<messageId>.+?)\](?<inner>.+?)\[\/quote\]",
            RegexOptions.Singleline,
            Constants.RegexTimeout);

        return [.. (from Match match in mentions select match.Groups["user"].Value)];
    }

    /// <summary>
    /// Finds the names of the users mentioned in the text (<c>@[userlink]name[/userlink]</c>).
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <returns>
    /// The names of the mentioned users.
    /// </returns>
    public static List<string> FindMentions(string text)
    {
        var mentions = Regex.Matches(text, @"@\[userlink\](?<inner>.+?)\[\/userlink\]", RegexOptions.IgnoreCase,
            Constants.RegexTimeout);

        return [.. (from Match match in mentions select match.Groups["inner"].Value)];
    }

    /// <summary>
    /// Removes everything in square brackets (the BB code tags) from the text.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <returns>
    /// The text without the BB code tags.
    /// </returns>
    public static string StripBBCode(string text)
    {
        return Regex.Replace(text, @"\[(.|\n)*?\]", string.Empty, RegexOptions.None, Constants.RegexTimeout);
    }

    /// <summary>
    /// Removes the BB code tags from the text like <see cref="StripBBCode"/>, but keeps the addresses of links and
    /// images (<c>[url=address]text[/url]</c>): the spam check has to see them.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text without the tags.</returns>
    public static string StripBBCodeKeepLinks(string text)
    {
        // a link with its address as text stays one link
        return StripBBCode(
            LinkTagRegex().Replace(
                text,
                match => match.Groups["text"].Value.Trim() == match.Groups["address"].Value.Trim()
                             ? $" {match.Groups["address"].Value} "
                             : $" {match.Groups["address"].Value} {match.Groups["text"].Value}"));
    }

    /// <summary>
    /// HTML encodes the content of the code blocks (<c>[code]...[/code]</c> and <c>[code=language]...[/code]</c>);
    /// the text outside of them is kept.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <returns>
    /// The text with the encoded code blocks.
    /// </returns>
    public static string EncodeCodeBlocks(string text)
    {
        return CodeBlockRegex().Replace(
            text,
            match => $"{match.Groups["open"].Value}{HttpUtility.HtmlEncode(match.Groups["inner"].Value)}[/code]");
    }

    /// <summary>
    /// HTML decodes the content of the code blocks (<c>[code]...[/code]</c> and <c>[code=language]...[/code]</c>),
    /// the reverse of <see cref="EncodeCodeBlocks"/>; the text outside of them is kept.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <returns>
    /// The text with the decoded code blocks.
    /// </returns>
    public static string DecodeCodeBlocks(string text)
    {
        return CodeBlockRegex().Replace(
            text,
            match => $"{match.Groups["open"].Value}{HttpUtility.HtmlDecode(match.Groups["inner"].Value)}[/code]");
    }

    /// <summary>
    /// Regex for a link or an image with the address in the tag.
    /// </summary>
    /// <returns>Regex.</returns>
    [GeneratedRegex(
        @"\[(?<tag>url|img)=(?<quote>""?)(?<address>[^\]""]+)\k<quote>\](?<text>.*?)\[/\k<tag>\]",
        RegexOptions.IgnoreCase | RegexOptions.Singleline,
        2000)]
    private static partial Regex LinkTagRegex();

    /// <summary>
    /// Regex for the code block: the opening tag (with the language) and the content up to the closing tag.
    /// </summary>
    /// <returns>Regex.</returns>
    [GeneratedRegex(@"(?<open>\[code(=[^\]]*)?\])(?<inner>.*?)\[/code\]", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex CodeBlockRegex();
}