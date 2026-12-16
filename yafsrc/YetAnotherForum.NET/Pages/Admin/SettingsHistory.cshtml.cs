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

namespace YAF.Pages.Admin;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

using YAF.Core.Extensions;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// The history of the settings: the saves of the settings pages with the values before and after, a save or a single
/// value can be rolled back. Board admins see (and roll back) only the settings of their board.
/// </summary>
public partial class SettingsHistoryModel : AdminPage
{
    /// <summary>
    /// The versions on a page.
    /// </summary>
    public const int PageSize = 20;

    /// <summary>
    /// A value longer than this (or with a line break) is shown as a block.
    /// </summary>
    private const int LongValue = 80;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsHistoryModel"/> class.
    /// </summary>
    public SettingsHistoryModel()
        : base("ADMIN_SETTINGSHISTORY", ForumPages.Admin_SettingsHistory)
    {
    }

    /// <summary>
    /// Gets or sets the search text (a part of the name of a setting).
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string Q { get; set; }

    /// <summary>
    /// Gets or sets the versions of the page with their changes.
    /// </summary>
    public List<(SettingsVersion Version, List<SettingsChange> Changes)> Versions { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of all versions.
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// Gets or sets the users who saved the settings.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the versions that were rolled back, by id.
    /// </summary>
    public Dictionary<int, SettingsVersion> Reverted { get; set; } = [];

    /// <summary>
    /// Gets or sets the names of the boards (only when there is more than one board).
    /// </summary>
    public Dictionary<int, string> Boards { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether the user sees only the settings of the board (a board admin).
    /// </summary>
    public bool BoardOnly => !this.PageBoardContext.PageUser.UserFlags.IsHostAdmin;

    /// <summary>
    /// The name of a setting for people: the name of its property with spaces (e.g. "Show Moderation Log To").
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>The label.</returns>
    public static string Label(string name)
    {
        var propertyName = SettingsHistory.GetProperty(name)?.Name ?? name;

        return WordStart().Replace(propertyName, " $1").Trim();
    }

    /// <summary>
    /// The value of a setting as HTML: hidden for a secret, yes/no for a switch, the name of an enum value.
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">The value as it is saved.</param>
    /// <returns>The HTML.</returns>
    public string DisplayValue(string name, string value)
    {
        if (SettingsHistory.IsSecret(name))
        {
            return $"<em class=\"text-body-secondary\">{this.GetText("ADMIN_SETTINGSHISTORY", "HIDDEN")}</em>";
        }

        if (value.IsNotSet())
        {
            return $"<em class=\"text-body-secondary\">{this.GetText("ADMIN_SETTINGSHISTORY", "EMPTY_VALUE")}</em>";
        }

        var type = SettingsHistory.GetProperty(name)?.PropertyType;

        if (type == typeof(bool))
        {
            var on = value is "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);

            return this.GetText("COMMON", on ? "YES" : "NO");
        }

        if (type is { IsEnum: true } && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                                     && Enum.IsDefined(type, number))
        {
            return WebUtility.HtmlEncode(Enum.GetName(type, number));
        }

        var encoded = WebUtility.HtmlEncode(value);

        return value.Length > LongValue || value.Contains('\n')
                   ? $"<pre class=\"settings-value mb-0\">{encoded}</pre>"
                   : $"<code class=\"settings-value\">{encoded}</code>";
    }

    /// <summary>
    /// The settings page a version was saved on.
    /// </summary>
    /// <param name="source">The name of the forum page.</param>
    /// <returns>The title of the page.</returns>
    public string SourceName(string source)
    {
        if (source.IsNotSet())
        {
            return string.Empty;
        }

        return this.GetText(
            "ADMINMENU",
            source == nameof(ForumPages.Admin_Settings) ? "ADMIN_BOARDSETTINGS" : source.ToUpperInvariant());
    }

    /// <summary>
    /// Shows the history.
    /// </summary>
    public void OnGet()
    {
        this.BindData();
    }

    /// <summary>
    /// Rolls back the changes of a version, or one value of it.
    /// </summary>
    /// <param name="id">The version.</param>
    /// <param name="name">The setting, or <see langword="null"/> for all settings of the version.</param>
    /// <returns>The page.</returns>
    public IActionResult OnPostRevert(int id, string name = null)
    {
        var (restored, skipped) = this.Get<SettingsHistory>().Revert(id, name, this.BoardOnly, this.PageBoardContext.PageUserID);

        if (restored.Count > 0)
        {
            this.PageBoardContext.SessionNotify(
                string.Format(CultureInfo.CurrentCulture, this.GetText("ADMIN_SETTINGSHISTORY", "RESTORED"), restored.Count),
                MessageTypes.success);
        }

        if (skipped.Count > 0)
        {
            this.PageBoardContext.SessionNotify(
                string.Format(CultureInfo.CurrentCulture, this.GetText("ADMIN_SETTINGSHISTORY", "SKIPPED"), string.Join(", ", skipped.Select(Label))),
                MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_SettingsHistory, new { q = this.Q });
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex().AddLink(this.GetText("ADMIN_SETTINGSHISTORY", "TITLE"));
    }

    /// <summary>
    /// The start of a word in a property name.
    /// </summary>
    [GeneratedRegex("(?<=[a-z0-9])([A-Z])")]
    private static partial Regex WordStart();

    /// <summary>
    /// Loads the versions of the page.
    /// </summary>
    private void BindData()
    {
        var (versions, total) = this.Get<SettingsHistory>().GetVersions(
            this.BoardOnly ? this.PageBoardContext.PageBoardID : null,
            this.BoardOnly,
            this.Q,
            this.PageBoardContext.PageIndex,
            PageSize);

        this.Versions = versions;
        this.Count = total;

        var userIds = versions.Where(v => v.Version.UserID.HasValue).Select(v => v.Version.UserID.Value).Distinct().ToList();

        if (userIds.Count > 0)
        {
            this.Users = this.GetRepository<User>().GetByIds(userIds).ToDictionary(u => u.ID);
        }

        var revertedIds = versions.Where(v => v.Version.RevertOf.HasValue).Select(v => v.Version.RevertOf.Value).Distinct().ToList();

        if (revertedIds.Count > 0)
        {
            this.Reverted = this.GetRepository<SettingsVersion>().GetByIds(revertedIds).ToDictionary(v => v.ID);
        }

        if (!this.BoardOnly)
        {
            var boards = this.GetRepository<Board>().GetAll();

            if (boards.Count > 1)
            {
                this.Boards = boards.ToDictionary(b => b.ID, b => b.Name);
            }
        }
    }
}
