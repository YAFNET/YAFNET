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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Web.HtmlHelpers;

/// <summary>
/// Renders the host menu.
/// </summary>
public static class HostMenuHtmlHelper
{
    /// <summary>
    /// Renders the items of the host menu (dropdown items) for a host admin.
    /// </summary>
    /// <returns>
    /// The menu items, or nothing if the current user is no host admin.
    /// </returns>
    public static IHtmlContent HostMenu(this IHtmlHelper _)
    {
        var content = new HtmlContentBuilder();
        var context = BoardContext.Current;

        return RenderMenuItems(content, context);
    }

    /// <summary>
    /// Renders the host settings sub menu, the boards, page access, languages, mail queue, the database sub menu and
    /// restart app items (only for a host admin).
    /// </summary>
    /// <param name="content">
    /// The content the items are added to.
    /// </param>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// The content.
    /// </returns>
    private static HtmlContentBuilder RenderMenuItems(HtmlContentBuilder content, BoardContext context)
    {
        if (!context.PageUser.UserFlags.IsHostAdmin)
        {
            return content;
        }

        // Host - Settings Menu
        content.AppendHtml(RenderSettingsMenu(context));

        // Host - Boards
        content.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_BOARDS"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Boards),
                context.CurrentForumPage.PageName is ForumPages.Admin_Boards or ForumPages.Admin_EditBoard,
                false,
                "globe"));

        // Host - Page Access
        content.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_PAGEACCESSLIST"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_PageAccessList),
                context.CurrentForumPage.PageName is ForumPages.Admin_PageAccessList or ForumPages.Admin_PageAccessEdit,
                false,
                "building"));

        // Host - Languages (the language files are used by all boards)
        content.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "admin_Languages"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Languages),
                context.CurrentForumPage.PageName is ForumPages.Admin_Languages or ForumPages.Admin_EditLanguage,
                false,
                "language"));

        // Host - Mail Queue (the mails of all boards)
        content.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "admin_MailQueue"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_MailQueue),
                context.CurrentForumPage.PageName == ForumPages.Admin_MailQueue,
                false,
                "paper-plane"));

        // Host - Database Menu
        content.AppendHtml(RenderDatabaseMenu(context));

        // Host - Restart App (it stops the application of all boards)
        content.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "admin_RestartApp"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_RestartApp),
                context.CurrentForumPage.PageName == ForumPages.Admin_RestartApp,
                false,
                "sync"));

#if DEBUG
        // Host - Test Generator
        content.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                "Test Generator",
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_TestData),
                context.CurrentForumPage.PageName == ForumPages.Admin_TestData,
                false,
                "vial-virus"));
