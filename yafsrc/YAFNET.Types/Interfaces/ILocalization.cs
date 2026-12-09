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

namespace YAF.Types.Interfaces;

using System.Collections.Generic;
using System.Globalization;

using YAF.Types.Objects.Language;

/// <summary>
/// Gives access to the texts of the language of the current user (the language files in the <c>languages</c> folder).
/// </summary>
public interface ILocalization
{
    /// <summary>
    ///   Gets the culture of the loaded language (loads the translation if needed).
    /// </summary>
    CultureInfo Culture { get; }

    /// <summary>
    ///   Gets the two letter ISO code of the language (e.g. <c>en</c>).
    /// </summary>
    string LanguageCode { get; }

    /// <summary>
    ///   Gets the file name (lower case) of the loaded language file (e.g. <c>english.json</c>).
    /// </summary>
    string LanguageFileName { get; }

    /// <summary>
    ///   Gets or sets the page (section) of the language file that is used for the texts without a page.
    /// </summary>
    string TransPage { get; set; }

    /// <summary>
    ///   Gets a value indicating whether the language file is loaded.
    /// </summary>
    bool TranslationLoaded { get; }

    /// <summary>
    /// Formats date using given formatting string and current culture.
    /// </summary>
    /// <param name="format">
    /// Format string.
    /// </param>
    /// <param name="date">
    /// Date to format.
    /// </param>
    /// <returns>
    /// Formatted string.
    /// </returns>
    /// <remarks>
    /// If current localization culture is neutral, it's not used in formatting.
    /// </remarks>
    string FormatDateTime(string format, DateTime date);

    /// <summary>
    /// Formats string using current culture.
    /// </summary>
    /// <param name="format">
    /// Format string.
    /// </param>
    /// <param name="args">
    /// Parameters used in format string.
    /// </param>
    /// <returns>
    /// Formatted string.
    /// </returns>
    /// <remarks>
    /// If current localization culture is neutral, it's not used in formatting.
    /// </remarks>
    string FormatString(string format, params object[] args);

    /// <summary>
    /// Gets the resources (texts) of a page of the language file that match the predicate.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="predicate">
    /// The filter of the resources.
    /// </param>
    /// <returns>
    /// The matching resources.
    /// </returns>
    IEnumerable<Resource> GetNodesUsingQuery(
        string page, Func<Resource, bool> predicate);

    /// <summary>
    /// Gets the text of the tag from the page <see cref="TransPage"/>.
    /// </summary>
    /// <param name="text">
    /// The tag.
    /// </param>
    /// <returns>
    /// The localized text (see <see cref="GetText(string, string)"/>).
    /// </returns>
    string GetText(string text);

    /// <summary>
    /// Gets the text of a page and tag. <c>[b]</c> and <c>[br]</c> are replaced with HTML. A text that is missing in
    /// the language is taken from the English language file and put in square brackets; a text that is missing there
    /// too is returned as <c>[PAGE.TAG]</c> and logged.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <returns>
    /// The localized text.
    /// </returns>
    string GetText(string page, string tag);

    /// <summary>
    /// Gets the text of a page and tag from another language file (e.g. for an email in the language of the receiver).
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <param name="languageFile">
    /// The language file, or empty to use the current language.
    /// </param>
    /// <returns>
    /// The localized text.
    /// </returns>
    string GetText(string page, string tag, string languageFile);

    /// <summary>
    /// Gets the text of the tag from the page <see cref="TransPage"/>, encoded for an HTML attribute.
    /// </summary>
    /// <param name="text">
    /// The tag.
    /// </param>
    /// <returns>
    /// The encoded localized text.
    /// </returns>
    string GetAttributeText(string text);

    /// <summary>
    /// Gets the text of a page and tag, encoded for an HTML attribute.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <returns>
    /// The encoded localized text.
    /// </returns>
    string GetAttributeText(string page, string tag);

    /// <summary>
    /// Checks if the text exists in the language or in the English language file.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <returns>
    /// <c>true</c> if the text exists and is not empty.
    /// </returns>
    bool GetTextExists(string page, string tag);

    /// <summary>
    /// Gets the text as it is in the language file: [b], [br] and [noparse] are not replaced
    /// (e.g. for the BB code examples of the help), or null if there is no such text.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <returns>
    /// The text.
    /// </returns>
    string GetRawText(string page, string tag);

    /// <summary>
    /// Gets the text of the tag from the page <see cref="TransPage"/> and formats it with the arguments. A placeholder
    /// without an argument is replaced with an <c>[INVALID: ...]</c> marker instead of throwing.
    /// </summary>
    /// <param name="text">
    /// The tag.
    /// </param>
    /// <param name="args">
    /// The format arguments.
    /// </param>
    /// <returns>
    /// The formatted localized text.
    /// </returns>
    string GetTextFormatted(string text, params object[] args);

    /// <summary>
    /// Loads the language file, if no language is loaded yet.
    /// </summary>
    /// <param name="fileName">
    /// The file name of the language file (e.g. <c>english.json</c>).
    /// </param>
    /// <returns>
    /// The culture of the loaded language.
    /// </returns>
    CultureInfo LoadTranslation(string fileName);

    /// <summary>
    /// Loads the language of the current user (or of the board, or English), if no language is loaded yet.
    /// </summary>
    /// <returns>
    /// The culture of the loaded language.
    /// </returns>
    CultureInfo LoadTranslation();

    /// <summary>
    /// Loads a language file (without making it the current language).
    /// </summary>
    /// <param name="fileName">
    /// The path of the language file.
    /// </param>
    /// <returns>
    /// The content of the language file.
    /// </returns>
    LanguageResource LoadLanguageFile(string fileName);
}