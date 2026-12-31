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

namespace YAF.Web.TagHelpers;

using YAF.Web.Helpers;

/// <summary>
/// Renders the <c>&lt;profileMenu&gt;</c> tag: the navigation of the account pages and the own content (messages,
/// friends, topics, drafts, ...) of the current user.
/// </summary>
[HtmlTargetElement("profileMenu")]
public class ProfileMenuTagHelper : TagHelper, IHaveServiceLocator, IHaveLocalization
{
    /// <summary>
    /// The id of the menu, the button on small screens opens it.
    /// </summary>
    private const string MenuId = "ProfileMenu";

    /// <summary>
    ///   Gets Localization.
    /// </summary>
    public ILocalization Localization => field ??= this.Get<ILocalization>();

    /// <summary>
    ///   Gets PageContext.
    /// </summary>
    public BoardContext PageContext => BoardContext.Current;

    /// <summary>
    ///   Gets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => this.PageContext.ServiceLocator;

    /// <summary>
    /// Renders the links in groups (account, content, settings), only the pages the board settings and the
    /// permissions of the user allow. On small screens the menu is closed, a button with the current page opens it.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="output">
    /// The output.
    /// </param>
    /// <returns>A completed task.</returns>
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = HtmlTag.Div;
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute(HtmlAttribute.Class, "side-menu profile-menu");

        var accountTitle = this.GetText("TOOLBAR", "MYPROFILE");
        var items = new ProfileMenuItems(this.PageContext);
        var account = items.GetAccountItems();
        var content = items.GetContentItems();
        var settings = items.GetSettingsItems();

        var activePage = items.GetActivePage();
        var current = account.Concat(content).Concat(settings).FirstOrDefault(item => item.Page == activePage);

        output.Content.AppendHtml(
            SideMenu.RenderToggle(MenuId, current?.Icon ?? "address-card", current?.Text ?? accountTitle));

        var nav = new TagBuilder("nav");

        nav.AddCssClass("collapse d-lg-block");
        nav.MergeAttribute(HtmlAttribute.Id, MenuId);
        nav.MergeAttribute("aria-label", accountTitle);

        nav.InnerHtml.AppendHtml(RenderGroup(items, "Account", accountTitle, account, activePage));
        nav.InnerHtml.AppendHtml(
            RenderGroup(items, "Content", this.GetText("ACCOUNT", "MENU_CONTENT"), content, activePage));
        nav.InnerHtml.AppendHtml(
            RenderGroup(items, "Settings", this.GetText("TOOLBAR", "MYSETTINGS"), settings, activePage));

        output.Content.AppendHtml(nav);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Renders a group of links with its heading.
    /// </summary>
    /// <param name="menu">
    /// The links of the menu.
    /// </param>
    /// <param name="name">
    /// The name of the group (the id of the heading).
    /// </param>
    /// <param name="title">
    /// The heading.
    /// </param>
    /// <param name="items">
    /// The links of the group.
    /// </param>
    /// <param name="activePage">
    /// The page whose link is active.
    /// </param>
    /// <returns>The group.</returns>
    private static TagBuilder RenderGroup(
        ProfileMenuItems menu,
        string name,
        string title,
        List<ProfileMenuItem> items,
        ForumPages? activePage)
    {
        return SideMenu.RenderGroup(
            $"{MenuId}{name}",
            title,
            items.Select(item => menu.RenderLink(item, item.Page == activePage, "nav-link")));
    }
}