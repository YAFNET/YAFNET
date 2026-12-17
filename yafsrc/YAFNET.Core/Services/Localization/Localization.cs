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

namespace YAF.Core.Services.Localization;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;

using Microsoft.Extensions.Logging;


using YAF.Types.Objects.Language;

/// <summary>
/// The texts of the forum in the language of the current user (or of the board). A text that is not translated
/// is taken from the English language file and shown in brackets, a missing text is logged and shown as
/// <c>[PAGE.TAG]</c>.
/// </summary>
public class Localization : ILocalization
{
    /// <summary>
    /// Finds the <c>[b]</c> tags that are not inside <c>[noparse]</c>.
    /// </summary>
    private readonly static Regex BeginNoParseRegex = new(
        @"(?<!\[noparse\])(?<inner>\[b\])",
        RegexOptions.Compiled,
        Constants.RegexTimeout);

    /// <summary>
    /// Finds the <c>[/b]</c> tags that are not inside <c>[noparse]</c>.
    /// </summary>
    private readonly static Regex EndNoParseRegex = new(
        @"(?<inner>\[/b\])(?!\[/noparse\])",
        RegexOptions.Compiled,
        Constants.RegexTimeout);

    /// <summary>
    ///   The culture of the loaded language file.
    /// </summary>
    private CultureInfo culture;

    /// <summary>
    ///   The texts of the English language file, if another language is loaded.
    /// </summary>
    private Localizer defaultLocale;

    /// <summary>
    ///   The texts of the loaded language file.
    /// </summary>
    private Localizer localizer;

    /// <summary>
    /// Initializes a new instance of the <see cref="Localization"/> class.
    /// </summary>
    public Localization()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Localization"/> class.
    /// </summary>
    /// <param name="transPage">
    /// The default page of the language file (<see cref="TransPage"/>).
    /// </param>
    public Localization(string transPage)
        : this()
    {
        this.TransPage = transPage;
    }

    /// <summary>
    ///   Gets the culture of the language, the language file is loaded on the first access.
    /// </summary>
    public CultureInfo Culture
    {
        get
        {
            if (this.culture != null)
            {
                return this.culture;
            }

            if (this.localizer != null)
            {
                return CultureInfo.CurrentCulture;
            }

            this.culture = this.LoadTranslation();

            return this.culture;

            // fall back to current culture if there is some error
        }
    }

    /// <summary>
    ///   Gets the two letter ISO code of the language.
    /// </summary>
    public string LanguageCode =>
        this.localizer != null
            ? this.localizer.CurrentCulture.TwoLetterISOLanguageName
            : this.LoadTranslation().TwoLetterISOLanguageName;

    /// <summary>
    ///   Gets the file name of the loaded language file (lower case).
    /// </summary>
    public string LanguageFileName { get; private set; }

    /// <summary>
    ///   Gets or sets the default page of the language file, used by the methods without a page.
    /// </summary>
    public string TransPage { get; set; }

    /// <summary>
    ///   Gets a value indicating whether the language file is loaded.
    /// </summary>
    public bool TranslationLoaded => this.localizer != null;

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
    public string FormatDateTime(string format, DateTime date)
    {
        return this.Culture.IsNeutralCulture ? date.ToString(format) : date.ToString(format, this.Culture);
    }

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
    public string FormatString(string format, params object[] args)
    {
        return this.Culture.IsNeutralCulture ? string.Format(format, args) : string.Format(this.Culture, format, args);
    }

    /// <summary>
    /// Gets the texts of a page of the language file that match a condition (of all pages if the page doesn't exist).
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="predicate">
    /// The condition.
    /// </param>
    /// <returns>
    /// The matching texts.
    /// </returns>
    public IEnumerable<Resource> GetNodesUsingQuery(
        string page,
        Func<Resource, bool> predicate)
    {
        this.LoadTranslation();

        return this.localizer.GetNodesUsingQuery(page, predicate);
    }

    /// <summary>
    /// Gets a text of the default page (<see cref="TransPage"/>), encoded for an HTML attribute.
    /// </summary>
    /// <param name="text">
    /// The tag of the text.
    /// </param>
    /// <returns>
    /// The encoded text.
    /// </returns>
    public string GetAttributeText(string text)
    {
        return HttpUtility.HtmlAttributeEncode(this.GetText(text));
    }

