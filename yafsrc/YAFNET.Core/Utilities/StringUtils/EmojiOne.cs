//  The MIT License (MIT)
//  Copyright (c) 2016 Linus Birgerstam
//
//  Permission is hereby granted, free of charge, to any person obtaining a copy of
//  this software and associated documentation files (the "Software"), to deal in
//  the Software without restriction, including without limitation the rights to
//  use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies
//  of the Software, and to permit persons to whom the Software is furnished to do
//  so, subject to the following conditions:
//
//  The above copyright notice and this permission notice shall be included in all
//  copies or substantial portions of the Software.
//
//  THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
//  IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
//  FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
//  AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
//  LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
//  OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
//  SOFTWARE.

namespace YAF.Core.Utilities.StringUtils;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// Helper class for converting Emoji to different formats.
/// </summary>
public static partial class EmojiOne
{
    /// <summary>
    /// The regex of the short names (built once: the pattern has all short names, the cache of
    /// <see cref="Regex.Replace(string, string, MatchEvaluator, RegexOptions, TimeSpan)"/> has only 15 entries and
    /// the pattern was parsed again for most of the messages of a page).
    /// </summary>
    private static readonly Regex ShortNameRegex = new(
        $"{IGNORE_PATTERN}|{SHORTNAME_PATTERN}",
        RegexOptions.IgnoreCase,
        Constants.RegexTimeout);

    /// <summary>
    /// The regex of the ascii emoji (built once).
    /// </summary>
    private static readonly Regex AsciiRegex = new(
        $"{IGNORE_PATTERN}|{ASCII_PATTERN}",
        RegexOptions.IgnoreCase,
        TimeSpan.FromMilliseconds(300));

    /// <summary>
    /// Converts short name emojis (e.g. <c>:smile:</c>) to unicode, useful for sending emojis back to mobile devices.
    /// </summary>
    /// <param name="str">The input string</param>
    /// <param name="ascii"><c>true</c> to also convert ascii emoji in the input string to unicode.</param>
    /// <returns>A string with unicode replacements</returns>
    public static string ShortNameToUnicode(string str, bool ascii = false)
    {
        if (str != null)
        {
            str = ShortNameRegex.Replace(str, ShortNameToUnicodeCallback);
        }

        if (ascii)
        {
            str = AsciiToUnicode(str);
        }

        return str;
    }

    /// <summary>
    /// Converts ascii emoji to unicode, e.g. :) -&gt; 😄
    /// </summary>
    /// <param name="str">The string.</param>
    /// <returns>
    /// Returns the converted string
    /// </returns>
    public static string AsciiToUnicode(string str)
    {
        if (str != null)
        {
            str = AsciiRegex.Replace(str, AsciiToUnicodeCallback);
        }

        return str;
    }

    /// <summary>
    /// Converts a matched ascii emoji to unicode.
    /// </summary>
    /// <param name="match">The match.</param>
    /// <returns>The unicode emoji, or the match if it is no known ascii emoji.</returns>
    private static string AsciiToUnicodeCallback(Match match)
    {
        // check if the emoji exists in our dictionaries
        var ascii = match.Value;

        return ASCII_TO_CODEPOINT.TryGetValue(ascii, out var value) ? ToUnicode(value) : match.Value;

        // we didn't find a replacement so just return the entire match
    }

    /// <summary>
    /// Converts a matched short name to unicode.
    /// </summary>
    /// <param name="match">The match.</param>
    /// <returns>The unicode emoji, or the match if it is no known short name.</returns>
    private static string ShortNameToUnicodeCallback(Match match)
    {
        // check if the emoji exists in our dictionaries
        var shortName = match.Value;

        return SHORTNAME_TO_CODEPOINT.TryGetValue(shortName, out var value)
            ? ToUnicode(value)
            : match.Value;

        // we didn't find a replacement so just return the entire match
    }

    /// <summary>
    /// Converts unicode characters to their code points (hexadecimal, lower case, separated by <c>-</c>).
    /// </summary>
    /// <param name="unicode">The unicode.</param>
    /// <returns>
    /// The code points, e.g. <c>1f600</c>
    /// </returns>
    internal static string ToCodePoint(string unicode)
    {
        var codepoint = new StringBuilder();
        for (var i = 0; i < unicode.Length; i += char.IsSurrogatePair(unicode, i) ? 2 : 1)
        {
            if (i > 0)
            {
                codepoint.Append('-');
            }

            codepoint.Append($"{char.ConvertToUtf32(unicode, i):X4}");
        }

        return codepoint.ToString().ToLower();
    }

    /// <summary>
    /// Converts code points (hexadecimal, separated by <c>-</c>) to unicode characters.
    /// </summary>
    /// <param name="codepoint">The codepoint.</param>
    /// <returns>The unicode characters.</returns>
    internal static string ToUnicode(string codepoint)
    {
        // every part of a sequence (e.g. "26f9-1f3fb", person + skin tone) is converted,
        // characters inside and outside the basic plane alike
        return string.Concat(
            codepoint.Split('-').Select(part => char.ConvertFromUtf32(Convert.ToInt32(part, 16))));
    }
}