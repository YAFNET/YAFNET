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

namespace YAF.Pages.Admin;

using System.Collections.Generic;
using System.Linq;

using Microsoft.AspNetCore.Mvc.ViewFeatures;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Modals;
using YAF.Types.Objects;

/// <summary>
/// The Admin Themes page: the installed themes with their preview images, the theme of the board is set here.
/// </summary>
public class ThemesModel : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ThemesModel"/> class.
    /// </summary>
    public ThemesModel()
        : base("ADMIN_THEMES", ForumPages.Admin_Themes)
    {
    }

    /// <summary>
    /// Gets or sets the themes, the one of the board first.
    /// </summary>
    public List<ThemePackage> Themes { get; set; } = [];

    /// <summary>
    /// Gets or sets the theme of the board.
    /// </summary>
    public string BoardTheme { get; set; }

    /// <summary>
    /// Gets a value indicating whether the user can upload and delete themes (host admins, the themes are the ones of
    /// all boards).
    /// </summary>
    public bool CanManage => this.PageBoardContext.PageUser.UserFlags.IsHostAdmin;

    /// <summary>
    /// Gets the folder of the themes.
    /// </summary>
    private string ThemesFolder => ThemePackageHelper.GetThemesFolder(this.PageBoardContext);

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_THEMES", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Shows the themes.
    /// </summary>
    public void OnGet()
    {
        this.BoardTheme = this.GetBoardTheme();

        var themes = ThemePackageHelper.List(this.ThemesFolder);

        this.Themes =
        [
            .. themes.Where(theme => this.IsBoardTheme(theme.Name)),
            .. themes.Where(theme => !this.IsBoardTheme(theme.Name))
        ];
    }

    /// <summary>
    /// Downloads a theme as zip file.
    /// </summary>
    /// <param name="theme">The name of the theme.</param>
    /// <returns>The zip file.</returns>
    public IActionResult OnGetDownload(string theme)
    {
        return Theme.IsValidTheme(theme)
                   ? this.File(
                       ThemePackageHelper.CreatePackage(this.ThemesFolder, theme),
                       "application/zip",
                       $"{theme}.zip")
                   : this.NotFound();
    }

    /// <summary>
    /// The dialog "Upload theme" (host admins).
    /// </summary>
    /// <returns>The dialog.</returns>
    public IActionResult OnGetUpload()
    {
        if (!this.CanManage)
        {
            return this.Forbid();
        }

        return new PartialViewResult
               {
                   ViewName = "Dialogs/ThemeUpload",
                   ViewData = new ViewDataDictionary<ThemeUploadModal>(
                       this.ViewData,
                       new ThemeUploadModal { MaxFileSizeMb = ThemePackageHelper.MaxFileSize / 1024 / 1024 })
               };
    }

    /// <summary>
    /// Sets the theme of the board (and ends a preview).
    /// </summary>
    /// <param name="theme">The name of the theme.</param>
    /// <returns>The page.</returns>
    public IActionResult OnPostSet(string theme)
    {
        if (Theme.IsValidTheme(theme))
        {
            var boardSettings = this.Get<BoardSettingsService>().LoadBoardSettings(this.PageBoardContext.PageBoardID, null);

            boardSettings.Theme = theme;

            this.Get<BoardSettingsService>().SaveRegistry(boardSettings, nameof(ForumPages.Admin_Themes));

            ThemePackageHelper.SetPreview(this.PageBoardContext, null);

            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted("MSG_SET", this.HtmlEncode(theme)),
                MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Themes);
    }

    /// <summary>
    /// Shows the forum with a theme, only to this admin and until the preview ends.
    /// </summary>
    /// <param name="theme">The name of the theme.</param>
    /// <returns>The board index.</returns>
    public IActionResult OnPostPreview(string theme)
    {
        if (!Theme.IsValidTheme(theme))
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Themes);
        }

        ThemePackageHelper.SetPreview(this.PageBoardContext, theme);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }

    /// <summary>
    /// Ends the preview.
    /// </summary>
    /// <returns>The page.</returns>
    public IActionResult OnPostEndPreview()
    {
        ThemePackageHelper.SetPreview(this.PageBoardContext, null);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Themes);
    }

    /// <summary>
    /// Deletes an uploaded theme (host admins, not the theme of this board).
    /// </summary>
    /// <param name="theme">The name of the theme.</param>
    /// <returns>The page.</returns>
    public IActionResult OnPostDelete(string theme)
    {
        if (!this.CanManage)
        {
            return this.Forbid();
        }

        this.BoardTheme = this.GetBoardTheme();

        if (Theme.IsValidTheme(theme) && !this.IsBoardTheme(theme) && ThemePackageHelper.Delete(this.ThemesFolder, theme))
        {
            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted("MSG_DELETED", this.HtmlEncode(theme)),
                MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Themes);
    }

    /// <summary>
    /// Checks if a theme is the one of the board.
    /// </summary>
    /// <param name="theme">The name of the theme.</param>
    /// <returns><see langword="true"/> for the theme of the board.</returns>
    public bool IsBoardTheme(string theme)
    {
        return theme.Equals(this.BoardTheme, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the theme the board is shown with (a missing theme is replaced by the default theme).
    /// </summary>
    /// <returns>The name of the theme.</returns>
    private string GetBoardTheme()
    {
        var theme = this.PageBoardContext.BoardSettings.Theme;

        return Theme.IsValidTheme(theme) ? theme : ThemePackageHelper.DefaultTheme;
    }
}
