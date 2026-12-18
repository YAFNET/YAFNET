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

namespace YAF.Web.HtmlHelpers;

using YAF.Web.Helpers;

/// <summary>
/// Renders the links of the user menu in the header.
/// </summary>
public static class UserMenuHtmlHelper
{
    /// <summary>
    /// Renders the avatar and the name of the current user, the links to the account, and the groups My Content
    /// and My Settings next to each other (the same links as in the menu of the account pages).
    /// </summary>
    /// <param name="_">The html helper.</param>
    /// <returns>The links, or nothing for guests.</returns>
    public static IHtmlContent UserMenu(this IHtmlHelper _)
    {
        var content = new HtmlContentBuilder();
        var context = BoardContext.Current;

        if (context.IsGuest)
        {
            return content;
        }

        var items = new ProfileMenuItems(context);
        var activePage = items.GetActivePage();

        content.AppendHtml(RenderUser(context));

        var account = new TagBuilder(HtmlTag.Div);

        account.AddCssClass("user-menu-account");

        items.GetAccountItems().ForEach(
            item => account.InnerHtml.AppendHtml(items.RenderLink(item, item.Page == activePage, "dropdown-item")));

        content.AppendHtml(account);

        var groups = new TagBuilder(HtmlTag.Div);

        groups.AddCssClass("user-menu-groups");

        groups.InnerHtml.AppendHtml(
            RenderGroup(
                items,
                "Content",
                items.GetText("ACCOUNT", "MENU_CONTENT"),
                items.GetContentItems(),
                activePage));
        groups.InnerHtml.AppendHtml(
            RenderGroup(
                items,
                "Settings",
                items.GetText("TOOLBAR", "MYSETTINGS"),
                items.GetSettingsItems(),
                activePage));

        content.AppendHtml(groups);

        return content;
    }

    /// <summary>
    /// Renders the avatar and the name of the user.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The avatar and the name.</returns>
    private static TagBuilder RenderUser(BoardContext context)
    {
        var user = new TagBuilder(HtmlTag.Div);

        user.AddCssClass("user-menu-user");

        // the name is next to the avatar
        var avatar = new TagBuilder(HtmlTag.Img) { TagRenderMode = TagRenderMode.SelfClosing };

        avatar.AddCssClass("user-menu-avatar");
        avatar.MergeAttribute(HtmlAttribute.Src, context.Get<IAvatars>().GetAvatarUrlForCurrentUser());
        avatar.MergeAttribute(HtmlAttribute.Alt, string.Empty);

        var name = new TagBuilder(HtmlTag.Span);

        name.AddCssClass("user-menu-name");
        name.InnerHtml.Append(context.PageUser.DisplayOrUserName());

        user.InnerHtml.AppendHtml(avatar);
        user.InnerHtml.AppendHtml(name);

        return user;
    }

    /// <summary>
    /// Renders a group of links with its heading.
    /// </summary>
    /// <param name="menu">The links of the menu.</param>
    /// <param name="name">The name of the group (the id of the heading).</param>
    /// <param name="title">The heading.</param>
    /// <param name="items">The links of the group.</param>
    /// <param name="activePage">The page whose link is active.</param>
    /// <returns>The group.</returns>
    private static TagBuilder RenderGroup(
        ProfileMenuItems menu,
        string name,
        string title,
        List<ProfileMenuItem> items,
        ForumPages? activePage)
    {
        var headerId = $"UserMenu{name}";

        var group = new TagBuilder(HtmlTag.Div);

        group.MergeAttribute(HtmlAttribute.Role, "group");
        group.MergeAttribute("aria-labelledby", headerId);

        var header = new TagBuilder(HtmlTag.Div);

        header.AddCssClass("user-menu-header");
        header.MergeAttribute(HtmlAttribute.Id, headerId);
        header.InnerHtml.Append(title);

        group.InnerHtml.AppendHtml(header);

        items.ForEach(
            item => group.InnerHtml.AppendHtml(menu.RenderLink(item, item.Page == activePage, "dropdown-item")));

        return group;
    }
}
