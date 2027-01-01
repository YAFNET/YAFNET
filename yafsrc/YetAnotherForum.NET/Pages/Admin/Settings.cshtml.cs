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


using System.Threading.Tasks;

namespace YAF.Pages.Admin;

using System.Collections.Generic;
using System.IO;
using System.Linq;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Objects;
using YAF.Types.Models;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using YAF.Core.Controllers.Modals;
using YAF.Types.Modals;

/// <summary>
/// The Board Settings Admin Page.
/// </summary>
public class SettingsModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public SettingsInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the logo images.
    /// </summary>
    /// <value>The logo images.</value>
    public List<SelectListItem> LogoImages { get; set; }

    /// <summary>
    /// Gets or sets the themes.
    /// </summary>
    /// <value>The themes.</value>
    public IReadOnlyCollection<SelectListItem> Themes { get; set; }

    /// <summary>
    /// Gets or sets the cultures.
    /// </summary>
    /// <value>The cultures.</value>
    public SelectList Cultures { get; set; }

    /// <summary>
    /// Gets or sets the show topics.
    /// </summary>
    /// <value>The show topics.</value>
    public SelectList ShowTopics { get; set; }

    /// <summary>
    /// Gets or sets the page sizes (the same as in the settings of the users).
    /// </summary>
    /// <value>The page sizes.</value>
    public List<SelectListItem> PageSizes { get; set; }

    /// <summary>
    /// Gets or sets the forum default access masks.
    /// </summary>
    /// <value>The forum default access masks.</value>
    public SelectList ForumDefaultAccessMasks { get; set; }

    /// <summary>
    /// Gets or sets the default notification settings.
    /// </summary>
    /// <value>The default notification settings.</value>
    public List<SelectListItem> DefaultNotificationSettings { get; set; }

    /// <summary>
    /// Gets or sets the default collapsible panel states.
    /// </summary>
    /// <value>The default collapsible panel states.</value>
    public List<SelectListItem> DefaultCollapsiblePanelStates { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsModel"/> class.
    /// </summary>
    public SettingsModel()
        : base("ADMIN_BOARDSETTINGS", ForumPages.Admin_Settings)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_BOARDSETTINGS", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public async Task OnGetAsync()
    {
        this.Input = new SettingsInputModel();

        await this.BindListsAsync();
        await this.BindDataAsync();
    }

    /// <summary>
    /// The dialog "Upload logo".
    /// </summary>
    /// <returns>The dialog.</returns>
    public PartialViewResult OnGetUploadLogo()
    {
        return new PartialViewResult
               {
                   ViewName = "Dialogs/BoardLogoUpload",
                   ViewData = new ViewDataDictionary<BoardLogoUploadModal>(
                       this.ViewData,
                       new BoardLogoUploadModal
                       {
                           CanCreateAppIcons = this.PageBoardContext.PageUser.UserFlags.IsHostAdmin,
                           CurrentLogo = this.Url.Content(
                               $"~/{this.Get<BoardFolders>().Logos}/{this.PageBoardContext.BoardSettings.ForumLogo}"),
                           MaxFileSizeMb = BoardLogoController.MaxFileSize / 1024 / 1024,
                           MaxSide = BoardLogoController.MaxSide
                       })
               };
    }

    /// <summary>
    /// The dialog "Create app icons" (host admins, the icons are the ones of the whole site).
    /// </summary>
    /// <returns>The dialog.</returns>
    public IActionResult OnGetCreateIcons()
    {
        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            return this.Forbid();
        }

        return new PartialViewResult
               {
                   ViewName = "Dialogs/BoardLogoIcons",
                   ViewData = new ViewDataDictionary<BoardLogoIconsModal>(
                       this.ViewData,
                       new BoardLogoIconsModal
                       {
                           CurrentLogo = this.Url.Content(
                               $"~/{this.Get<BoardFolders>().Logos}/{this.PageBoardContext.BoardSettings.ForumLogo}"),
                           LogoIsImage = BoardLogoController.CurrentLogoIsImage(this)
                       })
               };
    }

    /// <summary>
    /// Save the Board Settings
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // the board needs a name (an empty name stopped the save with an error)
        if (this.Input.Name.IsNotSet())
        {
            await this.BindListsAsync();

            return this.PageBoardContext.Notify(
                this.GetText("ADMIN_EDITBOARD", "MSG_NAME_BOARD"),
                MessageTypes.danger);
        }

        // at least one hour between the digests (else the digest is sent on each run of the task)
        if (this.Input.DigestSendEveryXHours < 1)
        {
            await this.BindListsAsync();

            return this.PageBoardContext.Notify(
                this.GetText("ADMIN_BOARDSETTINGS", "MSG_DIGEST_HOURS"),
                MessageTypes.danger);
        }

        // save poll group
        var boardSettings = this.Get<BoardSettingsService>().LoadBoardSettings(this.PageBoardContext.PageBoardID, null);

        // the values of the lists are sent by the client, an unknown one keeps the saved value
        var culture = StaticDataHelper.Cultures().FirstOrDefault(c => c.CultureTag.Equals(this.Input.Culture));

        if (culture is not null)
        {
            boardSettings.Language = culture.CultureFile;
            boardSettings.Culture = culture.CultureTag;
        }

        this.GetRepository<Board>().Save(
            this.PageBoardContext.PageBoardID,
            this.Input.Name.Trim(),
            this.Input.Description,
            boardSettings.Language,
            boardSettings.Culture);

        if (StaticDataHelper.Themes().Any(theme => theme.Value == this.Input.Theme))
        {
            boardSettings.Theme = this.Input.Theme;
        }

        if (await this.GetRepository<AccessMask>().ExistsAsync(
                m => m.ID == this.Input.ForumDefaultAccessMask && m.BoardID == this.PageBoardContext.PageBoardID))
        {
            boardSettings.ForumDefaultAccessMask = this.Input.ForumDefaultAccessMask;
        }

        boardSettings.ShowTopicsDefault = this.Input.ShowTopic;
        boardSettings.NotificationOnUserRegisterEmailList = this.Input.NotificationOnUserRegisterEmailList;
        boardSettings.EmailModeratorsOnModeratedPost = this.Input.EmailModeratorsOnModeratedPost;
        boardSettings.EmailModeratorsOnReportedPost = this.Input.EmailModeratorsOnReportedPost;
        boardSettings.EmailUserOnMedalAward = this.Input.EmailUserOnMedalAward;
        boardSettings.AllowDigestEmail = this.Input.AllowDigestEmail;
        boardSettings.DefaultSendDigestEmail = this.Input.DefaultSendDigestEmail;
        boardSettings.DefaultNotificationSetting =
            this.Input.DefaultNotificationSetting.ToEnum<UserNotificationSetting>();
        boardSettings.DefaultCollapsiblePanelState =
            this.Input.DefaultCollapsiblePanelState.ToEnum<CollapsiblePanelState>();
        boardSettings.BaseUrlMask = this.Input.ForumBaseUrlMask;
        boardSettings.ForumEmail = this.Input.ForumEmail;
        boardSettings.DigestSendEveryXHours = this.Input.DigestSendEveryXHours;

        // only a page size the users can choose too (a page size of 0 shows empty lists)
        if (StaticDataHelper.PageEntries().Exists(x => x.Value == this.Input.DefaultPageSize.ToString()))
        {
            boardSettings.PageSizeDefault = this.Input.DefaultPageSize;
        }

        if (this.Input.BoardLogo.IsSet() && this.Input.BoardLogo == Path.GetFileName(this.Input.BoardLogo)
            && System.IO.File.Exists(Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Logos, this.Input.BoardLogo)))
        {
            boardSettings.ForumLogo = this.Input.BoardLogo;
        }

        // save the settings to the database
        this.Get<BoardSettingsService>().SaveRegistry(boardSettings, nameof(ForumPages.Admin_Settings));

        // the settings stay open with the notice
        return this.PageBoardContext.SessionNotify(
            this.GetText("ADMIN_BOARDSETTINGS", "MSG_SAVED"),
            MessageTypes.success,
            ForumPages.Admin_Settings);
    }

    /// <summary>
    /// Binds the lists of the selects.
    /// </summary>
    private async Task BindListsAsync()
    {
        this.CreateLogosList();

        var boardSettings = this.PageBoardContext.BoardSettings;

        this.Themes = StaticDataHelper.Themes();

        this.Cultures = new SelectList(
            StaticDataHelper.Cultures().OrderBy(x => x.CultureNativeName),
            nameof(Culture.CultureTag),
            nameof(Culture.CultureNativeName));

        this.ShowTopics = new SelectList(
            StaticDataHelper.TopicTimes(),
            nameof(SelectListItem.Value),
            nameof(SelectListItem.Text));

        this.PageSizes = StaticDataHelper.PageEntries();

        // keep an older page size that is not in the list (but not an invalid one like 0)
        if (boardSettings.PageSizeDefault > 0 && !this.PageSizes.Exists(x => x.Value == boardSettings.PageSizeDefault.ToString()))
        {
            this.PageSizes.Add(
                new SelectListItem(
                    boardSettings.PageSizeDefault.ToString(),
                    boardSettings.PageSizeDefault.ToString()));
        }

        // population default notification setting options...
        var items = EnumHelper.EnumToDictionary<UserNotificationSetting>();

        this.DefaultNotificationSettings = [];

        items.ForEach(
            x => this.DefaultNotificationSettings.Add(
                new SelectListItem(HtmlTagHelper.StripHtml(this.GetText("SUBSCRIPTIONS", x.Value)), x.Key.ToString())));

        this.DefaultCollapsiblePanelStates = [
            new SelectListItem(
                this.GetText(
                    "ADMIN_BOARDSETTINGS",
                    "EXPANDED"),
                "0"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_BOARDSETTINGS",
                    "COLLAPSED"),
                "1")
        ];

        this.ForumDefaultAccessMasks = new SelectList(
            await this.GetRepository<AccessMask>().GetByBoardIdAsync(),
            nameof(AccessMask.ID),
            nameof(AccessMask.Name));
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task BindDataAsync()
    {
        var board = await this.GetRepository<Board>().GetByIdAsync(this.PageBoardContext.PageBoardID);

        var boardSettings = this.PageBoardContext.BoardSettings;

        this.Input.Name = board.Name;
        this.Input.Description = board.Description;

        // a mask of this board (else the list showed the first mask and the next save stored it)
        this.Input.ForumDefaultAccessMask = this.GetRepository<AccessMask>()
            .GetDefaultForumAccessMaskId(boardSettings.ForumDefaultAccessMask);

        this.Input.Theme = boardSettings.Theme.Contains(".xml") ? "yaf" : boardSettings.Theme;

        // without a culture the one of the language file
        this.Input.Culture = boardSettings.Culture.IsSet()
                                 ? boardSettings.Culture
                                 : StaticDataHelper.CultureDefaultFromFile(boardSettings.Language) ?? "en-US";

        this.Input.ShowTopic = boardSettings.ShowTopicsDefault;

        this.Input.DefaultNotificationSetting = boardSettings.DefaultNotificationSetting.ToInt();
        this.Input.DefaultCollapsiblePanelState = boardSettings.DefaultCollapsiblePanelState.ToInt();
        this.Input.DefaultPageSize = boardSettings.PageSizeDefault;

        this.Input.NotificationOnUserRegisterEmailList = boardSettings.NotificationOnUserRegisterEmailList;
        this.Input.EmailModeratorsOnModeratedPost = boardSettings.EmailModeratorsOnModeratedPost;
        this.Input.EmailModeratorsOnReportedPost = boardSettings.EmailModeratorsOnReportedPost;
        this.Input.EmailUserOnMedalAward = boardSettings.EmailUserOnMedalAward;
        this.Input.AllowDigestEmail = boardSettings.AllowDigestEmail;
        this.Input.DefaultSendDigestEmail = boardSettings.DefaultSendDigestEmail;
        this.Input.ForumEmail = boardSettings.ForumEmail;
        this.Input.ForumBaseUrlMask = boardSettings.BaseUrlMask;

        this.Input.BoardLogo = boardSettings.ForumLogo;

        this.Input.DigestSendEveryXHours = boardSettings.DigestSendEveryXHours;
    }

    /// <summary>
    /// create images List.
    /// </summary>
    protected void CreateLogosList()
    {
        var list = new List<SelectListItem> {new(this.GetText("BOARD_LOGO_SELECT"), string.Empty)};

        var dir = new DirectoryInfo(
            Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Logos));

        if (dir.Exists)
        {
            var files = dir.GetFiles("*.*").ToList();

            // the logo for the dark mode ("<logo>-dark.<extension>") is shown with its logo and is no logo of its own
            var names = files.Select(file => file.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

            files.RemoveAll(
                file =>
                    {
                        var name = Path.GetFileNameWithoutExtension(file.Name);

                        return name.EndsWith("-dark", StringComparison.OrdinalIgnoreCase)
                               && names.Contains($"{name[..^"-dark".Length]}{file.Extension}");
                    });

            list.AddImageFiles(files, this.Get<BoardFolders>().Logos);
        }

        this.LogoImages = list;
    }
}