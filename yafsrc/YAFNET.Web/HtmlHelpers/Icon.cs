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
/// Renders Font Awesome icons.
/// </summary>
public static class IconHtmlHelper
{
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    extension(IHtmlHelper htmlHelper)
    {
        /// <summary>
        /// Renders a fixed width icon: <c>&lt;i class="fas fa-{iconName} fa-fw ..."&gt;&lt;/i&gt;</c>.
        /// </summary>
        /// <param name="iconName">
        /// The name of the icon without the <c>fa-</c> prefix (e.g. <c>comments</c>).
        /// </param>
        /// <param name="iconType">
        /// Additional CSS classes, e.g. a text color like <c>text-primary</c>.
        /// </param>
        /// <param name="iconStyle">
        /// The icon style class (<c>fas</c>, <c>far</c>, <c>fab</c>).
        /// </param>
        /// <param name="iconSize">
        /// The size class (e.g. <c>fa-2x</c>) or nothing.
        /// </param>
        /// <param name="marginEnd">
        /// Whether to add a margin after the icon (<c>me-1</c>).
        /// </param>
        /// <returns>
        /// The <c>i</c> tag.
        /// </returns>
        public IHtmlContent Icon(string iconName,
            string iconType = "",
            string iconStyle = "fas",
            string iconSize = "",
            bool marginEnd = true)
        {
            var content = new HtmlContentBuilder();

            var className = new StringBuilder();

            className.Append(iconType.IsSet() ? $"fa-fw {iconType}" : "fa-fw");

            if (marginEnd)
            {
                className.Append(" me-1");
            }

            if (iconSize.IsSet())
            {
                className.Append($" {iconSize}");
            }

            var iconTag = new TagBuilder(HtmlTag.I);

            iconTag.AddCssClass($"{iconStyle} fa-{iconName} {className}");

            iconTag.TagRenderMode = TagRenderMode.Normal;

            return content.AppendHtml(iconTag);
        }

        /// <summary>
        /// Renders an icon with a small second icon as badge on it (<c>fa-stack-badge</c>).
        /// </summary>
        /// <param name="iconName">
        /// The name of the main icon without the <c>fa-</c> prefix.
        /// </param>
        /// <param name="iconBadgeName">
        /// The name of the badge icon without the <c>fa-</c> prefix.
        /// </param>
        /// <param name="iconBadgeType">
        /// Additional CSS classes of the badge (e.g. a text color) or nothing.
        /// </param>
        /// <returns>
        /// The <c>span</c> with both icons.
        /// </returns>
        public IHtmlContent IconBadge(string iconName,
            string iconBadgeName,
            string iconBadgeType = "")
        {
            var content = new HtmlContentBuilder();

            var span = new TagBuilder(HtmlTag.Span);

            span.AddCssClass($"fa-stack-badge me-1 {iconBadgeType}");

            var iconTag = new TagBuilder(HtmlTag.I);

            iconTag.AddCssClass($"fas fa-{iconName} fa-stack-badge-1x");

            iconTag.TagRenderMode = TagRenderMode.Normal;

            span.InnerHtml.AppendHtml(iconTag);

            var iconBadgeTag = new TagBuilder(HtmlTag.I);

            iconBadgeTag.AddCssClass(
                iconBadgeType.IsSet() ? $"fa fa-{iconBadgeName} fa-badge {iconBadgeType}" : $"fa fa-{iconBadgeName} fa-badge");

            span.InnerHtml.AppendHtml(iconBadgeTag);

            return content.AppendHtml(span);
        }

        /// <summary>
        /// Renders two stacked icons (<c>fa-stack</c>): a large background icon and a small icon on top of it.
        /// </summary>
        /// <param name="iconName">
        /// The name of the background icon without the <c>fa-</c> prefix.
        /// </param>
        /// <param name="iconType">
        /// Additional CSS classes of the background icon or nothing.
        /// </param>
        /// <param name="iconStackName">
        /// The name of the icon on top without the <c>fa-</c> prefix or nothing (only the background icon is shown).
        /// </param>
        /// <param name="iconStackType">
        /// Additional CSS classes of the icon on top.
        /// </param>
        /// <param name="iconStackSize">
        /// The size class of the stack (default <c>fa-2x</c>).
        /// </param>
        /// <returns>
        /// The <c>span</c> with both icons.
        /// </returns>
        public IHtmlContent IconStack(string iconName,
            string iconType,
            string iconStackName,
            string iconStackType,
            string iconStackSize)
        {
            var content = new HtmlContentBuilder();

            if (iconStackSize.IsNotSet())
            {
                iconStackSize = "fa-2x";
            }

            var span = new TagBuilder(HtmlTag.Span);

            span.AddCssClass($"fa-stack {iconStackSize} me-1");

            var className = iconType.IsSet() ? $"fas fa-stack-2x {iconType}" : "fas fa-stack-2x";

            var iconTag = new TagBuilder(HtmlTag.I);

            iconTag.AddCssClass($"fa-{iconName} {className}");

            iconTag.TagRenderMode = TagRenderMode.Normal;

            span.InnerHtml.AppendHtml(iconTag);

            // no second icon
            if (iconStackName.IsNotSet())
            {
                return content.AppendHtml(span);
            }

            var iconStackTag = new TagBuilder(HtmlTag.I);

            iconStackTag.AddCssClass($"fa fa-{iconStackName} fa-stack-1x {iconStackType}");

            span.InnerHtml.AppendHtml(iconStackTag);

            return content.AppendHtml(span);
        }
    }
}