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
/// HTML helpers for the forum list of the board index.
/// </summary>
public static class CategoryListHelpers
{
    /// <param name="htmlHelper">The html helper.</param>
    extension(IHtmlHelper htmlHelper)
    {
        /// <summary>
        /// Renders the icon of a forum: the forum image if one is set, otherwise the layer-group icon that opens the icon
        /// legend (green with new posts, with a lock if the forum is locked). The image gets a CSS class and a tooltip
        /// for the same states.
        /// </summary>
        /// <param name="item">
        /// The forum.
        /// </param>
        /// <param name="lastRead">
        /// The time the current user last read the forum.
        /// </param>
        /// <returns>
        /// The icon or image.
        /// </returns>
        public IHtmlContent GetForumIcon(ForumRead item, DateTime lastRead)
        {
            var content = new HtmlContentBuilder();

            var lastPosted = item.LastPosted ?? lastRead;

            if (item.ImageURL.IsNotSet())
            {
                var forumIconNew = htmlHelper.Icon("layer-group", "text-success", "fas", "fa-2x");

                var forumIconNormal = htmlHelper
                    .Icon("layer-group", "text-secondary", "fas", "fa-2x");

                var forumIconLocked = htmlHelper.IconStack(
                    "layer-group",
                    "text-secondary",
                    "lock",
                    "text-warning",
                    "fa-1x");

                var iconLink = new TagBuilder(HtmlTag.A);

                iconLink.MergeAttribute(HtmlAttribute.Tabindex, "0");
                iconLink.MergeAttribute(HtmlAttribute.Role, HtmlTag.Button);
                iconLink.MergeAttribute("data-bs-toggle", "popover");
                iconLink.MergeAttribute(HtmlAttribute.Href, "#");
                iconLink.MergeAttribute(HtmlAttribute.AriaLabel, "icon-legend");

                iconLink.AddCssClass("btn btn-link m-0 p-0 forum-icon-legend-popvover");

                if (item.ForumFlags.IsLocked)
                {
                    iconLink.InnerHtml.AppendHtml(forumIconLocked);
                }
                else if (lastPosted > lastRead && item.ReadAccess)
                {
                    iconLink.InnerHtml.AppendHtml(forumIconNew);
                }
                else
                {
                    iconLink.InnerHtml.AppendHtml(forumIconNormal);
                }

                content.AppendHtml(iconLink);
            }
            else
            {
                var forumImage = new TagBuilder(HtmlTag.Img);

                var imageUrl = item.ImageURL.Contains('/')
                    ? item.ImageURL
                    : $"/{BoardContext.Current.Get<BoardFolders>().Forums}/{item.ImageURL}";

                forumImage.MergeAttribute(HtmlAttribute.Src, imageUrl);
                forumImage.MergeAttribute("data-bs-toggle", "tooltip");

                // Highlight custom icon images and add tool tips to them.
                if (item.ForumFlags.IsLocked)
                {
                    forumImage.AddCssClass("forum_customimage_locked");
                    forumImage.MergeAttribute(
                        HtmlAttribute.Alt,
                        BoardContext.Current.Get<ILocalization>().GetText("ICONLEGEND", "FORUM_LOCKED"));
                    forumImage.MergeAttribute(
                        HtmlAttribute.Title,
                        BoardContext.Current.Get<ILocalization>().GetText("ICONLEGEND", "FORUM_LOCKED"));
                }
                else if (lastPosted > lastRead && item.ReadAccess)
                {
                    // like the icon: the new posts of a forum without read access are not shown
                    forumImage.AddCssClass("forum_customimage_newposts");
                    forumImage.MergeAttribute(
                        HtmlAttribute.Alt,
                        BoardContext.Current.Get<ILocalization>().GetText("ICONLEGEND", "NEW_POSTS"));
                    forumImage.MergeAttribute(
                        HtmlAttribute.Title,
                        BoardContext.Current.Get<ILocalization>().GetText("ICONLEGEND", "NEW_POSTS"));
                }
                else
                {
                    forumImage.AddCssClass("forum_customimage_nonewposts");
                    forumImage.MergeAttribute(
                        HtmlAttribute.Alt,
                        BoardContext.Current.Get<ILocalization>().GetText("ICONLEGEND", "NO_NEW_POSTS"));
                    forumImage.MergeAttribute(
                        HtmlAttribute.Title,
                        BoardContext.Current.Get<ILocalization>().GetText("ICONLEGEND", "NO_NEW_POSTS"));
                }

                content.AppendHtml(forumImage);
            }

            return content;
        }

