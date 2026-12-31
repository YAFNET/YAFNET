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

using YAF.Web.Helpers;

/// <summary>
/// Renders the navigation of the help pages.
/// </summary>
public static class HelpMenuHtmlHelper
{
    /// <summary>
    /// The id of the menu for small screens, the button opens it.
    /// </summary>
    private const string MenuId = "HelpMenu";

    /// <summary>
    /// Renders the menu of the help pages: an accordion of the help categories with their pages (the category of the
    /// current page is expanded and the page is bold) for large screens, and the same menu as on the account pages (a
    /// button with the current page opens it) for small screens.
    /// </summary>
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    /// <returns>
    /// The accordion and the menu for small screens.
    /// </returns>
    public static IHtmlContent HelpMenu(this IHtmlHelper htmlHelper)
    {
        var context = BoardContext.Current;

        var content = new HtmlContentBuilder();

        var helpNavList = BoardContext.Current.Get<IDataCache>().GetOrSet(
            "HelpNavigation",
            StaticDataHelper.LoadHelpMenuJson);

        var html = new StringBuilder();

        var faqPage = "index";

        if (htmlHelper.ViewContext.HttpContext.Request.RouteValues.TryGetValue("faq", out var routeValue))
        {
            faqPage = routeValue.ToString();
        }

        // Index / Search
        var indexContent =
            $"""<a href="{context.Get<ILinkBuilder>().GetLink(ForumPages.Help, new { faq = "index" })}">{context.Get<ILocalization>().GetText("HELP_INDEX", "INDEX")} / {context.Get<ILocalization>().GetText("BTNSEARCH")}</a>""";

        var indexTitle = context.Get<ILocalization>().GetText("HELP_INDEX", "INDEX");

        // the menu for small screens
        var currentTitle = indexTitle;
        var groups = new List<TagBuilder>
                         {
                             SideMenu.RenderGroup(
                                 $"{MenuId}Index",
                                 indexTitle,
                                 [
                                     RenderLink(
                                         context.Get<ILinkBuilder>().GetLink(ForumPages.Help, new { faq = "index" }),
                                         context.Get<ILocalization>().GetText("BTNSEARCH"),
                                         faqPage is "index" or "search")
                                 ])
                         };

        html.Append("""<nav><div class="accordion">""");

        // Render Index Item
        html.Append("""<div class="accordion-item">""");

        html.AppendFormat(
            """
            <h2 class="accordion-header"><button class="accordion-button{3}" data-bs-toggle="collapse" aria-expanded="{2}" data-bs-target="#{1}" type="button">
                                          {0}
                                      </button></h2>
            """,
            context.Get<ILocalization>().GetText("HELP_INDEX", "INDEX"),
            "index",
            faqPage.Equals("index") ? "true" : "false",
            faqPage.Equals("index") ? "" : " collapsed");

        html.AppendFormat(
            faqPage.Equals("index")
                ? """<ul class="list-unstyled pb-0 accordion-body accordion-collapse collapse show" id="index">"""
                : """<ul class="list-unstyled pb-0 accordion-body accordion-collapse collapse" id="index">""");

        html.AppendFormat(faqPage.Equals("index") ? "<li class=\"fw-bold\">{0}</li>" : "<li>{0}</li>", indexContent);

        html.Append("</ul></div>");

        helpNavList.ForEach(
            category =>
                {
                    var links = new List<TagBuilder>();

                    var expanded = category.HelpPages.Exists(p => p.ToLower().Equals(faqPage));

                    html.Append("""<div class="accordion-item">""");

                    html.AppendFormat(
                        """
                        <h2 class="accordion-header"><button class="accordion-button{3}" data-bs-toggle="collapse" aria-expanded="{2}" data-bs-target="#{1}" type="button">
                                                      {0}
                                                  </button></h2>
                        """,
                        context.Get<ILocalization>().GetText("HELP_INDEX", category.HelpCategory),
                        category.HelpCategory,
                        expanded.ToString().ToLower(),
                        expanded ? "" : " collapsed");

                    html.AppendFormat(
                        expanded
                            ? """<ul class="list-unstyled pb-0 accordion-body accordion-collapse collapse show" id="{0}">"""
                            : """<ul class="list-unstyled pb-0 accordion-body accordion-collapse collapse" id="{0}">""",
                        category.HelpCategory);

                    category.HelpPages.ForEach(
                        helpPage =>
                            {
                                if (helpPage.Equals("REGISTRATION") && context.BoardSettings.DisableRegistrations)
                                {
                                    return;
                                }

                                var isActive = helpPage.ToLower().Equals(faqPage);
                                var title = context.Get<ILocalization>().GetText("HELP_INDEX", $"{helpPage}TITLE");

                                var link = context.Get<ILinkBuilder>().GetLink(
                                    ForumPages.Help,
                                    new { faq = helpPage.ToLower() });

                                if (isActive)
                                {
                                    currentTitle = title;
                                }

                                html.AppendFormat(
                                    """<li><a href="{0}" title="{1}" class="{2}">{1}</a></li>""",
                                    link,
                                    title,
                                    isActive ? "fw-bold" : string.Empty);

                                links.Add(RenderLink(link, title, isActive));
                            });

                    html.Append("</ul></div>");

                    groups.Add(
                        SideMenu.RenderGroup(
                            $"{MenuId}{category.HelpCategory}",
                            context.Get<ILocalization>().GetText("HELP_INDEX", category.HelpCategory),
                            links));
                });

        html.Append("</div></nav>");

        // render the contents of the help menu....
        content.AppendHtml(
            """<div class="col-md-3 d-none d-lg-block">""");

        content.AppendHtml(html.ToString());

        content.AppendHtml("</div>");

        // the menu for small screens
        var menu = new TagBuilder(HtmlTag.Div);
        menu.AddCssClass("side-menu d-lg-none mb-3");
        menu.InnerHtml.AppendHtml(SideMenu.RenderToggle(MenuId, "question-circle", currentTitle));

        var nav = new TagBuilder("nav");
        nav.AddCssClass("collapse");
        nav.MergeAttribute(HtmlAttribute.Id, MenuId);
        nav.MergeAttribute("aria-label", context.Get<ILocalization>().GetText("HELP_INDEX", "TITLE"));

        groups.ForEach(group => nav.InnerHtml.AppendHtml(group));

        menu.InnerHtml.AppendHtml(nav);
        content.AppendHtml(menu);

        return content;
    }

    /// <summary>
    /// Renders a link of the menu for small screens.
    /// </summary>
    /// <param name="url">
    /// The url of the help page.
    /// </param>
    /// <param name="text">
    /// The title of the help page.
    /// </param>
    /// <param name="isActive">
    /// Indicates whether the help page is the current page.
    /// </param>
    /// <returns>The link.</returns>
    private static TagBuilder RenderLink(string url, string text, bool isActive)
    {
        var link = new TagBuilder(HtmlTag.A);

        link.AddCssClass("nav-link");
        link.MergeAttribute(HtmlAttribute.Href, url);

        if (isActive)
        {
            link.AddCssClass("active");
            link.MergeAttribute("aria-current", "page");
        }

        var span = new TagBuilder(HtmlTag.Span);
        span.AddCssClass("side-menu-text");
        span.InnerHtml.Append(text);

        link.InnerHtml.AppendHtml(span);

        return link;
    }
}