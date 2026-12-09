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

namespace YAF.Core.Helpers;

using System;
using System.Text.RegularExpressions;
using System.Web;

/// <summary>
/// Creates the slugs (the names in the urls) of topics, forums, categories and users.
/// </summary>
public static class UrlRewriteHelper
{
    /// <summary>
    /// The maximum length of a slug.
    /// </summary>
    private const int MaxSlugLength = 80;

    /// <summary>
    /// Creates the slug of a name for the url, by the url rewriting mode of the configuration (<c>Unicode</c> keeps
    /// the letters of all languages, <c>Translit</c> transliterates them to ASCII, the default removes the
    /// non-ASCII characters).
    /// </summary>
    /// <param name="inputString">The input String.</param>
    /// <returns>
    /// The slug in lower case, <c>default</c> if nothing is left.
    /// </returns>
    public static string CleanStringForUrl(string inputString)
    {
        ArgumentNullException.ThrowIfNull(inputString);

        var sb = new StringBuilder();

        // fix ampersand...
        inputString = inputString.Replace(" & ", " and ").Replace("ـ", string.Empty);

        // trim...
        inputString = Config.UrlRewritingMode == "Unicode"
                          ? HttpUtility.UrlDecode(inputString.Trim())
                          : HttpUtility.HtmlDecode(inputString.Trim());

        inputString = Regex.Replace(inputString, @"\p{Cs}", string.Empty, RegexOptions.None, Constants.RegexTimeout);

        // normalize the Unicode
        inputString = inputString.Normalize(NormalizationForm.FormD);

        return Config.UrlRewritingMode switch
        {
            "Unicode" => FormatUnicode(inputString, sb),
            "Translit" => FormatTranslit(inputString, sb),
            _ => FormatDefault(inputString, sb)
        };
    }

    /// <summary>
    /// Finishes a slug: lowercase, without repeated or outer dashes, and
    /// not longer than <see cref="MaxSlugLength"/> (cut at the end of a word if possible).
    /// </summary>
    /// <param name="slug">The formatted text.</param>
    /// <returns>The slug.</returns>
    private static string FinishSlug(string slug)
    {
        slug = Regex.Replace(slug, "-{2,}", "-", RegexOptions.None, Constants.RegexTimeout)
            .Trim('-')
            .ToLowerInvariant();

        if (slug.Length > MaxSlugLength)
        {
            slug = slug[..MaxSlugLength];

            var lastDash = slug.LastIndexOf('-');

            slug = lastDash > 0 ? slug[..lastDash] : slug;
        }

        return slug.Length.Equals(0) ? "default" : slug;
    }

    /// <summary>
    /// Creates the slug with ASCII characters only: white space and punctuation become dashes, other characters
    /// are removed.
    /// </summary>
    /// <param name="inputString">The input string.</param>
    /// <param name="sb">The string builder the slug is written to.</param>
    /// <returns>The slug.</returns>
    private static string FormatDefault(string inputString, StringBuilder sb)
    {
        inputString.ForEach(
            currentChar =>
                {
                    if (char.IsWhiteSpace(currentChar) || char.IsPunctuation(currentChar))
                    {
                        sb.Append('-');
                    }
                    else if (char.GetUnicodeCategory(currentChar) != UnicodeCategory.NonSpacingMark
                             && !char.IsSymbol(currentChar) && currentChar < 128)
                    {
                        sb.Append(currentChar);
                    }
                });

        return FinishSlug(sb.ToString());
    }

    /// <summary>
    /// Creates the slug from the text transliterated to ASCII: white space and punctuation become dashes.
    /// </summary>
    /// <param name="inputString">The input string.</param>
    /// <param name="sb">The string builder the slug is written to.</param>
    /// <returns>The slug.</returns>
    private static string FormatTranslit(string inputString, StringBuilder sb)
    {
        string uniDecode;

        try
        {
            uniDecode = inputString.Unidecode().Replace(" ", "-");
        }
        catch (Exception)
        {
            uniDecode = inputString;
        }

        uniDecode.ForEach(
            currentChar =>
                {
                    if (char.IsWhiteSpace(currentChar) || char.IsPunctuation(currentChar))
                    {
                        sb.Append('-');
                    }
                    else if (char.GetUnicodeCategory(currentChar) != UnicodeCategory.NonSpacingMark
                             && !char.IsSymbol(currentChar))
                    {
                        sb.Append(currentChar);
                    }
                });

        return FinishSlug(sb.ToString());
    }

    /// <summary>
    /// Creates the slug with the letters of all languages: white space and punctuation become dashes, symbols and
    /// combining marks are removed.
    /// </summary>
    /// <param name="inputString">The input string.</param>
    /// <param name="sb">The string builder the slug is written to.</param>
    /// <returns>The slug.</returns>
    private static string FormatUnicode(string inputString, StringBuilder sb)
    {
        inputString.ForEach(
            currentChar =>
                {
                    if (char.IsWhiteSpace(currentChar) || char.IsPunctuation(currentChar))
                    {
                        sb.Append('-');
                    }
                    else if (char.GetUnicodeCategory(currentChar) != UnicodeCategory.NonSpacingMark
                             && !char.IsSymbol(currentChar))
                    {
                        sb.Append(currentChar);
                    }
                });

        return FinishSlug(sb.ToString());
    }
}