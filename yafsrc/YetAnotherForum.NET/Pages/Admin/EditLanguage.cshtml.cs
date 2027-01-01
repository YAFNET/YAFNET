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

namespace YAF.Pages.Admin;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

using YAF.Core.Extensions;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Objects;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;

/// <summary>
/// Administrative Page for the editing of forum properties.
/// </summary>
public class EditLanguageModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditLanguageInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the texts of the shown page.
    /// </summary>
    public List<Translation> Locals { get; set; }

    /// <summary>
    /// Gets or sets the name of the shown page the sent texts belong to.
    /// </summary>
    [BindProperty]
    public string ShownPage { get; set; }

    /// <summary>
    /// Gets or sets the sent texts by their tag. Only one field for each text: a form can have at most 1024 fields and the
    /// largest page has more than 500 texts.
    /// </summary>
    [BindProperty]
    public Dictionary<string, string> Texts { get; set; }

    public List<SelectListItem> PagesList { get; set; }

    /// <summary>
    /// Gets or sets the pages of the language file with the number of translated texts.
    /// </summary>
    public List<PageProgress> PageStats { get; set; } = [];

    /// <summary>
    /// Gets or sets the name of the language file.
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EditLanguageModel"/> class.
    /// </summary>
    public EditLanguageModel()
        : base("ADMIN_EDITLANGUAGE", ForumPages.Admin_EditLanguage)
    {
    }

    /// <summary>
    /// Only the host admin can use this page: the language files are used by all boards and their texts
    /// are html, it can't be granted to the admins of a board.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_LANGUAGES", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Languages));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITLANGUAGE", "TITLE"), string.Empty);
    }

    /// <summary>
    ///   The translations.
    /// </summary>
    private readonly List<Translation> translations = [];

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(string x)
    {
        this.Input = new EditLanguageInputModel
        {
                                        Pages = "DEFAULT"
                                    };

        if (this.GetLanguageFilePath(x) is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.BindData(x);

        return this.Page();
    }

    /// <summary>
    /// Checks if Resources are translated and handle Size of the Textboxes based on the Content Length
    /// </summary>
    public string LocalizedTextBoxClass(Translation modelLocal)
    {
        return IsTranslated(modelLocal) ? "form-control is-valid" : "form-control is-invalid";
    }

    /// <summary>
    /// Checks if a text is translated: a text that is missing in the file (null) or is the english text is not translated.
    /// </summary>
    /// <param name="modelLocal">The text.</param>
    /// <returns>True if the text is translated.</returns>
    public static bool IsTranslated(Translation modelLocal)
    {
        return modelLocal.LocalizedResourceText is not null && !modelLocal.LocalizedResourceText.Equals(
                   modelLocal.OriginalResourceText,
                   StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the values of the "copy english text" button of a text (the english text for its field).
    /// </summary>
    /// <param name="index">The index of the text.</param>
    /// <returns>The JSON object of the button (data-set-values).</returns>
    public string GetCopyValues(int index)
    {
        return JsonSerializer.Serialize(
            new Dictionary<string, string>
            {
                [$"#Text_{index}"] = this.Locals[index].OriginalResourceText ?? string.Empty
            });
    }

    /// <summary>
    /// Load Selected Page Resources
    /// </summary>
    public IActionResult OnPostLoadPageLocalization(string x)
    {
        if (this.GetLanguageFilePath(x) is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.ModelState.Clear();
        this.BindData(x);

        return this.Page();
    }

    /// <summary>
    /// Save the Updated Xml File
    /// </summary>
    public IActionResult OnPostSave(string x)
    {
        if (this.GetLanguageFilePath(x) is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        this.SaveLanguageFile(x);

        // the page is shown again with the saved texts
        this.ModelState.Clear();
        this.BindData(x);

        return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITLANGUAGE", "SAVED_FILE"), MessageTypes.success);
    }

    /// <summary>
    /// Save the Updated Xml File.
    /// </summary>
    private void SaveLanguageFile(string x)
    {
        var webRootPath = this.Get<BoardInfo>().WebRootPath;

        // Get all language files info
        var langPath = Path.Combine(webRootPath, this.Get<BoardFolders>().Languages);

        var translationResource = this.Get<ILocalization>().LoadLanguageFile(Path.Combine(langPath, x));

        // the texts of the shown page are saved (another page can be selected without loading it, it failed then)
        var pageName = this.ShownPage.IsSet() ? this.ShownPage : this.Input.Pages;

        this.Input.Pages = pageName;

        // the original texts, a tag or a page that does not exist is not added to the file
        var originals = this.Get<ILocalization>().LoadLanguageFile(Path.Combine(langPath, "english.json")).Resources.Page
            .Find(p => p.Name.Equals(pageName, StringComparison.OrdinalIgnoreCase))?.Resource;

        if (originals is null || this.Texts.NullOrEmpty())
        {
            return;
        }

        // a page or text that is missing in the translation file is added (it threw an exception, the texts
        // could not be translated)
        var page = translationResource.Resources.Page.Find(
            p => p.Name.Equals(pageName, StringComparison.OrdinalIgnoreCase));

        if (page is null)
        {
            page = new YAF.Types.Objects.Language.Page { Name = pageName, Resource = [] };
            translationResource.Resources.Page.Add(page);
        }

        page.Resource ??= [];

        foreach (var (tag, text) in this.Texts)
        {
            var original = originals.Find(r => r.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase));

            if (original is null)
            {
                continue;
            }

            var resource = page.Resource.Find(r => r.Tag.Equals(original.Tag, StringComparison.OrdinalIgnoreCase));

            if (resource is null)
            {
                resource = new YAF.Types.Objects.Language.Resource { Tag = original.Tag };
                page.Resource.Add(resource);
            }

            // an empty text is not translated, the english text is used (null was written to the file)
            resource.Text = text.IsSet() ? text : original.Text;
        }

        YAF.Types.Objects.Language.LanguageJson.Save(Path.Combine(langPath, x), translationResource);
    }

    /// <summary>
    /// Wraps creation of translation controls.
    /// </summary>
    /// <param name="sourceFile">The source file.</param>
    /// <param name="translationFile">The DST file.</param>
    private void PopulateTranslations(string sourceFile, string translationFile)
    {
        try
        {
            var sourceResource = this.Get<ILocalization>().LoadLanguageFile(sourceFile);
            var translationResource = this.Get<ILocalization>().LoadLanguageFile(translationFile);

            sourceResource.Resources.Page.ForEach(
                page =>
                {
                    var translationPage = translationResource.Resources.Page.Find(
                        p => p.Name.Equals(page.Name, StringComparison.OrdinalIgnoreCase));

                    this.CreatePageResourceHeader(page.Name);

                    var pageResources = page.Resource;

                    pageResources.ForEach(
                        resource =>
                        {
                            // a page or text missing in the translation file is shown empty, as not translated
                            // (it threw an exception, the rest of the texts was not shown)
                            var translationResourceText = translationPage?.Resource?.Find(
                                r => r.Tag.Equals(resource.Tag, StringComparison.OrdinalIgnoreCase));

                            this.CreatePageResourceControl(
                                page.Name,
                                resource.Tag,
                                resource.Text,
                                translationResourceText?.Text);
                        });
                });
        }
        catch (Exception exception)
        {
            this.Get<ILogger<EditLanguageModel>>().Log(this.PageBoardContext.PageUserID, this, $"Error loading files. {exception.Message}");
        }
    }

    /// <summary>
    /// Creates controls for column 1 (Resource tag) and column 2 (Resource value).
    /// </summary>
    /// <param name="page">Name of the page.</param>
    /// <param name="resourceName">Name of the resource.</param>
    /// <param name="originalResourceText">The original (english) resource text.</param>
    /// <param name="translationResourceText">The translation resource text.</param>
    private void CreatePageResourceControl(
        string page,
        string resourceName,
        string originalResourceText,
        string translationResourceText)
    {
        var translation = new Translation
        {
            PageName = page,
            ResourceName = resourceName,
            OriginalResourceText = originalResourceText,
            LocalizedResourceText = translationResourceText
        };

        this.translations.Add(translation);
    }

    /// <summary>
    /// Creates a header row in the Resource Page DropDown Header text is page section name in XML file.
    /// </summary>
    /// <param name="name">Name of the page.</param>
    private void CreatePageResourceHeader(string name)
    {
        this.PagesList.Add(new SelectListItem(name, name));
    }

    /// <summary>
    /// Gets the full path of a language file, only of an existing json file in the languages folder
    /// (the file name comes from the request, e.g. "../appsettings.json" must not be read or written).
    /// </summary>
    /// <param name="x">The language file name.</param>
    /// <returns>The full path, or null if it is not a language file.</returns>
    private string GetLanguageFilePath(string x)
    {
        if (x.IsNotSet() || Path.GetFileName(x) != x
                         || !string.Equals(Path.GetExtension(x), ".json", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var path = Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Languages, x);

        return System.IO.File.Exists(path) ? path : null;
    }

    private void BindData(string x)
    {
        var webRootPath = this.Get<BoardInfo>().WebRootPath;

        // Get all language files info
        var langPath = Path.Combine(webRootPath, this.Get<BoardFolders>().Languages);

        this.PagesList = [];

        this.PopulateTranslations(Path.Combine(langPath, "english.json"), Path.Combine(langPath, x));

        this.FileName = x;

        this.Locals = this.translations.FindAll(check => check.PageName.Equals(this.Input.Pages));

        this.PageStats = this.translations.GroupBy(t => t.PageName)
            .Select(g => new PageProgress(g.Key, g.Count(), g.Count(IsTranslated)))
            .ToList();
    }

    /// <summary>
    /// A page of the language file with the number of its texts and of the translated texts.
    /// </summary>
    /// <param name="Name">The name of the page.</param>
    /// <param name="Total">The number of texts.</param>
    /// <param name="Translated">The number of translated texts.</param>
    public record PageProgress(string Name, int Total, int Translated)
    {
        /// <summary>
        /// Gets the translated percentage.
        /// </summary>
        public int Percentage => this.Total == 0 ? 100 : this.Translated * 100 / this.Total;
    }
}