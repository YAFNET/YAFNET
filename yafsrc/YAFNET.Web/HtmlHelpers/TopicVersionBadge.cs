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

using YAF.Core.Helpers;

/// <summary>
/// Renders the version of the product a topic applies to (<see cref="ProductVersions"/>).
/// </summary>
public static class TopicVersionBadgeHtmlHelper
{
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    extension(IHtmlHelper htmlHelper)
    {
        /// <summary>
        /// Renders the badge of the version of a topic: muted with "outdated" when the forum has a newer current
        /// version, the tooltip tells the current version.
        /// </summary>
        /// <param name="version">The version of the topic (none: nothing is rendered).</param>
        /// <param name="forumVersions">The versions of the forum.</param>
        /// <returns>The badge.</returns>
        public IHtmlContent TopicVersionBadge(string version, string forumVersions)
        {
            if (version.IsNotSet())
            {
                return HtmlString.Empty;
            }

            var localization = BoardContext.Current.Get<ILocalization>();

            var outdated = ProductVersions.IsOutdated(version, forumVersions);

            var badge = new TagBuilder(HtmlTag.Span);

            badge.AddCssClass(outdated ? "badge topic-version topic-version-outdated" : "badge topic-version");

            badge.MergeAttribute(
                HtmlAttribute.Title,
                outdated
                    ? string.Format(
                        localization.GetText("VERSIONS", "OUTDATED_HELP"),
                        version,
                        ProductVersions.Current(forumVersions))
                    : string.Format(localization.GetText("VERSIONS", "VERSION_HELP"), version));

            badge.MergeAttribute("data-bs-toggle", "tooltip");

            badge.InnerHtml.AppendHtml(htmlHelper.Icon("code-branch", marginEnd: false));
            badge.InnerHtml.Append($" {version}");

            if (outdated)
            {
                var label = new TagBuilder(HtmlTag.Span);

                label.AddCssClass("topic-version-label");
                label.InnerHtml.Append(localization.GetText("VERSIONS", "OUTDATED"));

                badge.InnerHtml.AppendHtml(label);
            }

            return badge;
        }
    }
}
