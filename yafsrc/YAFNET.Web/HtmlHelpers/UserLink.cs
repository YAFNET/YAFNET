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

using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Renders the link to the profile of a user.
/// </summary>
public static class UserLinkHtmlHelper
{
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    extension(IHtmlHelper htmlHelper)
    {
        /// <summary>
        /// Renders the link to the profile of the user with the display or user name, the style and the online status.
        /// </summary>
        /// <param name="user">
        /// The user.
        /// </param>
        /// <returns>
        /// The link.
        /// </returns>
        public IHtmlContent UserLink(User user)
        {
            return htmlHelper.UserLink(user.ID, user.DisplayOrUserName(), user.Suspended, user.UserStyle);
        }

        /// <summary>
        /// Renders the name of a crawler (as text without a link).
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="crawler">
        /// The name of the crawler.
        /// </param>
        /// <returns>
        /// The <c>span</c> with the name of the crawler.
        /// </returns>
        public IHtmlContent UserLink(int userId,
            string crawler)
        {
            return htmlHelper.UserLink(userId, null, null, string.Empty, false, false, false, string.Empty, crawler);
        }

        /// <summary>
        /// Renders the link to the profile of a user (with the hover card), optionally opened in a new window.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="replaceName">
        /// The name shown in the link.
        /// </param>
        /// <param name="suspended">
        /// The end of the suspension of the user, or <c>null</c> if the user is not suspended.
        /// </param>
        /// <param name="style">
        /// The style of the user (not decoded).
        /// </param>
        /// <param name="blankTarget">
        /// Whether to open the profile in a new window.
        /// </param>
        /// <param name="cssClass">
        /// The CSS classes appended to the classes of the link (start them with a space).
        /// </param>
        /// <returns>
        /// The link.
        /// </returns>
        public IHtmlContent UserLink(int userId,
            string replaceName,
            DateTime? suspended,
            string style,
            bool blankTarget,
            string cssClass)
        {
            return htmlHelper.UserLink(userId, replaceName, suspended, style, false, true, blankTarget, cssClass);
        }

        /// <summary>
        /// Renders the link to the profile of a user as a small button: with the online status (if enabled), the style of the user
        /// (if styled names are enabled) and the user info hover card (if enabled and the user may view profiles). Guests and
        /// crawlers are rendered as a <c>span</c> with the name and without a link. Renders nothing for the user id <c>-1</c>.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="replaceName">
        /// The name shown in the link.
        /// </param>
        /// <param name="suspended">
        /// The end of the suspension of the user, or <c>null</c> if the user is not suspended.
        /// </param>
        /// <param name="style">
        /// The style of the user (not decoded).
        /// </param>
        /// <param name="isGuest">
        /// Whether the user is a guest (rendered without a link).
        /// </param>
        /// <param name="enableHoverCard">
        /// Whether to show the user info hover card.
        /// </param>
        /// <param name="blankTarget">
        /// Whether to open the profile in a new window.
        /// </param>
        /// <param name="cssClassAppend">
        /// The CSS classes appended to the classes of the link (start them with a space).
        /// </param>
        /// <param name="crawlerName">
        /// The name of a crawler: shown instead of the name, the crawler is rendered without a link.
        /// </param>
        /// <param name="postFixText">The HTML appended to the name in the link (not encoded).</param>
        /// <returns>
        /// The link or the <c>span</c>.
        /// </returns>
        public IHtmlContent UserLink(int userId,
            string replaceName,
            DateTime? suspended,
            string style,
            bool isGuest = false,
            bool enableHoverCard = true,
            bool blankTarget = false,
            string cssClassAppend = "",
            string crawlerName = "",
            string postFixText = "")
        {
            var content = new HtmlContentBuilder();
            var context = BoardContext.Current;

            var displayName = replaceName;

            // Replace Name with Crawler Name if Set, otherwise use regular display name or Replace Name if set
            if (crawlerName.IsSet())
            {
                displayName = crawlerName;
            }

            if (userId == -1)
            {
                return content;
            }

            var cssClass = new StringBuilder();

            var isCrawler = crawlerName.IsSet();

            if (isCrawler)
            {
                isGuest = true;
            }

            if (!isGuest)
            {
                var link = new TagBuilder(HtmlTag.A);

                link.MergeAttribute(HtmlAttribute.Href, context.Get<ILinkBuilder>().GetUserProfileLink(userId, displayName));

                cssClass.Append("btn btn-sm btn-outline-secondary position-relative");

                if (context.Get<IPermissions>().Check(context.BoardSettings.ProfileViewPermissions) &&
                    context.BoardSettings.EnableUserInfoHoverCards && enableHoverCard)
                {
                    cssClass.Append(" hc-user");

                    var userInfoLink = context.Get<IUrlHelper>().Action(
                        "GetUserInfo",
                        "UserInfo",
                        new {userId });

                    link.MergeAttribute("data-hovercard", userInfoLink);
                }
                else
                {
                    link.MergeAttribute(HtmlAttribute.Title, context.Get<ILocalization>().GetText("COMMON", "VIEW_USRPROFILE"));
                }

                if (cssClassAppend.IsSet())
                {
                    cssClass.Append(cssClassAppend);
                }

                link.AddCssClass(cssClass.ToString());

                if (context.BoardSettings.UseNoFollowLinks)
                {
                    link.MergeAttribute(HtmlAttribute.Rel, "nofollow");
                }

                if (style.IsSet() && context.BoardSettings.UseStyledNicks)
                {
                    var styleFormatted = context.Get<IStyleTransform>().Decode(style);

                    link.MergeAttribute(HtmlAttribute.Style, HttpUtility.HtmlEncode(styleFormatted));
                }

                if (blankTarget)
                {
                    link.MergeAttribute(HtmlAttribute.Target, "_blank");
                }

                if (context.BoardSettings.ShowUserOnlineStatus)
                {
                    link.InnerHtml.AppendHtml(RenderStatusIcon(context, userId, suspended));
                }

                link.InnerHtml.Append(displayName);

                if (postFixText.IsSet())
                {
                    link.InnerHtml.AppendHtml(postFixText);
                }

                return content.AppendHtml(link);
            }
            else
            {
                var link = new TagBuilder(HtmlTag.Span);

                // guests can enter any name when posting
                link.InnerHtml.Append(displayName);

                return content.AppendHtml(link);
            }
        }
    }

