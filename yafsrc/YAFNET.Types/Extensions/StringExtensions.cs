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

namespace YAF.Types.Extensions;

using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Extension methods for strings.
/// </summary>
public static class StringExtensions
{
    /// <param name="str">The string.</param>
    extension(string str)
    {
        /// <summary>
        /// Escapes a string for a JavaScript string literal: backslashes, single quotes and line breaks are escaped,
        /// double quotes are replaced by single quotes.
        /// </summary>
        /// <returns>
        /// The escaped string; the string itself if it is <see langword="null"/>, empty or white space.
        /// </returns>
        public string ToJsString()
        {
            if (!str.IsSet())
            {
                return str;
            }

            str = str.Replace("\\", @"\\");
            str = str.Replace("'", @"\'");
            str = str.Replace("\r", @"\r");
            str = str.Replace("\n", @"\n");
            str = str.Replace("\"", "\'");

            return str;
        }

        /// <summary>
        /// Finds the first occurrence of <paramref name="pattern"/> in the string (ordinal, case-sensitive comparison).
        /// </summary>
        /// <param name="pattern">The text to search for.</param>
        /// <returns>
        /// The zero-based index of the first occurrence, <c>-1</c> if it was not found, <c>0</c> for an empty pattern.
        /// </returns>
        public int FastIndexOf(string pattern)
        {
            switch (pattern.Length)
            {
                case 0:
                    return 0;
                case 1:
                    return str.IndexOf(pattern[0]);
            }

            var limit = str.Length - pattern.Length + 1;
            if (limit < 1)
            {
                return -1;
            }

            // Store the first 2 characters of "pattern"
            var c0 = pattern[0];
            var c1 = pattern[1];

            // Find the first occurrence of the first character
            var first = str.IndexOf(c0, 0, limit);
            while (first != -1)
            {
                // Check if the following character is the same as the 2nd character of "pattern"
                if (str[first + 1] != c1)
                {
                    first = str.IndexOf(c0, ++first, limit - first);
                    continue;
                }

                // Check the rest of "pattern" (starting with the 3rd character)
                var found = true;
                for (var j = 2; j < pattern.Length; j++)
                {
                    if (str[first + j] == pattern[j])
                    {
                        continue;
                    }

                    found = false;
                    break;
                }

                // If the whole word was found, return its index, otherwise try again
                if (found)
                {
                    return first;
                }

                first = str.IndexOf(c0, ++first, limit - first);
            }

            return -1;
        }

        /// <summary>
        /// Runs the action for each character of the string.
        /// </summary>
        /// <param name="forEachAction">The action to run for each character.</param>
        public void ForEachChar(Action<char> forEachAction)
        {
            str.ForEach(forEachAction);
        }

        /// <summary>
        /// Checks whether the string is <see langword="null" />, empty or only white space.
        /// </summary>
        /// <returns>
        /// <see langword="true" /> if the string is <see langword="null" />, empty or only white space.
        /// </returns>
        public bool IsNotSet()
        {
            return string.IsNullOrWhiteSpace(str);
        }

        /// <summary>
        /// Checks whether the string has text other than white space.
        /// </summary>
        /// <returns>
        /// <see langword="true" /> if the string is not <see langword="null" />, not empty and not only white space.
        /// </returns>
        public bool IsSet()
        {
            return !string.IsNullOrWhiteSpace(str);
        }

        /// <summary>
        /// Replaces each run of white space characters (including line breaks) with a single space.
        /// </summary>
        /// <returns>
        /// The string with single spaces; an empty string if the string is not set.
        /// </returns>
        public string RemoveMultipleWhitespace()
        {
            var result = string.Empty;
            if (str.IsNotSet())
            {
                return result;
            }

            var r = new Regex(@"\s+", RegexOptions.None, Constants.Constants.RegexTimeout);
            return r.Replace(str, " ");
        }

        /// <summary>
        /// Encodes the text for a database column of the given length: the text is shortened until the
        /// encoded text fits (an encoded character can be longer than the character, e.g. <c>&amp;amp;</c> or <c>&amp;#252;</c>).
        /// </summary>
        /// <param name="encode">The encode function (e.g. html encode).</param>
        /// <param name="maxLength">The length of the column.</param>
        /// <returns>
        /// The encoded text, <see langword="null" /> for <see langword="null" />.
        /// </returns>
        public string EncodeToLength(Func<string, string> encode, int maxLength)
        {
            if (str is null)
            {
                return null;
            }

            // the encoded text is never shorter than the text
            var text = str.Length > maxLength ? str[..maxLength] : str;

            if (text.Length < str.Length && char.IsHighSurrogate(text[^1]))
            {
                text = text[..^1];
            }

            var encoded = encode(text);

            while (encoded.Length > maxLength)
            {
                // don't split a surrogate pair (e.g. an emoji)
                var cut = text.Length > 1 && char.IsLowSurrogate(text[^1]) ? 2 : 1;

                text = text[..^cut];
                encoded = encode(text);
            }

            return encoded;
        }
    }