        /// <summary>
        /// Renders the link to a forum with its name and styles (the description is the tooltip); a forum with a remote
        /// url links to that url in a new window. A forum the current user can't read is rendered as text with the
        /// "no access" notice.
        /// </summary>
        /// <param name="item">
        /// The forum.
        /// </param>
        /// <returns>
        /// The link, or the text if the user can't read the forum.
        /// </returns>
        public IHtmlContent GetForumLink(ForumRead item)
        {
            var content = new HtmlContentBuilder();

            if (item.ReadAccess)
            {
                var title = item.Description.IsSet()
                    ? item.Description
                    : BoardContext.Current.Get<ILocalization>().GetText("COMMON", "VIEW_FORUM");

                var link = new TagBuilder(HtmlTag.A);

                link.MergeAttribute("data-bs-toggle", "tooltip");

                // the styles of the forum name (Admin > Edit Forum, they were saved but never used)
                if (item.Styles.IsSet())
                {
                    link.MergeAttribute(HtmlAttribute.Style, BoardContext.Current.Get<IStyleTransform>().Decode(item.Styles));
                }

                link.InnerHtml.AppendHtml(htmlHelper.HtmlEncode(item.Forum));

                if (item.RemoteURL.IsSet())
                {
                    link.MergeAttribute("href", item.RemoteURL);
                    link.MergeAttribute(HtmlAttribute.Title, BoardContext.Current.Get<ILocalization>().GetText("COMMON", "VIEW_FORUM"));
                    link.MergeAttribute(HtmlAttribute.Target, "_blank");

                    var icon = new TagBuilder(HtmlTag.I);

                    icon.AddCssClass("fas fa-external-link-alt ms-1");

                    link.InnerHtml.AppendHtml(icon);
                }
                else
                {
                    link.MergeAttribute(
                        HtmlAttribute.Href,
                        BoardContext.Current.Get<ILinkBuilder>().GetForumLink(item.ForumID, item.Forum));
                    link.MergeAttribute(HtmlAttribute.Title, title);
                }

                link.MergeAttribute(
                    HtmlAttribute.Href,
                    item.RemoteURL.IsSet()
                        ? item.RemoteURL
                        : BoardContext.Current.Get<ILinkBuilder>().GetForumLink(item.ForumID, item.Forum));

                content.AppendHtml(link);
            }
            else
            {
                // no access to this forum
                content.AppendHtml($"<span class=\"small\">{htmlHelper.HtmlEncode(item.Forum)} {BoardContext.Current.Get<ILocalization>().GetText("NO_FORUM_ACCESS")}</span>");
            }

            return content;
        }

