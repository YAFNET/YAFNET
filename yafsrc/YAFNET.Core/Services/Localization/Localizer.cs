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

using YAF.Types.Objects.Language;

/// <summary>
/// Reads the texts of a language file (json). The texts are grouped in pages, a text is looked up in the current
/// page first and then in all pages.
/// </summary>
public class Localizer
{
    /// <summary>
    ///   The current page of the language file (upper case).
    /// </summary>
    private string currentPage = string.Empty;

    /// <summary>
    ///   The full path of the language file.
    /// </summary>
    private string fileName;

    /// <summary>
    /// The texts of the language file.
    /// </summary>
    private LanguageResource localizationLanguageResources;

    /// <summary>
    /// Initializes a new instance of the <see cref="Localizer"/> class.
    /// </summary>
    /// <param name="fileName">
    /// The full path of the language file (an <c>.xml</c> extension is replaced by <c>.json</c>).
    /// </param>
    /// <param name="initCulture">
    /// Whether the culture of the board or the user replaces the culture of the file, if it has the same language.
    /// </param>
    public Localizer(string fileName, bool initCulture)
    {
        this.fileName = fileName.Replace(".xml", ".json");
        this.LoadFile();

        if (initCulture)
        {
            this.InitCulture();
        }
    }

    /// <summary>
    ///   Gets the culture of the texts.
    /// </summary>
    public CultureInfo CurrentCulture { get; private set; }

    /// <summary>
    /// Gets the texts that match a condition: of the current page, or of all pages if the current page doesn't exist.
    /// </summary>
    /// <param name="predicate">
    /// The condition.
    /// </param>
    /// <returns>
    /// The matching texts.
    /// </returns>
    public IEnumerable<Resource> GetNodesUsingQuery(
        Func<Resource, bool> predicate)
    {
        var pagePointer =
            this.localizationLanguageResources.Resources.Page.Find(p => p.Name.ToUpper().Equals(this.currentPage));

        return pagePointer != null
                   ? pagePointer.Resource.Where(predicate)
                   : this.localizationLanguageResources.Resources.Page.SelectMany(p => p.Resource).Where(predicate);
    }

    /// <summary>
    /// Gets a text of the current page, or of any page if the current page doesn't have it.
    /// </summary>
    /// <param name="tag">The tag of the text (case insensitive).</param>
    /// <param name="localizedText">The text, or <see langword="null"/> if it is missing or empty.</param>
    public void GetText(string tag, out string localizedText)
    {
        // default the out parameters, null means the text is missing
        localizedText = null;

        tag = tag.ToUpper(CultureInfo.InvariantCulture);

        var pagePointer =
            this.localizationLanguageResources.Resources.Page.Find(p => p.Name.Equals(this.currentPage));

        Resource pageResource = null;

        if (pagePointer != null)
        {
            pageResource = pagePointer.Resource.Find(r => r.Tag.Equals(tag));
        }

        pageResource ??= this.localizationLanguageResources.Resources.Page.SelectMany(p => p.Resource)
            .FirstOrDefault(r => r.Tag.Equals(tag));

        if (pageResource != null && pageResource.Text.IsSet())
        {
            localizedText = pageResource.Text;
        }
    }

    /// <summary>
    /// Sets the current page and gets a text of it (or of any page if the page doesn't have it).
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="tag">The tag of the text.</param>
    /// <returns>
    /// The text, or <see langword="null"/> if it is missing or empty.
    /// </returns>
    public string GetText(string page, string tag)
    {
        this.SetPage(page);
        this.GetText(tag, out var text);

        return text;
    }

    /// <summary>
    /// Loads the texts of another language file.
    /// </summary>
    /// <param name="file">
    /// The full path of the language file.
    /// </param>
    public void LoadFile(string file)
    {
        this.fileName = file;
        this.LoadFile();
    }

    /// <summary>
    /// Sets the current page.
    /// </summary>
    /// <param name="page">
    /// The page (empty for <c>DEFAULT</c>).
    /// </param>
    public void SetPage(string page)
    {
        if (this.currentPage == page)
        {
            return;
        }

        if (page.IsNotSet())
        {
            page = "DEFAULT";
        }

        this.currentPage = page.ToUpper();
    }

    /// <summary>
    /// Replaces the culture of the file by the culture of the board, and in a request by the culture of the user,
    /// if they have the same language as the file.
    /// </summary>
    private void InitCulture()
    {
        var langCode = this.CurrentCulture.TwoLetterISOLanguageName;

        try
        {
            if (langCode.Equals(BoardContext.Current.BoardSettings.Culture[..2]))
            {
                this.CurrentCulture = new CultureInfo(BoardContext.Current.BoardSettings.Culture);
            }
        }
        catch (Exception)
        {
            this.CurrentCulture = new CultureInfo(BoardContext.Current.BoardSettings.Culture);
        }

        if (BoardContext.Current.Get<IHttpContextAccessor>().HttpContext is null)
        {
            return;
        }

        var cultureUser =  BoardContext.Current.PageUser.Culture;

        // a culture without language code (saved by older versions without check) is ignored
        if (!cultureUser.IsSet() || cultureUser.Trim().Length < 2)
        {
            return;
        }

        if (!cultureUser.Trim()[..2].Equals(langCode))
        {
            return;
        }

        try
        {
            this.CurrentCulture =
                new CultureInfo(
                    cultureUser.Trim().Length > 5 ? cultureUser.Trim()[..2] : cultureUser.Trim());
        }
        catch (Exception)
        {
            this.CurrentCulture = new CultureInfo(BoardContext.Current.BoardSettings.Culture);
        }
    }

    /// <summary>
    /// Loads the texts of the language file (cached for an hour, a changed file is read again) and sets the
    /// culture of the file (<c>en-US</c> if it has none).
    /// </summary>
    /// <exception cref="ArgumentException">The file doesn't exist.</exception>
    private void LoadFile()
    {
        if (this.fileName == string.Empty || !File.Exists(this.fileName))
        {
            throw new ArgumentException($"Invalid language file {this.fileName}");
        }

        // the file is read once (not for every request), a changed file (e.g. by the language editor) again,
        // the texts are only read
        var json = BoardContext.Current.Get<IDataCache>().GetOrSet(
            $"LanguageFile.{this.fileName}.{File.GetLastWriteTimeUtc(this.fileName).Ticks}",
            () => BoardContext.Current.Get<ILocalization>().LoadLanguageFile(this.fileName),
            TimeSpan.FromHours(1));

        this.localizationLanguageResources = json;

        var userLanguageCode = this.localizationLanguageResources.Resources.Code.IsSet()
                                   ? this.localizationLanguageResources.Resources.Code.Trim()
                                   : "en-US";

        if (userLanguageCode.Length > 5)
        {
            userLanguageCode = this.localizationLanguageResources.Resources.Code.Trim()[..2];
        }

        this.CurrentCulture = new CultureInfo(userLanguageCode);
    }
}