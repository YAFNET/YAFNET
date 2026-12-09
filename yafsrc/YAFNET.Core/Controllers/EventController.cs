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
namespace YAF.Core.Controllers;

using System;
using System.Text;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.BasePages;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Constants;
using YAF.Types.Models;

/// <summary>
/// The events of topics: going to an event and the iCalendar file (the topic is the t of the address).
/// </summary>
[EnableRateLimiting("fixed")]
[Route("[controller]")]
public class EventController : ForumBaseController
{
    /// <summary>
    /// Adds the current member to the attendees of the event of the topic, or removes them when they already attend.
    /// </summary>
    /// <returns>A redirect to the topic (to the index when there is no topic).</returns>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [Route("Attend")]
    public async Task<IActionResult> Attend()
    {
        var topic = this.PageBoardContext.PageTopic;

        if (topic is null)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        var topicEvent = this.GetRepository<TopicEvent>().GetByTopic(topic.ID);

        if (topicEvent is not null && CanAttend(this.PageBoardContext, topicEvent, DateTime.UtcNow))
        {
            var goes = await this.GetRepository<TopicEvent>().ToggleAttendeeAsync(topicEvent.ID, this.PageBoardContext.PageUserID);

            this.PageBoardContext.SessionNotify(
                this.GetText("CALENDAR", goes ? "ATTENDING_ADDED" : "ATTENDING_REMOVED"),
                MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = topic.ID, name = topic.TopicName });
    }

    /// <summary>
    /// Gets the iCalendar file of the event of the topic.
    /// </summary>
    /// <returns>The <c>.ics</c> file, or not found when the user can't read the topic or the topic has no event.</returns>
    [HttpGet]
    [AllowAnonymous]
    [Route("Ics")]
    public IActionResult Ics()
    {
        var topic = this.PageBoardContext.PageTopic;

        if (topic is null || topic.TopicFlags.IsDeleted || !this.PageBoardContext.ForumReadAccess
            || this.PageBoardContext.IsGuest && this.PageBoardContext.BoardSettings.RequireLogin)
        {
            return this.NotFound();
        }

        var topicEvent = this.GetRepository<TopicEvent>().GetByTopic(topic.ID);

        if (topicEvent is null)
        {
            return this.NotFound();
        }

        var url = this.Get<ILinkBuilder>().GetAbsoluteLink(
            ForumPages.Posts,
            new { t = topic.ID, name = this.Get<IBadWordReplace>().Replace(topic.TopicName) });

        var file = TopicEventHelper.ToICalendar(
            topicEvent,
            this.Get<IBadWordReplace>().Replace(topic.TopicName),
            url,
            this.Request.Host.Host,
            DateTime.UtcNow);

        return this.File(Encoding.UTF8.GetBytes(file), "text/calendar; charset=utf-8", $"event-{topic.ID}.ics");
    }

    /// <summary>
    /// Determines whether the user can say they go to the event: a member who can read the topic, the event did not end and the
    /// topic is not deleted or locked.
    /// </summary>
    /// <param name="context">The board context (of the topic).</param>
    /// <param name="topicEvent">The event.</param>
    /// <param name="now">The time (UTC).</param>
    /// <returns><see langword="true"/> if the user can attend the event.</returns>
    public static bool CanAttend(BoardContext context, TopicEvent topicEvent, DateTime now)
    {
        if (context.IsGuest || context.MembershipUser is null || !context.ForumReadAccess
            || context.PageTopic is not { } topic || topic.TopicFlags.IsDeleted || topic.TopicFlags.IsLocked
            || context.PageForum is { ForumFlags.IsLocked: true })
        {
            return false;
        }

        return TopicEventHelper.GetEnd(topicEvent) > now;
    }
}
