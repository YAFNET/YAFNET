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

using System.Threading.Tasks;

namespace YAF.Pages.Admin;

using System.Collections.Generic;
using System.Linq;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.OutputCaching;

using YAF.Configuration;
using YAF.Core.Controllers;
using YAF.Core.Extensions;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Extensions.Data;
using YAF.Types.Interfaces.Data;

/// <summary>
/// The Host Settings Page.
/// </summary>
public class HostSettingsModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    /// <value>The input.</value>
    [BindProperty]
    public HostSettingsInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the spam service type list.
    /// </summary>
    /// <value>The spam service type list.</value>
    [BindProperty]
    public List<SelectListItem> SpamServiceTypeList { get; set; }

    /// <summary>
    /// Gets or sets the bot spam service type list.
    /// </summary>
    /// <value>The bot spam service type list.</value>
    [BindProperty]
    public List<SelectListItem> BotSpamServiceTypeList { get; set; }

    /// <summary>
    /// Gets or sets the spam message handling list.
    /// </summary>
    /// <value>The spam message handling list.</value>
    [BindProperty]
    public List<SelectListItem> SpamMessageHandlingList { get; set; }

    /// <summary>
    /// Gets or sets the bot handling on register list.
    /// </summary>
    /// <value>The bot handling on register list.</value>
    [BindProperty]
    public List<SelectListItem> BotHandlingOnRegisterList { get; set; }

    /// <summary>
    /// Gets or sets the send welcome notification after register list.
    /// </summary>
    /// <value>The send welcome notification after register list.</value>
    [BindProperty]
    public List<SelectListItem> SendWelcomeNotificationAfterRegisterList { get; set; }

    /// <summary>
    /// Gets or sets the posts feed access list.
    /// </summary>
    /// <value>The posts feed access list.</value>
    [BindProperty]
    public List<SelectListItem> PostsFeedAccessList { get; set; }

    /// <summary>
    /// Gets or sets the allow create topics same name list.
    /// </summary>
    /// <value>The allow create topics same name list.</value>
    [BindProperty]
    public List<SelectListItem> AllowCreateTopicsSameNameList { get; set; }

    /// <summary>
    /// Gets or sets the post latest feed access list.
    /// </summary>
    /// <value>The post latest feed access list.</value>
    [BindProperty]
    public List<SelectListItem> PostLatestFeedAccessList { get; set; }

    /// <summary>
    /// Gets or sets the topics feed access list.
    /// </summary>
    /// <value>The topics feed access list.</value>
    [BindProperty]
    public List<SelectListItem> TopicsFeedAccessList { get; set; }

    /// <summary>
    /// Gets or sets the report post permissions list.
    /// </summary>
    /// <value>The report post permissions list.</value>
    [BindProperty]
    public List<SelectListItem> ReportPostPermissionsList { get; set; }

    /// <summary>
    /// Gets or sets the profile view permissions list.
    /// </summary>
    /// <value>The profile view permissions list.</value>
    [BindProperty]
    public List<SelectListItem> ProfileViewPermissionsList { get; set; }

    /// <summary>
    /// Gets or sets the members ListView permissions list.
    /// </summary>
    /// <value>The members ListView permissions list.</value>
    [BindProperty]
    public List<SelectListItem> MembersListViewPermissionsList { get; set; }

    /// <summary>
    /// Gets or sets the print topic view permissions list.
    /// </summary>
    /// <value>The print topic view permissions list.</value>
    [BindProperty]
    public List<SelectListItem> PrintTopicViewPermissionsList { get; set; }

    /// <summary>
    /// Gets or sets the active users view permissions list.
    /// </summary>
    /// <value>The active users view permissions list.</value>
    [BindProperty]
    public List<SelectListItem> ActiveUsersViewPermissionsList { get; set; }

    /// <summary>
    /// Gets or sets the search permissions list.
    /// </summary>
    /// <value>The search permissions list.</value>
    [BindProperty]
    public List<SelectListItem> SearchPermissionsList { get; set; }

    /// <summary>
    /// Gets or sets the show help to list.
    /// </summary>
    /// <value>The show help to list.</value>
    [BindProperty]
    public List<SelectListItem> ShowHelpToList { get; set; }

    /// <summary>
    /// Gets or sets the show team to list.
    /// </summary>
    /// <value>The show team to list.</value>
    [BindProperty]
    public List<SelectListItem> ShowTeamToList { get; set; }

    /// <summary>
    /// Gets or sets who sees the moderation log.
    /// </summary>
    public List<SelectListItem> ShowModerationLogToList { get; set; }

    /// <summary>
    /// Gets or sets the list of who can see the calendar.
    /// </summary>
    public List<SelectListItem> ShowCalendarToList { get; set; }

    /// <summary>
    /// Gets or sets the show share topic to list.
    /// </summary>
    /// <value>The show share topic to list.</value>
    [BindProperty]
    public List<SelectListItem> ShowShareTopicToList { get; set; }

    /// <summary>
    /// Gets or sets the editor enter mode list.
    /// </summary>
    /// <value>The editor enter mode list.</value>
    [BindProperty]
    public List<SelectListItem> EditorEnterModeList { get; set; }

    /// <summary>
    /// Gets or sets the list of the generated avatar styles.
    /// </summary>
    /// <value>The avatar style list.</value>
    public List<SelectListItem> AvatarStyleList { get; set; }

    /// <summary>
    /// Gets a value indicating whether a re-index of the search is waiting for the search index task.
    /// </summary>
    public bool SearchIndexPending => this.PageBoardContext.BoardSettings.ForceUpdateSearchIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="HostSettingsModel" /> class.
    /// </summary>
    public HostSettingsModel()
        : base("ADMIN_HOSTSETTINGS", ForumPages.Admin_HostSettings)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_HOSTSETTINGS", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Updates the Search Index
    /// </summary>
    /// <returns>Microsoft.AspNetCore.Mvc.IActionResult.</returns>
    public async Task<IActionResult> OnPostIndexSearchAsync()
    {
        this.PageBoardContext.BoardSettings.ForceUpdateSearchIndex = true;

        this.Get<BoardSettingsService>().SaveRegistry(this.PageBoardContext.BoardSettings);

        await this.BindDataAsync(this.Input.LastTabId);

        return this.PageBoardContext.Notify(this.GetText("FORCE_SEARCHINDED"), MessageTypes.info);
    }

    /// <summary>
    /// Resets the Active Discussions Cache
    /// </summary>
    public Task<IActionResult> OnPostActiveDiscussionsCacheResetAsync()
    {
        this.RemoveCacheKey(Constants.Cache.ActiveDiscussions);

        return this.CacheClearedAsync();
    }

    /// <summary>
    /// Resets the Board Categories Cache
    /// </summary>
    public Task<IActionResult> OnPostBoardModeratorsCacheResetAsync()
    {
        this.RemoveCacheKey(Constants.Cache.ForumModerators);

        return this.CacheClearedAsync();
    }

    /// <summary>
    /// Resets the Board User Stats Cache
    /// </summary>
    public Task<IActionResult> OnPostBoardUserStatsCacheResetAsync()
    {
        this.RemoveCacheKey(Constants.Cache.BoardUserStats);

        return this.CacheClearedAsync();
    }

    /// <summary>
    /// Resets the User Lazy Data Cache
    /// </summary>
    public Task<IActionResult> OnPostUserLazyDataCacheResetAsync()
    {
        this.Get<IDataCache>().RemoveOf<object>(
            k => k.Key.StartsWith(string.Format(Constants.Cache.ActiveUserLazyData, string.Empty)));

        return this.CacheClearedAsync();
    }

    /// <summary>
    /// Resets the Forum Statistics Cache
    /// </summary>
    public Task<IActionResult> OnPostForumStatisticsCacheResetAsync()
    {
        this.RemoveCacheKey(Constants.Cache.BoardStats);

        return this.CacheClearedAsync();
    }

    /// <summary>
    /// Clears the complete cache of the current board
    /// </summary>
    public Task<IActionResult> OnPostResetCacheBoardAsync()
    {
        // clear all cache keys of the current board
        this.Get<IObjectStore>().Clear();
        this.Get<IDataCache>().Clear();

        return this.CacheClearedAsync("CACHE_CLEARED_BOARD");
    }

    /// <summary>
    /// Clears the complete cache of all boards
    /// </summary>
    public Task<IActionResult> OnPostResetCacheAllBoardsAsync()
    {
        this.Get<IDataCache>().ClearAllBoards();

        return this.CacheClearedAsync("CACHE_CLEARED_ALL_BOARDS");
    }

    /// <summary>
    /// Shows the page again after a cache was cleared, with a message (nothing was shown).
    /// </summary>
    /// <param name="messageTag">The text of the message (<c>CACHE_CLEARED</c> when a single cache was cleared).</param>
    /// <returns>Microsoft.AspNetCore.Mvc.IActionResult.</returns>
    private async Task<IActionResult> CacheClearedAsync(string messageTag = "CACHE_CLEARED")
    {
        // the timeouts are shown as they are saved, not as they were posted
        this.ModelState.Clear();

        await this.BindDataAsync(this.Input.LastTabId);

        return this.PageBoardContext.Notify(this.GetText("ADMIN_HOSTSETTINGS", messageTag), MessageTypes.success);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="tab">The current tab.</param>
    /// <returns>Microsoft.AspNetCore.Mvc.IActionResult.</returns>
    public async Task<IActionResult> OnGetAsync(string tab = null)
    {
        this.Input = new HostSettingsInputModel();

        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        await this.BindDataAsync(tab);

        return this.Page();
    }

    /// <summary>
    /// Saves the Host Settings
    /// </summary>
    /// <returns>Microsoft.AspNetCore.Mvc.IActionResult.</returns>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // write all the settings back to the settings class
        var oldAvatarStyle = this.PageBoardContext.BoardSettings.AvatarStyle;

        // load Board Setting collection information...
        var settingCollection = new BoardSettingCollection(this.PageBoardContext.BoardSettings);

        // handle checked fields...
        settingCollection.SettingsBool.Keys.ForEach(
            name =>
            {
                var propertyInfo = this.Input.GetType().GetProperty(name);

                if (propertyInfo is null || propertyInfo.PropertyType.Name != "Boolean"
                                         || !settingCollection.SettingsBool[name].CanWrite)
                {
                    return;
                }

                var value = propertyInfo.GetValue(this.Input, null);

                settingCollection.SettingsBool[name].SetValue(this.PageBoardContext.BoardSettings, value, null);
            });

        // handle string fields...
        settingCollection.SettingsString.Keys.ForEach(
            name =>
            {
                var propertyInfo = this.Input.GetType().GetProperty(name);

                if (propertyInfo is null || propertyInfo.PropertyType.Name != "String"
                                         || !settingCollection.SettingsString[name].CanWrite)
                {
                    return;
                }

                var value = propertyInfo.GetValue(this.Input, null);

                settingCollection.SettingsString[name].SetValue(this.PageBoardContext.BoardSettings, value, null);
            });

        // handle int fields...
        settingCollection.SettingsInt.Keys.ForEach(
            name =>
            {
                var propertyInfo = this.Input.GetType().GetProperty(name);

                if (propertyInfo is null || !settingCollection.SettingsInt[name].CanWrite)
                {
                    return;
                }

                // an empty or invalid number keeps the setting (it was saved as 0), a page size is at least 1
                // (0 failed every page with the list, e.g. 0 posts per page all topics)
                if (this.ModelState.TryGetValue($"Input.{name}", out var entry) && entry.Errors.Count > 0)
                {
                    return;
                }

                switch (propertyInfo.PropertyType.Name)
                {
                    case "Int32":
                    {
                        var value = (int)propertyInfo.GetValue(this.Input, null)!;

                        if (name.EndsWith("PerPage") && value < 1)
                        {
                            return;
                        }

                        settingCollection.SettingsInt[name].SetValue(this.PageBoardContext.BoardSettings, value, null);
                        break;
                    }
                    case "String":
                    {
                        // an empty field is 0 (no limit), a text that is no number keeps the setting (the save failed
                        // with an error)
                        var text = propertyInfo.GetValue(this.Input, null) as string;
                        var number = 0;

                        if (text.IsSet() && !int.TryParse(text.Trim(), out number))
                        {
                            return;
                        }

                        settingCollection.SettingsInt[name].SetValue(this.PageBoardContext.BoardSettings, number, null);
                        break;
                    }
                }
            });

        this.PageBoardContext.BoardSettings.EditorEnterMode = this.Input.EditorEnterMode.ToEnum<EnterMode>();

        // the generated avatars of the old style are cached (one hour), a new style is shown at once
        var avatarStyleChanged = this.PageBoardContext.BoardSettings.AvatarStyle != oldAvatarStyle;

        // save the settings to the database
        this.Get<BoardSettingsService>().SaveRegistry(this.PageBoardContext.BoardSettings, nameof(ForumPages.Admin_HostSettings));

        if (avatarStyleChanged && this.HttpContext.RequestServices.GetService(typeof(IOutputCacheStore)) is IOutputCacheStore outputCache)
        {
            await outputCache.EvictByTagAsync(AvatarController.CacheTag, this.HttpContext.RequestAborted);
        }

        // the cached user data only contains the counts of the enabled features (private messages, friends, albums)
        this.Get<IDataCache>().RemoveOf<object>(
            k => k.Key.StartsWith(string.Format(Constants.Cache.ActiveUserLazyData, string.Empty)));

        // the page stays open (it went to the start page of the admin) with the saved settings
        this.ModelState.Clear();

        await this.BindDataAsync(this.Input.LastTabId);

        return this.PageBoardContext.Notify(this.GetText("ADMIN_HOSTSETTINGS", "MSG_SAVED"), MessageTypes.success);
    }

    /// <summary>
    /// Fill Lists with Localized Items
    /// </summary>
    private void RenderListItems()
    {
        var localizations = new[] {"FORBIDDEN", "REG_USERS", "ALL_USERS"};

        var dropDownLists = new List<SelectListItem>();

        dropDownLists.AddRange(
            [.. localizations.Select((t, i) => new SelectListItem(this.GetText("ADMIN_HOSTSETTINGS", t), i.ToString()))]);

        this.PostsFeedAccessList = dropDownLists;
        this.AllowCreateTopicsSameNameList = dropDownLists;
        this.PostLatestFeedAccessList = dropDownLists;
        this.TopicsFeedAccessList = dropDownLists;
        this.ReportPostPermissionsList = dropDownLists;
        this.ProfileViewPermissionsList = dropDownLists;
        this.MembersListViewPermissionsList = dropDownLists;
        this.PrintTopicViewPermissionsList = dropDownLists;
        this.ActiveUsersViewPermissionsList = dropDownLists;
        this.SearchPermissionsList = dropDownLists;
        this.ShowHelpToList = dropDownLists;
        this.ShowTeamToList = dropDownLists;
        this.ShowModerationLogToList = dropDownLists;
        this.ShowCalendarToList = dropDownLists;
        this.ShowShareTopicToList = dropDownLists;

        this.SpamServiceTypeList = [
            new SelectListItem(this.GetText("ADMIN_COMMON", "DISABLED"), "0"),
            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "SPAM_SERVICE_TYP_3"),
                "3")
        ];

        this.BotSpamServiceTypeList = [
            new SelectListItem(this.GetText("ADMIN_COMMON", "DISABLED"), "0"),
            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "BOT_CHECK_1"),
                "1"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "BOT_CHECK_2"),
                "2"),

            // both services must match (still supported, the option was missing: shown as "Disabled",
            // the next save turned the bot check off)
            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "BOT_CHECK_3"),
                "3"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "BOT_CHECK_4"),
                "4")
        ];

        this.SpamMessageHandlingList = [
            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "SPAM_MESSAGE_0"),
                "0"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "SPAM_MESSAGE_1"),
                "1"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "SPAM_MESSAGE_2"),
                "2"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "SPAM_MESSAGE_3"),
                "3")
        ];

        this.BotHandlingOnRegisterList = [
            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "BOT_MESSAGE_0"),
                "0"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "BOT_MESSAGE_1"),
                "1"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "BOT_MESSAGE_2"),
                "2")
        ];

        this.SendWelcomeNotificationAfterRegisterList = [
            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "WELCOME_NOTIFICATION_0"),
                "0"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "WELCOME_NOTIFICATION_1"),
                "1"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "WELCOME_NOTIFICATION_2"),
                "2")
        ];

        this.EditorEnterModeList =
        [
            new SelectListItem(this.GetText("ADMIN_HOSTSETTINGS", "ENTER_MODE_0"), "0"),
            new SelectListItem(
                this.GetText(
                    "ADMIN_HOSTSETTINGS",
                    "ENTER_MODE_1"),
                "1")
        ];

        this.AvatarStyleList = [.. Enum.GetValues<AvatarStyle>().Select(
            style => new SelectListItem(
                this.GetText("ADMIN_HOSTSETTINGS", $"AVATAR_STYLE_{style.ToInt()}"),
                style.ToInt().ToString()))];
    }


    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <param name="tab">The current tab.</param>
    private async Task BindDataAsync(string tab = null)
    {
        // set tab id
        if (tab.IsSet())
        {
            this.Input.LastTabId = tab;
        }

        this.SetHostPage();

        // the lists are not posted, they are filled for every page (after a post of the cache or the search
        // buttons the selects were empty and a save wrote 0 for all of them)
        this.RenderListItems();

        // load Board Setting collection information...
        var settingCollection = new BoardSettingCollection(this.PageBoardContext.BoardSettings);

        // handle checked fields...
        settingCollection.SettingsBool.Keys.ForEach(
            name =>
            {
                var propertyInfo = this.Input.GetType().GetProperty(name);

                if (propertyInfo is null || propertyInfo.PropertyType.Name != "Boolean"
                                         || !settingCollection.SettingsBool[name].CanRead)
                {
                    return;
                }

                // get the value from the property...
                var value = (bool)Convert.ChangeType(
                    settingCollection.SettingsBool[name].GetValue(this.PageBoardContext.BoardSettings, null),
                    typeof(bool));

                propertyInfo.SetValue(this.Input, Convert.ChangeType(value, propertyInfo.PropertyType), null);
            });

        // handle string fields...
        settingCollection.SettingsString.Keys.ForEach(
            name =>
            {
                var propertyInfo = this.Input.GetType().GetProperty(name);

                if (propertyInfo is null || propertyInfo.PropertyType.Name != "String"
                                         || !settingCollection.SettingsString[name].CanRead)
                {
                    return;
                }

                // get the value from the property...
                var value = (string)Convert.ChangeType(
                    settingCollection.SettingsString[name].GetValue(this.PageBoardContext.BoardSettings, null),
                    typeof(string));

                propertyInfo.SetValue(this.Input, Convert.ChangeType(value, propertyInfo.PropertyType), null);
            });

        // handle int fields...
        settingCollection.SettingsInt.Keys.ForEach(
            name =>
            {
                var propertyInfo = this.Input.GetType().GetProperty(name);

                if (propertyInfo is null || !settingCollection.SettingsInt[name].CanRead)
                {
                    return;
                }

                if (propertyInfo.PropertyType.Name == "Int32")
                {
                    // get the value from the property...
                    var value = (string)Convert.ChangeType(
                        settingCollection.SettingsInt[name].GetValue(this.PageBoardContext.BoardSettings, null),
                        typeof(string));

                    propertyInfo.SetValue(this.Input, Convert.ChangeType(value, propertyInfo.PropertyType), null);
                }
                else if (propertyInfo.PropertyType.Name == "String")
                {
                    // get the value from the property...
                    var value = (string)Convert.ChangeType(
                        settingCollection.SettingsInt[name].GetValue(this.PageBoardContext.BoardSettings, null),
                        typeof(string));

                    propertyInfo.SetValue(this.Input, Convert.ChangeType(value, TypeCode.String), null);
                }
            });

        // special field handling...
        this.Input.AvatarSize = this.PageBoardContext.BoardSettings.AvatarSize != 0
                                    ? this.PageBoardContext.BoardSettings.AvatarSize.ToString()
                                    : string.Empty;
        this.Input.MaxFileSize = this.PageBoardContext.BoardSettings.MaxFileSize != 0
                                     ? this.PageBoardContext.BoardSettings.MaxFileSize.ToString()
                                     : string.Empty;

        this.Input.AlbumImagesSizeMax = this.PageBoardContext.BoardSettings.AlbumImagesSizeMax != 0
                                            ? this.PageBoardContext.BoardSettings.AlbumImagesSizeMax.ToString()
                                            : string.Empty;

        this.Input.EditorEnterMode = this.PageBoardContext.BoardSettings.EditorEnterMode.ToInt();

        this.Input.SQLVersion = this.HtmlEncode(await this.Get<IDbAccess>().GetSqlVersionAsync());

        this.Input.AppCores = SystemInfo.Processors;
        this.Input.AppMemory =
            $"{SystemInfo.AllocatedMemory.ToType<long>() / 1000000} MB of {SystemInfo.MappedMemory.ToType<long>() / 1000000} MB";
        this.Input.AppOsName = SystemInfo.VersionString;
        this.Input.AppRuntime = $".NET {Environment.Version}";

        var backupSupport = await this.Get<IDatabaseBackupService>().GetSupportAsync(true);

        this.Input.DatabaseBackup = backupSupport.IsSupported
                                        ? this.GetText("ADMIN_HOSTSETTINGS", "DATABASE_BACKUP_AVAILABLE")
                                        : this.GetTextFormatted("DATABASE_BACKUP_NOT_AVAILABLE", backupSupport.Reason);
    }

    private void SetHostPage()
    {
        try
        {
            this.PageName = Enum.Parse<ForumPages>($"Host_{this.Input.LastTabId}");
        }
        catch (Exception)
        {
            this.PageName = ForumPages.Host_Setup;
        }
    }

    /// <summary>
    /// Checks the cache key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The check cache key.</returns>
    private bool CheckCacheKey(string key)
    {
        return this.Get<IDataCache>()[key] != null;
    }

    /// <summary>
    /// Removes the cache key.
    /// </summary>
    /// <param name="key">The key.</param>
    private void RemoveCacheKey(string key)
    {
        if (this.CheckCacheKey(key))
        {
            this.Get<IDataCache>().Remove(key);
        }
    }
}