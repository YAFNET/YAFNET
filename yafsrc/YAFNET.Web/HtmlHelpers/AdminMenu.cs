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

namespace YAF.Web.HtmlHelpers;

/// <summary>
/// Renders the admin menu.
/// </summary>
public static class AdminMenuHtmlHelper
{
    /// <summary>
    /// Renders the items of the admin menu (dropdown items): the admin dashboard and the sub menus with the admin pages
    /// the current user may open.
    /// </summary>
    /// <returns>
    /// The menu items.
    /// </returns>
    public static IHtmlContent AdminMenu(this IHtmlHelper _)
    {
        var content = new HtmlContentBuilder();
        var context = BoardContext.Current;

        return RenderMenuItems(content, context);
    }

    /// <summary>
    /// Renders the admin dashboard item and the sub menus that contain at least one page the current user may open.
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
        var pagesAccess = context.Get<IDataCache>().GetOrSet(
            string.Format(Constants.Cache.AdminPageAccess, context.PageUserID),
            () => context.GetRepository<AdminPageUserAccess>().List(context.PageUserID).ToList());

        // Admin Admin
        content.AppendHtml(
            RenderMenuItem(
                "dropdown-item",
                context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_ADMIN"),
                context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Admin),
                context.CurrentForumPage.PageName == ForumPages.Admin_Admin,
                false,
                "tachometer-alt"));

        // Admin Community Health
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Exists(x => x.PageName == "Admin_CommunityHealth"))
        {
            content.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_COMMUNITYHEALTH"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_CommunityHealth),
                    context.CurrentForumPage.PageName == ForumPages.Admin_CommunityHealth,
                    false,
                    "heart-pulse"));
        }

        // Admin - Settings Menu
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Exists(
                x => x.PageName is "Admin_BoardAnnouncement" or "Admin_Settings" or "Admin_SettingsHistory" or "Admin_Forums" or "Admin_ReplaceWords" or "Admin_BBCodes" or "Admin_TopicStatuses" or "Admin_Themes"))
        {
            content.AppendHtml(RenderAdminSettings(pagesAccess, context));
        }

        // Admin - Spam Protection Menu
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Exists(
                x => x.PageName is "Admin_SpamLog" or "Admin_SpamWords" or "Admin_BannedEmails" or "Admin_BannedIps" or "Admin_BannedNames" or "Admin_BannedUserAgents" or "Admin_BannedCountries"))
        {
            content.AppendHtml(RenderAdminSpamProtection(pagesAccess, context));
        }

        // Admin - Users and Roles Menu
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Exists(
                x => x.PageName is "Admin_ProfileDefinitions" or "Admin_AccessMasks" or "Admin_AccessCheck" or "Admin_Groups" or "Admin_Ranks" or "Admin_Users" or "Admin_Medals" or "Admin_Achievements" or "Admin_Mail" or "Admin_Digest"))
        {
            content.AppendHtml(RenderAdminUsersAndRoles(pagesAccess, context));
        }

        // Admin - Maintenance Menu
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Exists(
                x => x.PageName is "Admin_Attachments" or "Admin_Tags" or "Admin_Prune" or "Admin_Restore" or "Admin_Pm" or "Admin_EventLog"
                    or "Admin_AuditLog"))
        {
            content.AppendHtml(RenderAdminMaintenance(pagesAccess, context));
        }

        return content;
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
    /// Renders the settings sub menu (announcement, settings, forums, replace words, BB codes).
    /// </summary>
    /// <param name="pagesAccess">
    /// The admin pages the current user may open (a host admin may open all).
    /// </param>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// The <c>li</c> with the sub menu.
    /// </returns>
    private static TagBuilder RenderAdminSettings(
        IReadOnlyCollection<AdminPageUserAccess> pagesAccess,
        BoardContext context)
    {
        var listItem = new TagBuilder(HtmlTag.Li);

        listItem.AddCssClass("dropdown dropend");

        listItem.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item dropdown-toggle subdropdown-toggle",
                context.Get<ILocalization>().GetText("ADMINMENU", "SETTINGS"),
                "#",
                context.CurrentForumPage.PageName is ForumPages.Admin_BoardAnnouncement or ForumPages.Admin_Settings or ForumPages.Admin_SettingsHistory
                    or ForumPages.Admin_Forums or ForumPages.Admin_EditForum or ForumPages.Admin_EditCategory or
                    ForumPages.Admin_ReplaceWords or ForumPages.Admin_BBCodes or ForumPages.Admin_EditBBCode or
                    ForumPages.Admin_TopicStatuses or ForumPages.Admin_EditTopicStatus or ForumPages.Admin_Themes,
                true,
                "cogs"));

        var list = new TagBuilder(HtmlTag.Ul);

        list.AddCssClass("dropdown-menu dropdown-submenu");

        // Admin Board Announcement
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_BoardAnnouncement"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_BoardAnnouncement"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BoardAnnouncement),
                    context.CurrentForumPage.PageName == ForumPages.Admin_BoardAnnouncement,
                    false,
                    "bullhorn"));
        }

        // Admin Settings
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Settings"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item dropdown",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_boardsettings"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Settings),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Settings,
                    false,
                    "cogs"));
        }

        // Admin Settings History
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_SettingsHistory"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_SETTINGSHISTORY"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_SettingsHistory),
                    context.CurrentForumPage.PageName == ForumPages.Admin_SettingsHistory,
                    false,
                    "clock-rotate-left"));
        }

        // Admin Forums
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Forums"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_forums"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Forums),
                    context.CurrentForumPage.PageName is ForumPages.Admin_Forums or ForumPages.Admin_EditForum or ForumPages.Admin_EditCategory,
                    false,
                    "layer-group"));
        }

        // Admin ReplaceWords
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_ReplaceWords"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_replacewords"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_ReplaceWords),
                    context.CurrentForumPage.PageName == ForumPages.Admin_ReplaceWords,
                    false,
                    "spell-check"));
        }

        // Admin BBCodes
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_BBCodes"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_bbcode"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BBCodes),
                    context.CurrentForumPage.PageName is ForumPages.Admin_BBCodes or ForumPages.Admin_EditBBCode,
                    false,
                    "plug"));
        }

        // Admin Topic Statuses
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_TopicStatuses"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_TOPICSTATUSES"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_TopicStatuses),
                    context.CurrentForumPage.PageName is ForumPages.Admin_TopicStatuses or ForumPages.Admin_EditTopicStatus,
                    false,
                    "circle-check"));
        }

        // Admin Themes
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Themes"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_THEMES"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Themes),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Themes,
                    false,
                    "palette"));
        }

        listItem.InnerHtml.AppendHtml(list);

        return listItem;
    }

    /// <summary>
    /// Renders the spam protection sub menu (spam log, spam words, banned emails, IPs, names, user agents and countries).
    /// </summary>
    /// <param name="pagesAccess">
    /// The admin pages the current user may open (a host admin may open all).
    /// </param>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// The <c>li</c> with the sub menu.
    /// </returns>
    private static TagBuilder RenderAdminSpamProtection(
        IReadOnlyCollection<AdminPageUserAccess> pagesAccess,
        BoardContext context)
    {
        var listItem = new TagBuilder(HtmlTag.Li);

        listItem.AddCssClass("dropdown dropend");

        listItem.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item dropdown-toggle subdropdown-toggle",
                context.Get<ILocalization>().GetText("ADMINMENU", "Spam_Protection"),
                "#",
                context.CurrentForumPage.PageName is ForumPages.Admin_SpamLog or ForumPages.Admin_SpamWords
                    or ForumPages.Admin_BannedEmails or ForumPages.Admin_BannedIps or ForumPages.Admin_BannedNames
                    or ForumPages.Admin_BannedUserAgents or ForumPages.Admin_BannedCountries,
                true,
                "shield-alt"));

        var list = new TagBuilder(HtmlTag.Ul);

        list.AddCssClass("dropdown-menu dropdown-submenu");

        // Admin SpamLog
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_SpamLog"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_spamlog"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_SpamLog),
                    context.CurrentForumPage.PageName == ForumPages.Admin_SpamLog,
                    false,
                    "book"));
        }

        // Admin SpamWords
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_SpamWords"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_SpamWords"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_SpamWords),
                    context.CurrentForumPage.PageName == ForumPages.Admin_SpamWords,
                    false,
                    "comment-slash"));
        }

        // Admin BannedEmails
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_BannedEmails"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_BannedEmail"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BannedEmails),
                    context.CurrentForumPage.PageName == ForumPages.Admin_BannedEmails,
                    false,
                    "at"));
        }

        // Admin BannedIps
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_BannedIps"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_BannedIp"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BannedIps),
                    context.CurrentForumPage.PageName == ForumPages.Admin_BannedIps,
                    false,
                    "network-wired"));
        }

        // Admin BannedNames
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_BannedNames"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_BannedName"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BannedNames),
                    context.CurrentForumPage.PageName == ForumPages.Admin_BannedNames,
                    false,
                    "user-slash"));
        }

        // Admin BannedUserAgents
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_BannedUserAgents"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_BANNED_USERAGENTS"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BannedUserAgents),
                    context.CurrentForumPage.PageName == ForumPages.Admin_BannedUserAgents,
                    false,
                    "user-secret"));
        }

        // Admin BannedCountries
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_BannedCountries"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "ADMIN_BANNED_COUNTRIES"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_BannedCountries),
                    context.CurrentForumPage.PageName == ForumPages.Admin_BannedCountries,
                    false,
                    "globe"));
        }

        listItem.InnerHtml.AppendHtml(list);

        return listItem;
    }

    /// <summary>
    /// Renders the users and roles sub menu (profile definitions, access masks, roles, ranks, users, medals, achievements, mail, digest).
    /// </summary>
    /// <param name="pagesAccess">
    /// The admin pages the current user may open (a host admin may open all).
    /// </param>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// The <c>li</c> with the sub menu.
    /// </returns>
    private static TagBuilder RenderAdminUsersAndRoles(
        IReadOnlyCollection<AdminPageUserAccess> pagesAccess,
        BoardContext context)
    {
        var listItem = new TagBuilder(HtmlTag.Li);

        listItem.AddCssClass("dropdown dropend");

        listItem.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item dropdown-toggle subdropdown-toggle",
                context.Get<ILocalization>().GetText("ADMINMENU", "UsersandRoles"),
                "#",
                context.CurrentForumPage.PageName is ForumPages.Admin_ProfileDefinitions or ForumPages.Admin_AccessMasks or ForumPages.Admin_EditAccessMask or ForumPages.Admin_AccessCheck or ForumPages.Admin_Groups or ForumPages.Admin_EditGroup or ForumPages.Admin_Ranks or ForumPages.Admin_Users or ForumPages.Admin_EditUser or ForumPages.Admin_EditRank or ForumPages.Admin_Medals or ForumPages.Admin_EditMedal or ForumPages.Admin_Achievements or ForumPages.Admin_EditAchievement or ForumPages.Admin_Mail or ForumPages.Admin_Digest,
                true,
                "users"));

        var list = new TagBuilder(HtmlTag.Ul);

        list.AddCssClass("dropdown-menu dropdown-submenu");

        // Admin ProfileDefinitions
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_ProfileDefinitions"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_ProfileDefinitions"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_ProfileDefinitions),
                    context.CurrentForumPage.PageName == ForumPages.Admin_ProfileDefinitions,
                    false,
                    "id-card"));
        }

        // Admin AccessMasks
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_AccessMasks"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_AccessMasks"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_AccessMasks),
                    context.CurrentForumPage.PageName is ForumPages.Admin_AccessMasks or ForumPages.Admin_EditAccessMask,
                    false,
                    "universal-access"));
        }

        // Admin AccessCheck
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_AccessCheck"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_AccessCheck"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_AccessCheck),
                    context.CurrentForumPage.PageName == ForumPages.Admin_AccessCheck,
                    false,
                    "user-check"));
        }

        // Admin Groups
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Groups"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Groups"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Groups),
                    context.CurrentForumPage.PageName is ForumPages.Admin_Groups or ForumPages.Admin_EditGroup,
                    false,
                    "users"));
        }

        // Admin Users
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Users"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Users"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Users),
                    context.CurrentForumPage.PageName is ForumPages.Admin_EditUser or ForumPages.Admin_Users,
                    false,
                    "users"));
        }

        // Admin Ranks
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Ranks"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Ranks"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Ranks),
                    context.CurrentForumPage.PageName is ForumPages.Admin_Ranks or ForumPages.Admin_EditRank,
                    false,
                    "graduation-cap"));
        }

        // Admin Medals
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Medals"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Medals"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Medals),
                    context.CurrentForumPage.PageName is ForumPages.Admin_Medals or ForumPages.Admin_EditMedal,
                    false,
                    "medal"));
        }

        // Admin Achievements
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Achievements"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Achievements"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Achievements),
                    context.CurrentForumPage.PageName is ForumPages.Admin_Achievements or ForumPages.Admin_EditAchievement,
                    false,
                    "trophy"));
        }

        // Admin Mail
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Mail"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Mail"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Mail),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Mail,
                    false,
                    "envelope"));
        }

        // Admin Digest
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Digest"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Digest"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Digest),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Digest,
                    false,
                    "envelope"));
        }

        listItem.InnerHtml.AppendHtml(list);

        return listItem;
    }

    /// <summary>
    /// Renders the maintenance sub menu (attachments, tags, prune, restore, private messages, event log).
    /// </summary>
    /// <param name="pagesAccess">
    /// The admin pages the current user may open (a host admin may open all).
    /// </param>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// The <c>li</c> with the sub menu.
    /// </returns>
    private static TagBuilder RenderAdminMaintenance(
        IReadOnlyCollection<AdminPageUserAccess> pagesAccess,
        BoardContext context)
    {
        var listItem = new TagBuilder(HtmlTag.Li);

        listItem.AddCssClass("dropdown dropend");

        listItem.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item dropdown-toggle subdropdown-toggle",
                context.Get<ILocalization>().GetText("ADMINMENU", "Maintenance"),
                "#",
                context.CurrentForumPage.PageName is ForumPages.Admin_Attachments or ForumPages.Admin_Tags or
                    ForumPages.Admin_Prune or ForumPages.Admin_Restore or ForumPages.Admin_Pm or ForumPages.Admin_EventLog
                    or ForumPages.Admin_AuditLog,
                true,
                "toolbox"));

        var list = new TagBuilder(HtmlTag.Ul);

        list.AddCssClass("dropdown-menu dropdown-submenu");

        // Admin Attachments
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Attachments"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Attachments"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Attachments),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Attachments,
                    false,
                    "paperclip"));
        }

        // Admin Tags
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Tags"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Tags"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Tags),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Tags,
                    false,
                    "tags"));
        }

        // Admin Prune
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Prune"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Prune"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Prune),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Prune,
                    false,
                    "trash"));
        }

        // Admin Restore
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Restore"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Restore"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Restore),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Restore,
                    false,
                    "trash-restore"));
        }

        // Admin Pm
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_Pm"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_Pm"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Pm),
                    context.CurrentForumPage.PageName == ForumPages.Admin_Pm,
                    false,
                    "envelope-square"));
        }

        // Admin EventLog
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_EventLog"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_EventLog"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_EventLog),
                    context.CurrentForumPage.PageName == ForumPages.Admin_EventLog,
                    false,
                    "book"));
        }

        // Admin AuditLog
        if (context.PageUser.UserFlags.IsHostAdmin || pagesAccess.Any(x => x.PageName == "Admin_AuditLog"))
        {
            list.InnerHtml.AppendHtml(
                RenderMenuItem(
                    "dropdown-item",
                    context.Get<ILocalization>().GetText("ADMINMENU", "admin_AuditLog"),
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Admin_AuditLog),
                    context.CurrentForumPage.PageName == ForumPages.Admin_AuditLog,
                    false,
                    "user-shield"));
        }

        listItem.InnerHtml.AppendHtml(list);

        return listItem;
    }
}