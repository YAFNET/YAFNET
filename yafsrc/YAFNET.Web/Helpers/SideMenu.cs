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

namespace YAF.Web.Helpers;

/// <summary>
/// The parts of the side menus (account pages, help): on small screens the menu is closed, a button with the current
/// page opens it.
/// </summary>
internal static class SideMenu
{
    /// <summary>
    /// Renders the button that opens the menu on small screens, with the icon and the name of the current page.
    /// </summary>
    /// <param name="menuId">
    /// The id of the menu.
    /// </param>
    /// <param name="iconName">
    /// The name of the icon without the <c>fa-</c> prefix.
    /// </param>
    /// <param name="text">
    /// The name of the current page.
    /// </param>
    /// <returns>The button.</returns>
    public static TagBuilder RenderToggle(string menuId, string iconName, string text)
    {
        var button = new TagBuilder(HtmlTag.Button);

        button.AddCssClass("side-menu-toggle btn btn-outline-secondary d-lg-none collapsed");
        button.MergeAttribute(HtmlAttribute.Type, "button");
        button.MergeAttribute("data-bs-toggle", "collapse");
        button.MergeAttribute("data-bs-target", $"#{menuId}");
        button.MergeAttribute("aria-controls", menuId);
        button.MergeAttribute("aria-expanded", "false");

        button.InnerHtml.AppendHtml(ProfileMenuItems.RenderIcon(iconName));

        var span = new TagBuilder(HtmlTag.Span);
        span.AddCssClass("side-menu-text");
        span.InnerHtml.Append(text);

        button.InnerHtml.AppendHtml(span);
        button.InnerHtml.AppendHtml(ProfileMenuItems.RenderIcon("chevron-down"));

        return button;
    }

    /// <summary>
    /// Renders a group of links with its heading.
    /// </summary>
    /// <param name="headerId">
    /// The id of the heading.
    /// </param>
    /// <param name="title">
    /// The heading.
    /// </param>
    /// <param name="links">
    /// The links of the group.
    /// </param>
    /// <returns>The group.</returns>
    public static TagBuilder RenderGroup(string headerId, string title, IEnumerable<TagBuilder> links)
    {
        var group = new TagBuilder(HtmlTag.Div);
        group.AddCssClass("side-menu-group");

        var header = new TagBuilder(HtmlTag.Div);
        header.AddCssClass("side-menu-header");
        header.MergeAttribute(HtmlAttribute.Id, headerId);
        header.InnerHtml.Append(title);

        var list = new TagBuilder(HtmlTag.Ul);
        list.AddCssClass("nav nav-pills flex-column");
        list.MergeAttribute("aria-labelledby", headerId);

        foreach (var link in links)
        {
            var listItem = new TagBuilder(HtmlTag.Li);

            listItem.AddCssClass("nav-item");
            listItem.InnerHtml.AppendHtml(link);

            list.InnerHtml.AppendHtml(listItem);
        }

        group.InnerHtml.AppendHtml(header);
        group.InnerHtml.AppendHtml(list);

        return group;
    }
}