    /// <summary>
    /// Renders the status dot of the user (suspended, online or offline) with the status as tooltip and hidden text.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="suspended">
    /// The end of the suspension of the user, or <c>null</c> if the user is not suspended.
    /// </param>
    /// <returns>
    /// The status <c>span</c>.
    /// </returns>
    private static TagBuilder RenderStatusIcon(BoardContext context, int userId, DateTime? suspended)
    {
        var activeUsers = context.Get<IDataCache>().GetOrSet(
            Constants.Cache.UsersOnlineStatus,
            () => context.GetRepository<Active>().List(
                context.BoardSettings.ShowCrawlersInActiveList,
                context.BoardSettings.ActiveListTime),
            TimeSpan.FromMilliseconds(BoardContext.Current.BoardSettings.OnlineStatusCacheTimeout));

        var status = new TagBuilder(HtmlTag.Span);
        var hiddenText = new TagBuilder(HtmlTag.Span);

        status.MergeAttribute("data-bs-toggle", "tooltip");

        if (suspended.HasValue)
        {
            // suspended
            status.AddCssClass("position-absolute top-0 start-100 translate-middle p-1 bg-warning border border-light rounded-circle");

            var text = context.Get<ILocalization>().GetTextFormatted("USERSUSPENDED", suspended.Value);

            status.MergeAttribute(
                HtmlAttribute.Title,
                text);
            hiddenText.InnerHtml.Append(text);
        }
        else
        {
            if (activeUsers.Exists(x => x.UserID == userId && !x.IsActiveExcluded))
            {
                // online
                status.AddCssClass("position-absolute top-0 start-100 translate-middle p-1 bg-success border border-light rounded-circle");
                status.MergeAttribute("data-bs-title", context.Get<ILocalization>().GetText("USERONLINESTATUS"));
                hiddenText.InnerHtml.Append(context.Get<ILocalization>().GetText("USERONLINESTATUS"));
            }
            else
            {
                // offline
                status.AddCssClass("position-absolute top-0 start-100 translate-middle p-1 bg-danger border border-light rounded-circle");
                status.MergeAttribute("data-bs-title", context.Get<ILocalization>().GetText("USEROFFLINESTATUS"));
                hiddenText.InnerHtml.Append(context.Get<ILocalization>().GetText("USEROFFLINESTATUS"));
            }
        }

        hiddenText.AddCssClass("fas fa-user-circle");
        hiddenText.AddCssClass("visually-hidden");

        status.InnerHtml.AppendHtml(hiddenText);

        return status;
    }
}