#endif

        return content;
    }

    /// <summary>
    /// Renders the database sub menu (re-index, run SQL, backup).
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// The <c>li</c> with the sub menu.
    /// </returns>
    private static TagBuilder RenderDatabaseMenu(BoardContext context)
    {
        var listItem = new TagBuilder(HtmlTag.Li);

        listItem.AddCssClass("dropdown dropend");

        listItem.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item dropdown-toggle subdropdown-toggle",
                context.Get<ILocalization>().GetText("ADMINMENU", "Database"),
                "#",
                context.CurrentForumPage.PageName is ForumPages.Admin_ReIndex or ForumPages.Admin_RunSql or ForumPages.Admin_Backup,
                true,
                "database"));

        var list = new TagBuilder(HtmlTag.Ul);

        list.AddCssClass("dropdown-menu dropdown-submenu");

        // ReIndex
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "admin_ReIndex"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_ReIndex),
                context.CurrentForumPage.PageName == ForumPages.Admin_ReIndex,
                false,
                "database"));

        // RunSql
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "admin_RunSql"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_RunSql),
                context.CurrentForumPage.PageName == ForumPages.Admin_RunSql,
                false,
                "database"));

        // Backup: only when a backup can be made (e.g. not on a shared hosting
        // without a backup folder that SQL Server and the application share)
        if (context.Get<IDatabaseBackupService>().GetSupport().IsSupported)
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Backup"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Backup),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Backup,
                    false,
                    "database"));
        }

        listItem.InnerHtml.AppendHtml(list);

        return listItem;
    }

    /// <summary>
    /// Renders a menu link with an icon and the text, in an <c>li</c>; a dropdown toggle is rendered as the link only.
    /// </summary>
    /// <param name="cssClass">
    /// The CSS class of the link.
    /// </param>
    /// <param name="linkText">
    /// The link text (also the tooltip).
    /// </param>
    /// <param name="linkUrl">
    /// The link URL.
    /// </param>
    /// <param name="isActive">
    /// Whether the link is the current page (adds the <c>active</c> class).
    /// </param>
    /// <param name="isDropDownToggle">
    /// Whether the link opens a sub menu.
    /// </param>
    /// <param name="iconName">
    /// The name of the icon without the <c>fa-</c> prefix.
    /// </param>
    /// <returns>
    /// The <c>li</c> with the link, or the link of a dropdown toggle.
    /// </returns>
    private static TagBuilder RenderMenuItem(
        string cssClass,
        string linkText,
        string linkUrl,
        bool isActive,
        bool isDropDownToggle,
        string iconName)
    {
        var link = new TagBuilder(HtmlTag.A);

        link.AddCssClass(isActive ? $"{cssClass} active" : cssClass);

        link.MergeAttribute(HtmlAttribute.Rel, "nofollow");
        link.MergeAttribute(HtmlAttribute.Role, HtmlTag.Button);
        link.MergeAttribute("data-bs-toggle", isDropDownToggle ? "dropdown" : "tooltip");
        link.MergeAttribute(HtmlAttribute.Href, linkUrl);
        link.MergeAttribute(HtmlAttribute.Title, linkText);

        // Icon
        var iconTag = new TagBuilder(HtmlTag.I);

        iconTag.AddCssClass($"fas fa-{iconName} me-1");

        iconTag.TagRenderMode = TagRenderMode.Normal;

        link.InnerHtml.AppendHtml(iconTag);

        // Text
        link.InnerHtml.Append(linkText);

        if (isDropDownToggle)
        {
            return link;
        }

        var listItem = new TagBuilder(HtmlTag.Li);
        listItem.InnerHtml.AppendHtml(link);

        return listItem;
    }

    /// <summary>
    /// Renders the host settings sub menu (the tabs of the host settings page).
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// The <c>li</c> with the sub menu.
    /// </returns>
    private static TagBuilder RenderSettingsMenu(
        BoardContext context)
    {
        var listItem = new TagBuilder(HtmlTag.Li);

        listItem.AddCssClass("dropdown dropend");

        var currentPageName = Enum.GetName(context.CurrentForumPage.PageName);

        var isActive = currentPageName != null && currentPageName.StartsWith("Host_");

        const string cssClassItem = "dropdown-item";
        const string page = "ADMIN_HOSTSETTINGS";

		listItem.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item dropdown-toggle subdropdown-toggle",
                context.Get<ILocalization>().GetText("ADMINMENU", page),
                "#",
                isActive,
                true,
                "cogs"));

        var list = new TagBuilder(HtmlTag.Ul);

        list.AddCssClass("dropdown-menu dropdown-submenu");


		// Host - Server Info
		list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HEADER_SERVER_INFO"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "ServerInfo" }),
                context.CurrentForumPage.PageName == ForumPages.Host_ServerInfo,
                false,
                "server"));

        // Host - Setup
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HEADER_SETUP"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Setup" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Setup,
                false,
                "gears"));

        // Host - Features
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_FEATURES"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Features" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Features,
                false,
                "wand-sparkles"));

        // Host - Display
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_DISPLAY"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Display" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Display,
                false,
                "display"));

        // Host - Adverts
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_ADVERTS"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Adverts" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Adverts,
                false,
                "rectangle-ad"));

        // Host - Permissions
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_PERMISSION"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Permission" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Permission,
                false,
                "user-lock"));

        // Host - Avatars
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_AVATARS"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Avatars" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Avatars,
                false,
                "user-tie"));

        // Host - Cache
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_CACHE"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Cache" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Cache,
                false,
                "memory"));

        // Host - Search
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_SEARCH"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Search" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Search,
                false,
                "magnifying-glass"));

        // Host - Logs
        list.InnerHtml.AppendHtml(
            RenderMenuItem(
                cssClassItem,
                context.Get<ILocalization>().GetText(page, "HOST_LOG"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_HostSettings, new { tab = "Log" }),
                context.CurrentForumPage.PageName == ForumPages.Host_Log,
                false,
                "book"));

        listItem.InnerHtml.AppendHtml(list);

        return listItem;
    }
}