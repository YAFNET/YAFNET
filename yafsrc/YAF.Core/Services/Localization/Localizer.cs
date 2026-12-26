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

namespace YAF.Core.Services.Localization;

using System;
using System.Collections.Generic;
using System.IO;

using YAF.Types.Objects.Language;

/// <summary>
/// YAF Localizer
/// </summary>
public class Localizer
{
    /// <summary>
    ///   Whether the culture of the user or the board is used.
    /// </summary>
    private readonly bool initCulture;

    /// <summary>
    ///   The current page.
    /// </summary>
    private string currentPage = string.Empty;

    /// <summary>
    ///   The file name.
    /// </summary>
    private string fileName;

    /// <summary>
    /// The localization resources.
    /// </summary>
    private LanguageResource localizationLanguageResources;

    /// <summary>
    /// Guards the SetPage + GetText sequence below, since this instance may be shared across
    /// concurrent requests (cached per language file) -- without this, one thread's SetPage
    /// can be overwritten by another before its GetText runs, returning the wrong page's text.
    /// </summary>
    private readonly object syncRoot = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="Localizer"/> class.
    /// </summary>
    /// <param name="fileName">
    /// The file name.
    /// </param>
    /// <param name="initCulture">
    /// Whether <see cref="GetCulture"/> uses the culture of the user or the board.
    /// </param>
    public Localizer(string fileName, bool initCulture)
    {
        this.fileName = fileName.Replace(".xml", ".json");
        this.initCulture = initCulture;
        this.LoadFile();
    }

    /// <summary>
    ///   Gets the culture of the language file. The localizer is cached for all readers of the language, the culture of
    ///   the current reader is <see cref="GetCulture"/>.
    /// </summary>
    public CultureInfo CurrentCulture { get; private set; }

    /// <summary>
    /// Gets the culture of the current reader: the culture of the user or of the board if it has the language of the
    /// file (e.g. en-GB for the english texts), otherwise the culture of the language file.
    /// </summary>
    /// <returns>
    /// The culture.
    /// </returns>
    public CultureInfo GetCulture()
    {
        // no reader in a background task (e.g. the digest), and no page if the database is not available
        if (!this.initCulture || HttpContext.Current is null || BoardContext.Current.PageIsNull())
        {
            return this.CurrentCulture;
        }

        // Culture code is missing for a user until he saved his profile, then it is the culture of the board
        var cultureUser = BoardContext.Current.PageUser.Culture?.Trim();

        if (cultureUser is { Length: > 5 })
        {
            cultureUser = cultureUser.Substring(0, 2);
        }

        return this.GetCultureOfLanguage(cultureUser)
               ?? this.GetCultureOfLanguage(BoardContext.Current.BoardSettings.Culture) ?? this.CurrentCulture;
    }

    /// <summary>
    /// The get nodes using query.
    /// </summary>
    /// <param name="predicate">
    /// The predicate.
    /// </param>
    /// <returns>
    /// The Nodes.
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
    /// Sets the page and gets the nodes using query as a single, thread-safe operation --
    /// see remarks on <see cref="syncRoot"/> for why this matters on a shared instance.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="predicate">The predicate.</param>
    /// <returns>The Nodes.</returns>
    public IEnumerable<Resource> GetNodesUsingQuery(string page, Func<Resource, bool> predicate)
    {
        lock (this.syncRoot)
        {
            this.SetPage(page);

            return this.GetNodesUsingQuery(predicate);
        }
    }

    /// <summary>
    /// Gets the text.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="localizedText">The localized text.</param>
    public void GetText(string tag, out string localizedText)
    {
        // default the out parameters, null means the text is missing (the english text is used then)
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
    /// Gets the text.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="tag">The tag.</param>
    /// <returns>
    /// The get text.
    /// </returns>
    public string GetText(string page, string tag)
    {
        lock (this.syncRoot)
        {
            this.SetPage(page);
            this.GetText(tag, out var text);

            return text;
        }
    }

    /// <summary>
    /// Sets the page and gets the text as a single, thread-safe operation --
    /// see remarks on <see cref="syncRoot"/> for why this matters on a shared instance.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="localizedText">The localized text.</param>
    public void GetText(string page, string tag, out string localizedText)
    {
        lock (this.syncRoot)
        {
            this.SetPage(page);
            this.GetText(tag, out localizedText);
        }
    }

    /// <summary>
    /// The load file.
    /// </summary>
    /// <param name="file">
    /// The file name.
    /// </param>
    public void LoadFile(string file)
    {
        this.fileName = file;
        this.LoadFile();
    }

    /// <summary>
    /// The set page.
    /// </summary>
    /// <param name="page">
    /// The page.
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
    /// Gets a culture of the user or the board, if it has the language of the language file.
    /// </summary>
    /// <param name="name">
    /// The name of the culture.
    /// </param>
    /// <returns>
    /// The culture, or null if it has another language, is missing or unknown.
    /// </returns>
    private CultureInfo GetCultureOfLanguage(string name)
    {
        name = name?.Trim();

        // a culture without language code (saved by older versions without check) is ignored (Substring failed)
        if (name is not { Length: >= 2 }
            || !name.Substring(0, 2).Equals(this.CurrentCulture.TwoLetterISOLanguageName))
        {
            return null;
        }

        try
        {
            return new CultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }

    /// <summary>
    /// The load file.
    /// </summary>
    private void LoadFile()
    {
        if (this.fileName == string.Empty || !File.Exists(this.fileName))
        {
            throw new ArgumentNullException($"Invalid language file {this.fileName}");
        }

        var json = BoardContext.Current.Get<ILocalization>().LoadLanguageFile(this.fileName);

        this.localizationLanguageResources = json;

        var userLanguageCode = this.localizationLanguageResources.Resources.Code.IsSet()
                                   ? this.localizationLanguageResources.Resources.Code.Trim()
                                   : "en-US";

        if (userLanguageCode.Length > 5)
        {
            userLanguageCode = this.localizationLanguageResources.Resources.Code.Trim().Substring(0, 2);
        }

        this.CurrentCulture = new CultureInfo(userLanguageCode);
    }
}