    /// <summary>
    /// Gets a text, encoded for an HTML attribute.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>
    /// The encoded text.
    /// </returns>
    public string GetAttributeText(string page, string tag)
    {
        return HttpUtility.HtmlAttributeEncode(this.GetText(page, tag));
    }

    /// <summary>
    /// Gets a text of the default page (<see cref="TransPage"/>).
    /// </summary>
    /// <param name="text">
    /// The tag of the text.
    /// </param>
    /// <returns>
    /// The text, see <see cref="GetText(string, string)"/>.
    /// </returns>
    public string GetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return this.GetText(this.TransPage, text);
    }

    /// <summary>
    /// Gets a text. <c>[b]</c> and <c>[br]</c> are replaced by HTML (not inside <c>[noparse]</c>) and the
    /// <c>[noparse]</c> tags are removed.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>
    /// The text; the English text in brackets if it is not translated; <c>[PAGE.TAG]</c> if it is missing (it is logged).
    /// </returns>
    public string GetText(string page, string tag)
    {
        var localizedText = this.GetLocalizedTextInternal(page, tag);

        if (localizedText == null)
        {
#if !DEBUG
                string filename;

                if (BoardContext.Current.PageIsNull() || BoardContext.Current.PageUser.LanguageFile.IsNotSet()
                    || !BoardContext.Current.BoardSettings.AllowUserLanguage)
                {
                    filename = BoardContext.Current.IsGuest
                                   ? UserHelper.GetGuestUserLanguageFile()
                                   : BoardContext.Current.BoardSettings.Language;
                }
                else
                {
                    filename = BoardContext.Current.IsGuest
                                   ? UserHelper.GetGuestUserLanguageFile()
                                   : BoardContext.Current.PageUser.LanguageFile;

                }

                if (filename.IsNotSet())
                {
                    filename = "english.json";
                }

                BoardContext.Current.Get<IDataCache>().Remove($"Localizer.{filename}");
#endif
            BoardContext.Current.Get<ILogger<Localization>>()
                .Log(
                    BoardContext.Current.PageUserID,
                    $"{page.ToLower()}",
                    $"Missing Translation For {page.ToUpper()}.{tag.ToUpper()}");

            return $"[{page.ToUpper()}.{tag.ToUpper()}]";
        }

        // most texts have no tags: the regular expressions cost a fifth of the time of a page
        if (!localizedText.Contains('['))
        {
            return localizedText;
        }

        localizedText = BeginNoParseRegex.Replace(localizedText, "<strong>");
        localizedText = EndNoParseRegex.Replace(localizedText, "</strong>");

        localizedText = localizedText.Replace("[br]", "<br />");

        localizedText = localizedText.Replace("[noparse]", string.Empty);
        localizedText = localizedText.Replace("[/noparse]", string.Empty);

        return localizedText;
    }

    /// <summary>
    /// Gets a text in a specific language (e.g. for an email to another user).
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <param name="languageFile">
    /// The language file; empty for the current language.
    /// </param>
    /// <returns>
    /// The text; <c>[PAGE.TAG]</c> if it is missing.
    /// </returns>
    public string GetText(string page, string tag, string languageFile)
    {
        string localizedText;

        if (languageFile.IsSet())
        {
            var localization = new Localization();
            localization.LoadTranslation(languageFile);
            localizedText = localization.GetText(page, tag);
        }
        else
        {
            localizedText = this.GetLocalizedTextInternal(page, tag);
        }

        if (localizedText == null)
        {
#if !DEBUG
                string filename;

                if (languageFile.IsSet())
                {
                    filename = languageFile;
                }
                else
                {
                    if (BoardContext.Current.PageIsNull() || BoardContext.Current.PageUser.LanguageFile.IsNotSet()
                        || !BoardContext.Current.BoardSettings.AllowUserLanguage)
                    {
                        filename = BoardContext.Current.IsGuest
                                       ? UserHelper.GetGuestUserLanguageFile()
                                       : BoardContext.Current.BoardSettings.Language;
                    }
                    else
                    {
                        filename = BoardContext.Current.IsGuest
                                       ? UserHelper.GetGuestUserLanguageFile()
                                       : BoardContext.Current.PageUser.LanguageFile;
                    }
                }


                if (filename == string.Empty)
                {
                    filename = "english.json";
                }

                BoardContext.Current.Get<IDataCache>().Remove($"Localizer.{filename}");
#endif
            BoardContext.Current.Get<ILogger<Localization>>().Log(
                BoardContext.Current.PageUserID,
                $"{page.ToLower()}.ascx",
                $"Missing Translation For {page.ToUpper()}.{tag.ToUpper()}");

            return $"[{page.ToUpper()}.{tag.ToUpper()}]";
        }

        localizedText = localizedText.Replace("[b]", "<b>");
        localizedText = localizedText.Replace("[/b]", "</b>");

        return localizedText;
    }

    /// <summary>
    /// Checks if a text exists (in the current language or in English).
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the text exists and is not empty.
    /// </returns>
    public bool GetTextExists(string page, string tag)
    {
        return this.GetLocalizedTextInternal(page, tag).IsSet();
    }

    /// <summary>
    /// Gets the text as it is in the language file: [b], [br] and [noparse] are not replaced.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <returns>
    /// The text (the English text if it is not translated), or <see langword="null"/> if there is no such text.
    /// </returns>
    public string GetRawText(string page, string tag)
    {
        this.LoadTranslation();

        // the localizers are shared by all requests: the page is passed with each text
        var localizedText = this.localizer.GetText(page, tag);

        // the english text if it is not translated (without the brackets GetText adds to it)
        if (localizedText == null && this.defaultLocale != null)
        {
            localizedText = this.defaultLocale.GetText(page, tag);
        }

        return localizedText;
    }

    /// <summary>
    /// Gets a text of the default page (<see cref="TransPage"/>) and formats it with the arguments. A placeholder
    /// without argument (up to <c>{9}</c>) shows an <c>[INVALID: ...]</c> text instead of throwing.
    /// </summary>
    /// <param name="text">
    /// The tag of the text.
    /// </param>
    /// <param name="args">
    /// The format arguments.
    /// </param>
    /// <returns>
    /// The formatted text.
    /// </returns>
    public string GetTextFormatted(string text, params object[] args)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(args);

        var localizedText = this.GetText(this.TransPage, text);

        var arraySize = Math.Max(args.Length, 10);
        var copiedArgs = new object[arraySize];
        args.CopyTo(copiedArgs, 0);

        for (var arrayIndex = args.Length; arrayIndex < arraySize; arrayIndex++)
        {
            copiedArgs[arrayIndex] =
                $"[INVALID: {(this.TransPage.IsNotSet() ? "NULL" : this.TransPage.ToUpper())}.{text.ToUpper()} -- EMPTY PARAM #{arrayIndex}]";
        }

        // run format command...
        localizedText = string.Format(localizedText, copiedArgs);

        return localizedText;
    }

    /// <summary>
    /// Loads a language file (and the English language file for the missing texts), if no language file is loaded yet.
    /// </summary>
    /// <param name="fileName">
    /// The file name of the language file in the languages folder.
    /// </param>
    /// <returns>
    /// The culture of the loaded language.
    /// </returns>
    public CultureInfo LoadTranslation(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        if (this.localizer != null)
        {
            return this.localizer.CurrentCulture;
        }

        var isInstallPage = this.TransPage.IsSet() && this.TransPage.Equals("INSTALL");

#if !DEBUG
        if (BoardContext.Current.Get<IDataCache>().Get($"Localizer.{fileName}") != null)
        {
            this.localizer = BoardContext.Current.Get<IDataCache>().Get($"Localizer.{fileName}") as Localizer;
        }
#endif

        this.localizer = new Localizer(
            Path.Combine(BoardContext.Current.Get<BoardInfo>().WebRootPath, BoardContext.Current.Get<BoardFolders>().Languages, fileName),
            !isInstallPage);

#if !DEBUG
        BoardContext.Current.Get<IDataCache>().Set($"Localizer.{fileName}", this.localizer);
#endif

        // If not using default language load that too
        if (fileName.ToLower() != "english.json" && this.defaultLocale is null)
        {
#if !DEBUG
            if (BoardContext.Current.Get<IDataCache>().Get("DefaultLocale") != null)
            {
                this.defaultLocale = BoardContext.Current.Get<IDataCache>().Get("DefaultLocale") as Localizer;
            }
#endif

            this.defaultLocale = new Localizer(
                Path.Combine(BoardContext.Current.Get<BoardInfo>().WebRootPath, BoardContext.Current.Get<BoardFolders>().Languages, "english.json"),
                !isInstallPage);
#if !DEBUG
            BoardContext.Current.Get<IDataCache>().Set("DefaultLocale", this.defaultLocale);
#endif
        }

        try
        {
            // try to load culture info defined in localization file
            this.culture = this.localizer.CurrentCulture;
        }
        catch
        {
            // if it's wrong, fall back to current culture
            this.culture = CultureInfo.CurrentCulture;
        }

        this.LanguageFileName = fileName.ToLower();

        return this.culture;
    }

    /// <summary>
    /// Loads the language file of the current user, if no language file is loaded yet: on the install pages the
    /// language of the current culture, otherwise the language of the user (if the board allows it), of the
    /// board or of the guests. A missing file is replaced by the language of the board or English.
    /// </summary>
    /// <returns>
    /// The culture of the loaded language.
    /// </returns>
    public CultureInfo LoadTranslation()
    {
        if (this.localizer != null)
        {
            return this.localizer.CurrentCulture;
        }

        string fileName;

        if (this.TransPage == "INSTALL")
        {
            var currentCulture = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;

            var languageFiles = StaticDataHelper.LanguageFiles();

            var languageFile = languageFiles.FirstOrDefault(x =>
                {
                    if (x.CultureTag.Contains('-'))
                    {
                        x.CultureTag = x.CultureTag[..x.CultureTag.IndexOf('-')];
                    }

                    return x.CultureTag == currentCulture;
                });

            fileName = languageFile != null ? languageFile.CultureFile : "english.json";
        }
        else
        {
            if (BoardContext.Current.PageIsNull() || BoardContext.Current.PageUser.LanguageFile.IsNotSet()
                                                  || !BoardContext.Current.BoardSettings.AllowUserLanguage)
            {
                fileName = BoardContext.Current.IsGuest
                               ? UserHelper.GetGuestUserLanguageFile()
                               : BoardContext.Current.BoardSettings.Language;
            }
            else
            {
                fileName = BoardContext.Current.IsGuest
                               ? UserHelper.GetGuestUserLanguageFile()
                               : BoardContext.Current.PageUser.LanguageFile;
            }
        }

        fileName ??= "english.json";

        // a language file that does not exist (anymore, e.g. a removed language) must not break the pages
        if (!LanguageFileExists(fileName))
        {
            fileName = LanguageFileExists(BoardContext.Current.BoardSettings.Language)
                           ? BoardContext.Current.BoardSettings.Language
                           : "english.json";
        }

        return this.LoadTranslation(fileName);
    }

    /// <summary>
    /// Checks if the language file exists in the languages folder.
    /// </summary>
    /// <param name="fileName">The file name.</param>
    /// <returns><see langword="true"/> if the file exists.</returns>
    private static bool LanguageFileExists(string fileName)
    {
        return fileName.IsSet() && File.Exists(
                   Path.Combine(
                       BoardContext.Current.Get<BoardInfo>().WebRootPath,
                       BoardContext.Current.Get<BoardFolders>().Languages,
                       fileName));
    }

    /// <summary>
    /// Reads a language file (json; an <c>.xml</c> extension is replaced by <c>.json</c>).
    /// </summary>
    /// <param name="fileName">The full path of the language file.</param>
    /// <returns>
    /// The texts of the language file.
    /// </returns>
    public LanguageResource LoadLanguageFile(string fileName)
    {
        return LanguageJson.Load(fileName.Replace(".xml", ".json"));
    }

    /// <summary>
    /// Gets a text of the loaded language, or the English text in brackets if it is not translated.
    /// </summary>
    /// <param name="page">
    /// The page.
    /// </param>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <returns>
    /// The text, or <see langword="null"/> if it is missing.
    /// </returns>
    protected string GetLocalizedTextInternal(string page, string tag)
    {
        this.LoadTranslation();

        // the localizers are shared by all requests: the page is passed with each text
        var localizedText = this.localizer.GetText(page, tag);

        // If not default language, try to use that instead
        if (localizedText != null || this.defaultLocale == null)
        {
            return localizedText;
        }

        localizedText = this.defaultLocale.GetText(page, tag);

        if (localizedText != null)
        {
            localizedText = $"{'['}{localizedText}{']'}";
        }

        return localizedText;
    }
}