    /// <summary>
    /// Joins the items of a sequence to one string, separated by the delimiter.
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="objList">The items.</param>
    /// <param name="delimiter">The delimiter.</param>
    /// <returns>
    /// The delimited string.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="objList"/> is <see langword="null"/>.</exception>
    public static string ToDelimitedString<T>(this IEnumerable<T> objList, string delimiter) where T : IConvertible
    {
        if (objList == null)
        {
            throw new ArgumentNullException(nameof(objList), "objList is null.");
        }

        var sb = new StringBuilder();

        objList.ForEachFirst((x, isFirst) =>
        {
            if (!isFirst)
            {
                // append delimiter if this isn't the first string
                sb.Append(delimiter);
            }

            // append string...
            sb.Append(x);
        });

        return sb.ToString();
    }

    /// <param name="input">
    /// The input.
    /// </param>
    extension(string input)
    {
        /// <summary>
        /// Escapes a string for a regular expression: every character that is no letter, digit, underscore or white space gets a backslash.
        ///   E.g. "[b]Whatever[/b]" will be converted to:
        ///   "\[b\]Whatever\[\/b\]"
        /// </summary>
        /// <returns>
        /// The escaped string.
        /// </returns>
        public string ToRegExString()
        {
            var sb = new StringBuilder();

            input.ForEachChar(c =>
            {
                if (!char.IsWhiteSpace(c) && !char.IsLetterOrDigit(c) && c != '_')
                {
                    sb.Append('\\');
                }

                sb.Append(c);
            });

            return sb.ToString();
        }

        /// <summary>
        /// Truncates a string to the limit (at the last word boundary) and adds <paramref name="cutOfString"/> to the end if truncated.
        /// </summary>
        /// <param name="inputLimit">
        /// The maximum length of the result, including <paramref name="cutOfString"/>.
        /// </param>
        /// <param name="cutOfString">
        /// The text that is added to a truncated string.
        /// </param>
        /// <returns>
        /// The truncated string; <see langword="null"/> if the string is <see langword="null"/>, empty or white space.
        /// </returns>
        public string Truncate(int inputLimit,
            string cutOfString = "...")
        {
            var output = input;

            if (input.IsNotSet())
            {
                return null;
            }

            var limit = inputLimit - cutOfString.Length;

            // Check if the string is longer than the allowed amount
            // otherwise do nothing
            if (output.Length <= limit || limit <= 0)
            {
                return output;
            }

            // cut the string down to the maximum number of characters
            output = output[..limit];

            // Check if the space right after the truncate point
            // was a space. if not, we are in the middle of a word and
            // need to cut out the rest of it
            if (input.Substring(output.Length, 1) != " ")
            {
                var lastSpace = output.LastIndexOf(' ');

                // if we found a space then, cut back to that space
                if (lastSpace != -1)
                {
                    output = output[..lastSpace];
                }
            }

            // Finally, add the cut-off string...
            output += cutOfString;

            return output;
        }

        /// <summary>
        /// Determines whether the file name ends with an image extension (png, gif, jpeg, jpg, bmp, webp or svg, case-insensitive).
        /// </summary>
        /// <returns><see langword="true"/> if the name ends with an image extension.</returns>
        public bool IsImageName()
        {
            return input.EndsWith("png", StringComparison.InvariantCultureIgnoreCase)
                   || input.EndsWith("gif", StringComparison.InvariantCultureIgnoreCase)
                   || input.EndsWith("jpeg", StringComparison.InvariantCultureIgnoreCase)
                   || input.EndsWith("jpg", StringComparison.InvariantCultureIgnoreCase)
                   || input.EndsWith("bmp", StringComparison.InvariantCultureIgnoreCase)
                   || input.EndsWith("webp", StringComparison.InvariantCultureIgnoreCase)
                   || input.EndsWith("svg", StringComparison.InvariantCultureIgnoreCase);
        }

