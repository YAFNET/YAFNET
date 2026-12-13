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

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

using YAF.Core.Plugins;
using YAF.Types.Objects;

/// <summary>
/// The links of the plugins in the menus of the forum (see <see cref="IForumMenuItemProvider"/>).
/// </summary>
public static class PluginMenuHtmlHelper
{
    /// <summary>
    /// The key of the menu items of the current request.
    /// </summary>
    private const string ItemsKey = "YAF.PluginMenuItems";

    /// <summary>
    /// Renders the links of the plugins for a menu: list items (<c>li.nav-item</c>) for the main menu, dropdown
    /// items for the user menu and list items with dropdown items for the host menu (after a divider).
    /// </summary>
    /// <param name="_">The html helper.</param>
    /// <param name="menu">The menu.</param>
    /// <returns>The links, or nothing if no plugin adds a link to the menu.</returns>
    public static IHtmlContent PluginMenu(this IHtmlHelper _, ForumMenu menu)
    {
        var content = new HtmlContentBuilder();
        var context = BoardContext.Current;

        if (menu == ForumMenu.User && context.IsGuest || menu == ForumMenu.Host && !context.PageUser.UserFlags.IsHostAdmin)
        {
            return content;
        }

        var httpContext = context.Get<IHttpContextAccessor>().HttpContext;

        var hasItems = false;

        foreach (var item in GetMenuItems(context, httpContext).Where(i => i.Menu == menu))
        {
            var url = GetUrl(context, httpContext, item);

            if (url.IsNotSet())
            {
                continue;
            }

            var isActive = httpContext is not null && item.Url.IsNotSet() &&
                           string.Equals(httpContext.Request.Path.Value, url.Split('?')[0], StringComparison.OrdinalIgnoreCase);

            // the links of the plugins are separated from the links of the forum in the dropdown menus
            if (!hasItems && menu != ForumMenu.Main)
            {
                content.AppendHtml(
                    menu == ForumMenu.User
                        ? "<div class=\"dropdown-divider\"></div>"
                        : "<li><hr class=\"dropdown-divider\"></li>");
            }

            hasItems = true;

            var link = RenderLink(item, url, isActive, menu == ForumMenu.Main ? "nav-link" : "dropdown-item");

            if (menu == ForumMenu.User)
            {
                content.AppendHtml(link);
                continue;
            }

            var listItem = new TagBuilder(HtmlTag.Li);

            if (menu == ForumMenu.Main)
            {
                listItem.AddCssClass("nav-item");
            }

            listItem.InnerHtml.AppendHtml(link);

            content.AppendHtml(listItem);
        }

        return content;
    }

    /// <summary>
    /// Gets the menu items of all plugins for the current request (the providers are asked once per request).
    /// A provider that fails is logged and left out, the page is still shown.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="httpContext">The http context.</param>
    /// <returns>The menu items, sorted.</returns>
    private static List<ForumMenuItem> GetMenuItems(BoardContext context, HttpContext httpContext)
    {
        if (httpContext?.Items[ItemsKey] is List<ForumMenuItem> cached)
        {
            return cached;
        }

        var items = new List<ForumMenuItem>();

        foreach (var provider in context.Get<IEnumerable<IForumMenuItemProvider>>())
        {
            try
            {
                items.AddRange(provider.GetMenuItems(context)?.Where(item => item is not null && item.Text.IsSet()) ?? []);
            }
            catch (Exception ex)
            {
                context.Get<ILogger<ForumMenuItem>>().Error(ex, $"The menu items of the plugin {provider.GetType().FullName} failed");
            }
        }

        items = [.. items.OrderBy(item => item.SortOrder)];

        if (httpContext is not null)
        {
            httpContext.Items[ItemsKey] = items;
        }

        return items;
    }

    /// <summary>
    /// Gets the url of a menu item: its url, or the link to its page (in the area of the forum, if any).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="httpContext">The http context.</param>
    /// <param name="item">The menu item.</param>
    /// <returns>The url, or null if the page does not exist.</returns>
    private static string GetUrl(BoardContext context, HttpContext httpContext, ForumMenuItem item)
    {
        if (item.Url.IsSet())
        {
            return item.Url;
        }

        if (item.Page.IsNotSet() || httpContext is null)
        {
            return null;
        }

        var routeValues = new RouteValueDictionary(item.RouteValues);

        var area = item.Area.IsSet() ? item.Area : context.Get<BoardConfiguration>().Area;

        routeValues["area"] = area.IsSet() ? area : null;

        // the link generator does not return null for a page that does not exist, it builds a link to another
        // endpoint with the page as query value (e.g. /?page=%2FMyPage)
        if (!PageExists(context, item.Page, area))
        {
            return null;
        }

        return context.Get<LinkGenerator>().GetPathByPage(httpContext, item.Page, values: routeValues);
    }

    /// <summary>
    /// Checks if the Razor page exists in the area.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="page">The page, e.g. <c>/MyPage</c>.</param>
    /// <param name="area">The area, empty for none.</param>
    /// <returns>True if the page exists.</returns>
    private static bool PageExists(BoardContext context, string page, string area)
    {
        return context.Get<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<PageActionDescriptor>()
            .Any(descriptor => string.Equals(descriptor.ViewEnginePath, page, StringComparison.OrdinalIgnoreCase) &&
                               string.Equals(descriptor.AreaName ?? string.Empty, area ?? string.Empty, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Renders the link of a menu item.
    /// </summary>
    /// <param name="item">The menu item.</param>
    /// <param name="url">The url.</param>
    /// <param name="isActive">Is it the current page.</param>
    /// <param name="cssClass">The css class.</param>
    /// <returns>The link.</returns>
    private static TagBuilder RenderLink(ForumMenuItem item, string url, bool isActive, string cssClass)
    {
        var link = new TagBuilder(HtmlTag.A);

        link.AddCssClass(isActive ? $"{cssClass} active" : cssClass);

        link.MergeAttribute(HtmlAttribute.Href, url);
        link.MergeAttribute(HtmlAttribute.Role, HtmlTag.Button);
        link.MergeAttribute("data-plugin-menu-item", item.Menu.ToString());

        if (isActive)
        {
            link.MergeAttribute("aria-current", "page");
        }

        if (item.Title.IsSet())
        {
            link.MergeAttribute(HtmlAttribute.Title, item.Title);
            link.MergeAttribute("data-bs-toggle", "tooltip");
        }

        if (item.NewWindow)
        {
            link.MergeAttribute("target", "_blank");
            link.MergeAttribute(HtmlAttribute.Rel, "noopener");
        }

        if (item.Icon.IsSet())
        {
            var iconTag = new TagBuilder(HtmlTag.I);

            iconTag.AddCssClass($"fas fa-{item.Icon} fa-fw me-1");

            link.InnerHtml.AppendHtml(iconTag);
        }

        link.InnerHtml.Append(item.Text);

        return link;
    }
}
