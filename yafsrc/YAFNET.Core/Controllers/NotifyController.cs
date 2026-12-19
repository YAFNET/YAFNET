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

using HtmlProperties;

namespace YAF.Core.Controllers;

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Core.BasePages;
using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Attributes;

/// <summary>
/// The notifications menu of the current user.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class NotifyController : ForumBaseController
{
    /// <summary>
    /// Gets a page of the unread notifications of the current user: reactions, mentions, quotes, replies in watched
    /// forums and topics, and unlocked achievements. Notifications of deleted achievements and of topics that were
    /// deleted or that the user can't read (anymore) are left out before the paging and the count.
    /// </summary>
    /// <param name="pagedResults">
    /// The page number and the page size (1 to 100).
    /// </param>
    /// <returns>
    /// The notifications as rendered dropdown items in the <see cref="GridDataSet.AttachmentList"/>.
    /// </returns>
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GridDataSet))]
    [HttpPost("GetNotifications")]
    public Task<ActionResult<GridDataSet>> GetNotifications([FromBody] PagedResults pagedResults)
    {
        var userId = this.PageBoardContext.PageUserID;
        // the values come from the client
        var pageSize = System.Math.Clamp(pagedResults.PageSize, 1, 100);
        var pageNumber = System.Math.Max(pagedResults.PageNumber, 0);

        // the (unread) notifications of another user and of the unlocked achievements, the newest first
        var allActivities = this.GetRepository<Activity>().GetPaged(
            a => a.UserID == userId && (a.FromUserID.HasValue || (a.Flags & 65536) == 65536
                                        || (a.Flags & 131072) == 131072 || (a.Flags & 262144) == 262144) && a.Notification);

        // the moderation actions of the notifications about moderation and appeals
        var moderationIds = allActivities.Where(a => a.ModerationActionID.HasValue)
            .Select(a => a.ModerationActionID.Value).Distinct().ToList();

        var moderation = moderationIds.Count > 0
                             ? this.GetRepository<ModerationAction>().GetByIds(moderationIds).ToDictionary(a => a.ID)
                             : [];

        var achievements = allActivities.Exists(a => a.ActivityFlags.UnlockedAchievement)
                               ? this.Get<IAchievementService>().GetBoardAchievements(this.PageBoardContext.PageBoardID)
                                   .ToDictionary(a => a.ID)
                               : [];

        var attachmentItems = new List<AttachmentItem>();

        // the topic name is shown: only topics the user can (still) read
        var readableForums = this.GetRepository<VAccess>().GetUserAccess(userId).Where(v => v.ReadAccess > 0)
            .Select(v => v.ForumID).ToHashSet();

        var topicIds = allActivities.Where(a => a.TopicID.HasValue).Select(a => a.TopicID.Value).Distinct().ToList();

        var topics = topicIds.Count > 0
                         ? this.GetRepository<Topic>().Get(t => topicIds.Contains(t.ID)).ToDictionary(t => t.ID)
                         : [];

        // the notifications that can be shown (the achievement or the topic could have been deleted, or the topic
        // moved to a forum the user can't read in the meantime), paged after they are filtered
        var visibleActivities = allActivities.Where(
            activity =>
                {
                    if (activity.ActivityFlags.ModerationAction || activity.ActivityFlags.AppealDecided)
                    {
                        return activity.ModerationActionID.HasValue
                               && moderation.ContainsKey(activity.ModerationActionID.Value);
                    }

                    if (activity.ActivityFlags.UnlockedAchievement)
                    {
                        return activity.AchievementID.HasValue
                               && achievements.ContainsKey(activity.AchievementID.Value);
                    }

                    return activity.TopicID.HasValue && activity.MessageID.HasValue && activity.FromUserID.HasValue
                           && topics.TryGetValue(activity.TopicID.Value, out var visibleTopic)
                           && !visibleTopic.TopicFlags.IsDeleted && readableForums.Contains(visibleTopic.ForumID);
                }).ToList();

        var activities = visibleActivities.Skip(pageNumber * pageSize).Take(pageSize).ToList();

        activities.ForEach(
            activity =>
                {
                    var messageHolder = new HtmlContentBuilder();

                    var iconLabel = new TagBuilder(HtmlTag.Span);

                    iconLabel.AddCssClass("fa-stack");

                    var message = string.Empty;
                    var icon = string.Empty;

                    // the browser updates the relative time
                    var created = activity.Created.ToTimeAgoHtml(
                        this.Get<IDateTimeService>().FormatDateTime(activity.Created),
                        this.PageBoardContext.BoardSettings.ShowRelativeTime);

                    if (activity.ActivityFlags.ModerationAction || activity.ActivityFlags.AppealDecided)
                    {
                        attachmentItems.Add(
                            new AttachmentItem
                                {
                                    FileName = this.RenderModerationNotification(
                                        activity,
                                        moderation[activity.ModerationActionID.Value],
                                        topics.GetValueOrDefault(activity.TopicID ?? 0),
                                        created)
                                });

                        return;
                    }

                    if (activity.ActivityFlags.UnlockedAchievement)
                    {
                        // the achievement could have been deleted in the meantime
                        if (activity.AchievementID.HasValue
                            && achievements.TryGetValue(activity.AchievementID.Value, out var achievement))
                        {
                            attachmentItems.Add(
                                new AttachmentItem
                                {
                                    FileName = this.RenderAchievementNotification(achievement, created)
                                });
                        }

                        return;
                    }

                    // only visible notifications are on the page (see above)
                    var topic = topics[activity.TopicID.Value];

                    // the whole item is the link, the topic name is only highlighted
                    var topicLink = new TagBuilder(HtmlTag.Span);

                    topicLink.AddCssClass("fw-semibold");
                    topicLink.InnerHtml.AppendHtml("<i class=\"fas fa-comments me-1\"></i>");
                    topicLink.InnerHtml.AppendHtml(this.HtmlEncode(topic.TopicName));

                    // the messages are html, user names are user input
                    var name = this.HtmlEncode(this.Get<IUserDisplayName>().GetNameById(activity.FromUserID.Value));

                    if (activity.ActivityFlags.ReceivedThanks)
                    {
                        icon = "heart";
                        message = this.GetTextFormatted(
                            "RECEIVED_THANKS_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WasMentioned)
                    {
                        icon = "at";
                        message = this.GetTextFormatted(
                            "WAS_MENTIONED_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WasQuoted)
                    {
                       icon = "quote-left";
                        message = this.GetTextFormatted(
                            "WAS_QUOTED_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WatchForumReply)
                    {
                        icon = "layer-group";
                        message = this.GetTextFormatted(
                            "WATCH_FORUM_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    if (activity.ActivityFlags.WatchTopicReply)
                    {
                        icon = "comment";
                        message = this.GetTextFormatted(
                            "WATCH_TOPIC_MSG",
                            name,
                            topicLink.RenderToString());
                    }

                    var notify = activity.Notification ? "text-success" : "text-secondary";

                    iconLabel.InnerHtml.AppendHtml($"""
                                                    <i class="fas fa-circle fa-stack-2x {notify}"></i>
                                                                                            <i class="fas fa-{icon} fa-stack-1x fa-inverse"></i>
                                                    """);

                    var link = this.Get<ILinkBuilder>().GetLink(
                        ForumPages.Post,
                        new { m = activity.MessageID.Value, name = topic.TopicName });

                    messageHolder.AppendHtml($"""
                                              <a href="{link}" class="dropdown-item text-wrap">
                                                  <div class="d-flex">
                                                      <div class="flex-shrink-0 me-2">{iconLabel.RenderToString()}</div>
                                                      <div class="flex-grow-1">
                                                          <p class="mb-1 small">{message}</p>
                                                          <p class="mb-0 small text-body-secondary"><i class="fas fa-clock me-1"></i>{created}</p>
                                                      </div>
                                                  </div>
                                              </a>
                                              """);

                    var attachment = new AttachmentItem
                    {
                                             FileName = messageHolder.RenderToString()
                                         };

                    attachmentItems.Add(attachment);
                });

        return Task.FromResult<ActionResult<GridDataSet>>(
            this.Ok(
                new GridDataSet
                    {
                        PageNumber = pageNumber,
                        TotalRecords = visibleActivities.Count,
                        PageSize = pageSize,
                        AttachmentList = attachmentItems
                    }));
    }

    /// <summary>
    /// Renders the notification of a moderation action or of a decided appeal (the link to the entry in the
    /// moderation log of the user).
    /// </summary>
    /// <param name="activity">The notification.</param>
    /// <param name="action">The moderation action.</param>
    /// <param name="topic">The topic of the action as it is now.</param>
    /// <param name="created">The time of the notification.</param>
    /// <returns>The dropdown item.</returns>
    private string RenderModerationNotification(Activity activity, ModerationAction action, Topic topic, string created)
    {
        var decided = activity.ActivityFlags.AppealDecided;

        var key = ModerationLogHelper.NotificationTag(decided, action);

        var message = string.Format(
            this.Get<ILocalization>().GetText("NOTIFICATION", key),
            ModerationLogHelper.Describe(this.PageBoardContext, action, topic, false));

        var icon = decided ? "scale-balanced" : ModerationLogHelper.Icon((ModerationActionType)action.Action);

        var link = $"{this.Get<ILinkBuilder>().GetLink(ForumPages.ModerationLog, new { mine = true })}#Action{action.ID}";

        return $"""
                <a href="{link}" class="dropdown-item text-wrap">
                    <div class="d-flex">
                        <div class="flex-shrink-0 me-2"><span class="fa-stack"><i class="fas fa-circle fa-stack-2x text-info"></i><i class="fas fa-{icon} fa-stack-1x fa-inverse"></i></span></div>
                        <div class="flex-grow-1">
                            <p class="mb-1 small">{message}</p>
                            <p class="mb-0 small text-body-secondary"><i class="fas fa-clock me-1"></i>{created}</p>
                        </div>
                    </div>
                </a>
                """;
    }

    /// <summary>
    /// Renders the notification of an unlocked achievement (the link to the achievements of the user).
    /// </summary>
    /// <param name="achievement">The achievement.</param>
    /// <param name="created">The time the achievement was unlocked.</param>
    /// <returns>The dropdown item.</returns>
    private string RenderAchievementNotification(Achievement achievement, string created)
    {
        var name = new TagBuilder(HtmlTag.Span);

        name.AddCssClass("fw-semibold");
        name.InnerHtml.AppendHtml($"<i class=\"fas fa-{achievement.Icon} me-1\"></i>");
        name.InnerHtml.AppendHtml(this.HtmlEncode(this.Get<IAchievementService>().GetName(achievement)));

        var message = string.Format(
            this.Get<ILocalization>().GetText("NOTIFICATION", "UNLOCKED_ACHIEVEMENT_MSG"),
            name.RenderToString());

        var link = this.Get<ILinkBuilder>().GetLink(ForumPages.MyAchievements);

        return $"""
                <a href="{link}" class="dropdown-item text-wrap">
                    <div class="d-flex">
                        <div class="flex-shrink-0 me-2"><span class="fa-stack"><i class="fas fa-circle fa-stack-2x text-warning"></i><i class="fas fa-trophy fa-stack-1x fa-inverse"></i></span></div>
                        <div class="flex-grow-1">
                            <p class="mb-1 small">{message}</p>
                            <p class="mb-0 small text-body-secondary"><i class="fas fa-clock me-1"></i>{created}</p>
                        </div>
                    </div>
                </a>
                """;
    }
}