        /// <summary>
        /// Replaces the Persian digits (۰ to ۹) with the digits 0 to 9.
        /// </summary>
        /// <returns>
        /// The string with Latin digits.
        /// </returns>
        public string PersianNumberToEnglish()
        {
            var lettersDictionary = new Dictionary<string, string>
            {
                ["۰"] = "0",
                ["۱"] = "1",
                ["۲"] = "2",
                ["۳"] = "3",
                ["۴"] = "4",
                ["۵"] = "5",
                ["۶"] = "6",
                ["۷"] = "7",
                ["۸"] = "8",
                ["۹"] = "9"
            };

            return lettersDictionary.Aggregate(input, (current, item) => current.Replace(item.Key, item.Value));
        }

        /// <summary>
        /// Converts an integer number (as string) to a <see cref="Guid"/>: the first four bytes are the bytes of the number, the rest are zero.
        /// </summary>
        /// <returns>
        /// The <see cref="Guid"/> of the number.
        /// </returns>
        public Guid ToGuid()
        {
            var bytes = new byte[16];
            BitConverter.GetBytes(input.ToType<int>()).CopyTo(bytes, 0);
            return new Guid(bytes);
        }

        /// <summary>
        /// Formats the string with the arguments, like <see cref="string.Format(string, object[])"/>.
        /// </summary>
        /// <param name="args">The arguments.</param>
        /// <returns>The formatted string.</returns>
        public string FormatWith(params object[] args)
        {
            return string.Format(input, args);
        }

        /// <summary>
        /// Checks whether the string starts with <paramref name="startsWith"/> (ordinal, case-insensitive).
        /// </summary>
        /// <param name="startsWith">The start to look for.</param>
        /// <returns><see langword="true"/> if the string starts with <paramref name="startsWith"/>; <see langword="false"/> if not or if the string is <see langword="null"/>.</returns>
        public bool StartsWithIgnoreCase(string startsWith)
        {
            return input != null
                   && input.StartsWith(startsWith, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// The slash and the backslash.
    /// </summary>
    private readonly static char[] Slashes = ['/', '\\'];

    /// <param name="path">The path.</param>
    extension(string path)
    {
        /// <summary>
        /// Removes the trailing <paramref name="chars"/>, without allocating a new string if the path doesn't end with one of them.
        /// </summary>
        /// <param name="chars">The characters to remove.</param>
        /// <returns>The path without the trailing characters.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)] //only trim/allocate if need to
        private string TrimEndIf(char[] chars)
        {
            if (string.IsNullOrEmpty(path) || chars == null || chars.Length == 0)
            {
                return path;
            }

            var lastChar = path[^1];
            return chars.Exists(c => c == lastChar) ? path.TrimEnd(chars) : path;
        }

        /// <summary>
        /// Combines the path with another path, joined by exactly one <c>/</c> (trailing slashes and backslashes of the path are removed).
        /// </summary>
        /// <param name="otherPath">The other path.</param>
        /// <returns>The combined path; the path itself if <paramref name="otherPath"/> is empty.</returns>
        public string CombineWith(string otherPath)
        {
            path ??= "";
            if (string.IsNullOrEmpty(otherPath))
            {
                return path;
            }

            var startPath = path.TrimEndIf(Slashes);
            return startPath + (otherPath[0] == '/' ? otherPath : "/" + otherPath);
        }

        /// <summary>
        /// Converts a string to a list using delimiter.
        /// </summary>
        /// <param name="delimiter">
        /// value that delineates the string
        /// </param>
        /// <returns>
        /// list of strings
        /// </returns>
        public List<string> StringToList(char delimiter)
        {
            return path.StringToList(delimiter, []);
        }

        /// <summary>
        /// Converts a string to a list using delimiter.
        /// </summary>
        /// <param name="delimiter">
        /// value that delineates the string
        /// </param>
        /// <param name="exclude">
        /// items to exclude from list
        /// </param>
        /// <returns>
        /// list of strings
        /// </returns>
        public List<string> StringToList(char delimiter, List<string> exclude)
        {
            ArgumentNullException.ThrowIfNull(path);
            ArgumentNullException.ThrowIfNull(exclude);

            var list = path.Split(delimiter).ToList();

            list.RemoveAll(exclude.Contains);
            list.Remove(delimiter.ToString());

            return list;
        }

        /// <summary>
        /// Appends the trailing slash to a string if the string does not already contain it.
        /// </summary>
        /// <returns>The string, ending with <c>/</c>.</returns>
        public string AppendTrailingSlash()
        {
            return !path.EndsWith('/') ? $"{path}/" : path;
        }
    }
}