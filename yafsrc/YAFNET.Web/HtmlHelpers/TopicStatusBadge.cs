/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using YAF.Core.Helpers;
using YAF.Types.Models;

/// <summary>
/// Renders the status of a topic (<see cref="TopicStatus"/>).
/// </summary>
public static class TopicStatusBadgeHtmlHelper
{
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    extension(IHtmlHelper htmlHelper)
    {
        /// <summary>
        /// Renders the badge of the status of a topic.
        /// </summary>
        /// <param name="statusId">The status id (none, or not a status of the board: nothing is rendered).</param>
        /// <returns>The badge.</returns>
        public IHtmlContent TopicStatusBadge(int? statusId)
        {
            return TopicStatusHelper.Find(BoardContext.Current, statusId) is { } status
                       ? htmlHelper.TopicStatusBadge(status)
                       : HtmlString.Empty;
        }

        /// <summary>
        /// Renders the badge of a status.
        /// </summary>
        /// <param name="status">The status.</param>
        /// <returns>The badge.</returns>
        public IHtmlContent TopicStatusBadge(TopicStatus status)
        {
            var badge = new TagBuilder(HtmlTag.Span);

            badge.AddCssClass("badge topic-status");
            badge.MergeAttribute("style", TopicStatusHelper.GetStyle(status.Color));

            badge.InnerHtml.AppendHtml(
                htmlHelper.Icon(
                    TopicStatusIcons.IsValid(status.Icon) ? status.Icon : TopicStatusIcons.Default,
                    marginEnd: false));
            badge.InnerHtml.Append($" {status.Name}");

            return badge;
        }
    }
}