        /// <summary>
        /// The moderators of a forum ("Moderators: A, B, C +2"), nothing when the forum has no moderators.
        /// </summary>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <returns>
        /// The line with the moderators (the first five as user links, the others in a tooltip).
        /// </returns>
        public async Task<IHtmlContent> ForumModeratorsAsync(int forumId)
        {
            const int shownModerators = 5;

            var context = BoardContext.Current;

            var moderators = (await context.Get<DataBroker>().GetModeratorsAsync())
                .Where(x => x.ForumID == forumId)
                .DistinctBy(x => x.ModeratorID)
                .ToList();

            var content = new HtmlContentBuilder();

            if (moderators.Count == 0)
            {
                return content;
            }

            string NameOf(SimpleModerator moderator) =>
                context.BoardSettings.EnableDisplayName && moderator.DisplayName.IsSet()
                    ? moderator.DisplayName
                    : moderator.Name;

            var line = new TagBuilder(HtmlTag.Div);

            line.AddCssClass("forum-moderators");

            var label = new TagBuilder(HtmlTag.Span);

            label.AddCssClass("forum-moderators-label");

            label.InnerHtml.AppendHtml(htmlHelper.Icon("user-secret", "text-secondary"));
            label.InnerHtml.Append($"{context.Get<ILocalization>().GetText("DEFAULT", "MODERATORS")}:");

            line.InnerHtml.AppendHtml(label);

            moderators.Take(shownModerators).ForEach(
                moderator => line.InnerHtml.AppendHtml(
                    htmlHelper.UserLink(moderator.ModeratorID, NameOf(moderator), moderator.Suspended, moderator.Style)));

            if (moderators.Count > shownModerators)
            {
                // the other moderators as a tooltip
                var more = new TagBuilder(HtmlTag.Span);

                more.AddCssClass("forum-moderators-more badge bg-secondary-subtle text-secondary-emphasis");

                more.MergeAttribute(
                    HtmlAttribute.Title,
                    string.Join(", ", moderators.Skip(shownModerators).Select(NameOf)));
                more.MergeAttribute("data-bs-toggle", "tooltip");

                more.InnerHtml.Append($"+{moderators.Count - shownModerators}");

                line.InnerHtml.AppendHtml(more);
            }

            return content.AppendHtml(line);
        }

        /// <summary>
        /// Renders the small link to a sub forum (to the remote url if one is set). A sub forum the current user can't
        /// read is rendered as text with the "no access" notice.
        /// </summary>
        /// <param name="item">
        /// The sub forum.
        /// </param>
        /// <returns>
        /// The link, or the text if the user can't read the sub forum.
        /// </returns>
        public IHtmlContent GetSubForumLink(ForumRead item)
        {
            var content = new HtmlContentBuilder();

            if (item.ReadAccess)
            {
                var title = item.Description.IsSet()
                    ? item.Description
                    : BoardContext.Current.Get<ILocalization>().GetText("COMMON", "VIEW_FORUM");

                var link = new TagBuilder(HtmlTag.A);

                link.AddCssClass("card-link small");

                link.MergeAttribute("data-bs-toggle", "tooltip");

                // the styles of the forum name (Admin > Edit Forum, they were saved but never used)
                if (item.Styles.IsSet())
                {
                    link.MergeAttribute(HtmlAttribute.Style, BoardContext.Current.Get<IStyleTransform>().Decode(item.Styles));
                }

                link.InnerHtml.AppendHtml(BoardContext.Current.CurrentForumPage.HtmlEncode(item.Forum));

                link.MergeAttribute(HtmlAttribute.Href, BoardContext.Current.Get<ILinkBuilder>().GetForumLink(item.ForumID, item.Forum));
                link.MergeAttribute(HtmlAttribute.Title, title);

                link.MergeAttribute(
                    HtmlAttribute.Href,
                    item.RemoteURL.IsSet()
                        ? item.RemoteURL
                        : BoardContext.Current.Get<ILinkBuilder>().GetForumLink(item.ForumID, item.Forum));

                content.AppendHtml(link);
            }
            else
            {
                // no access to this forum
                content.AppendHtml($"<span class=\"small\">{htmlHelper.HtmlEncode(item.Forum)} {BoardContext.Current.Get<ILocalization>().GetText("NO_FORUM_ACCESS")}</span>");
            }

            return content;
        }

        /// <summary>
        /// Gets the sub forums of a forum (from the forums of the session), at most as many as the board setting
        /// allows in the forum list.
        /// </summary>
        /// <param name="item">
        /// The forum.
        /// </param>
        /// <returns>
        /// The sub forums.
        /// </returns>
        public IEnumerable<ForumRead> GetSubForums(ForumRead item)
        {
            return BoardContext.Current.Get<ISessionService>().Forums.Where(forum => forum.ParentID == item.ForumID)
                .Take(BoardContext.Current.BoardSettings.SubForumsInForumList);
        }
    }
}