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

namespace YAF.Core.Helpers;

using System;
using System.Web;

using YAF.Types.Models;

/// <summary>
/// Shows the entries of the moderation log: the icon and the description of an action.
/// </summary>
public static class ModerationLogHelper
{
    /// <summary>
    /// Gets the icon of an action.
    /// </summary>
    /// <param name="action">The kind of the action.</param>
    /// <returns>The name of the icon.</returns>
    public static string Icon(ModerationActionType action)
    {
        return action switch
            {
                ModerationActionType.DeletePost or ModerationActionType.DeleteTopic => "trash",
                ModerationActionType.RestorePost => "trash-arrow-up",
                ModerationActionType.LockTopic => "lock",
                ModerationActionType.UnlockTopic => "lock-open",
                ModerationActionType.MoveTopic or ModerationActionType.MovePost => "right-left",
                ModerationActionType.MergeTopic => "code-merge",
                ModerationActionType.SplitTopic => "scissors",
                ModerationActionType.EditPost => "pen",
                ModerationActionType.Warn => "triangle-exclamation",
                ModerationActionType.Suspend => "user-clock",
                ModerationActionType.Unsuspend => "user-check",
                _ => "gavel"
            };
    }

    /// <summary>
    /// Gets the text of the notification of a moderation action or of a decided appeal (page NOTIFICATION).
    /// </summary>
    /// <param name="decided">The notification is about the decision of the appeal.</param>
    /// <param name="action">The action.</param>
    /// <returns>The tag of the text.</returns>
    public static string NotificationTag(bool decided, ModerationAction action)
    {
        if (!decided)
        {
            return "MODERATION_MSG";
        }

        return action.AppealStatus == (int)AppealStatus.Accepted ? "APPEAL_ACCEPTED_MSG" : "APPEAL_REJECTED_MSG";
    }

    /// <summary>
    /// Describes an action, e.g. "Deleted a post in Topic". The topic is a link when it can still be shown (it is not
    /// deleted).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="action">The action.</param>
    /// <param name="topic">The topic of the action as it is now, <c>null</c> if it is deleted.</param>
    /// <param name="link">Show the topic as a link (not inside another link).</param>
    /// <returns>The html of the description.</returns>
    public static string Describe(BoardContext context, ModerationAction action, Topic topic, bool link = true)
    {
        var type = (ModerationActionType)action.Action;

        var subject = HttpUtility.HtmlEncode(topic?.TopicName ?? action.Subject ?? string.Empty);

        var topicHtml = $"<strong>{subject}</strong>";

        if (link && topic is { ID: > 0 } && !topic.TopicFlags.IsDeleted)
        {
            // the post (where it is now), or the topic
            var url = action.MessageID.HasValue
                          ? context.Get<ILinkBuilder>().GetLink(ForumPages.Post, new { m = action.MessageID.Value, name = topic.TopicName })
                          : context.Get<ILinkBuilder>().GetLink(ForumPages.Posts, new { t = topic.ID, name = topic.TopicName });

            topicHtml = $"<a href=\"{url}\">{subject}</a>";
        }

        var details = type switch
            {
                ModerationActionType.Suspend when DateTime.TryParse(
                                                      action.Details,
                                                      CultureInfo.InvariantCulture,
                                                      DateTimeStyles.RoundtripKind,
                                                      out var until) =>
                    context.Get<IDateTimeService>().FormatDateTimeShort(until),
                _ => HttpUtility.HtmlEncode(action.Details ?? string.Empty)
            };

        return string.Format(
            context.Get<ILocalization>().GetText("MODERATION_LOG", $"ACTION_{type.ToString().ToUpperInvariant()}"),
            topicHtml,
            $"<strong>{details}</strong>");
    }
}
