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

namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

using YAF.Types.Constants;
using YAF.Types.Models;

/// <summary>
/// The statuses the topics of a board can have (e.g. "Resolved"), and the rules who can set them.
/// </summary>
public static partial class TopicStatusHelper
{
    /// <summary>
    /// Gets the statuses of the board in their order (cached).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The statuses.</returns>
    public static List<TopicStatus> List(BoardContext context)
    {
        var boardId = context.PageBoardID;

        return context.Get<IDataCache>().GetOrSet(
            string.Format(Constants.Cache.TopicStatuses, boardId),
            () => context.GetRepository<TopicStatus>().Get(s => s.BoardID == boardId).OrderBy(s => s.SortOrder)
                .ThenBy(s => s.ID).ToList(),
            TimeSpan.FromMinutes(30));
    }

    /// <summary>
    /// Clears the cached statuses of the board.
    /// </summary>
    /// <param name="context">The board context.</param>
    public static void ClearCache(BoardContext context)
    {
        context.Get<IDataCache>().Remove(string.Format(Constants.Cache.TopicStatuses, context.PageBoardID));
    }

    /// <summary>
    /// Gets a status of the board.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="statusId">The status id.</param>
    /// <returns>The status or null (no status, or it does not exist on the board).</returns>
    public static TopicStatus Find(BoardContext context, int? statusId)
    {
        return statusId is > 0 ? List(context).Find(s => s.ID == statusId) : null;
    }

    /// <summary>
    /// Gets the statuses the user can set for the current topic: the topic starter can not set the statuses for
    /// moderators, and can not replace one of them.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The statuses, none if the user can not change the status.</returns>
    public static List<TopicStatus> ListAllowed(BoardContext context)
    {
        var statuses = List(context);

        if (context.ForumModeratorAccess || context.IsAdmin)
        {
            return statuses;
        }

        return Find(context, context.PageTopic?.StatusID) is { ModeratorsOnly: true }
                   ? []
                   : [.. statuses.Where(s => !s.ModeratorsOnly)];
    }

    /// <summary>
    /// Gets the status to save for the current topic. A status the user can not set changes nothing.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="statusId">The selected status: 0 for no status, null when the field was not sent.</param>
    /// <returns>The status id or null (no status).</returns>
    public static int? GetNewStatus(BoardContext context, int? statusId)
    {
        var current = context.PageTopic.StatusID;
        var allowed = ListAllowed(context);

        if (statusId is null || allowed.Count == 0)
        {
            return current;
        }

        if (statusId == 0)
        {
            return null;
        }

        return allowed.Exists(s => s.ID == statusId) ? statusId : current;
    }

    /// <summary>
    /// Checks a color of a badge.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns><c>true</c> for a color like <c>#198754</c>.</returns>
    public static bool IsValidColor(string color)
    {
        return color != null && HexColor().IsMatch(color);
    }

    /// <summary>
    /// Gets the CSS colors of the badge: the text is white, or black when white can not be read on the background
    /// (contrast below 4.5, WCAG AA).
    /// </summary>
    /// <param name="color">The background color.</param>
    /// <returns>The style.</returns>
    public static string GetStyle(string color)
    {
        if (!IsValidColor(color))
        {
            color = "#6c757d";
        }

        var luminance = 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
        var text = 1.05 / (luminance + 0.05) >= 4.5 ? "#fff" : "#000";

        return $"background-color:{color};color:{text}";

        double Channel(int start)
        {
            var value = int.Parse(color.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d;

            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }

    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")]
    private static partial Regex HexColor();
}
