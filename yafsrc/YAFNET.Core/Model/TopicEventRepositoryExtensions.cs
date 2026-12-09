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
namespace YAF.Core.Model;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// The events of topics and the members who go to them.
/// </summary>
public static class TopicEventRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    extension(IRepository<TopicEvent> repository)
    {
        /// <summary>
        /// Gets the event of a topic.
        /// </summary>
        /// <param name="topicId">The topic id.</param>
        /// <returns>The event or null.</returns>
        public TopicEvent GetByTopic(int topicId)
        {
            return repository.GetSingle(e => e.TopicID == topicId);
        }

        /// <summary>
        /// Adds or changes the event of a topic.
        /// </summary>
        /// <param name="topicId">The topic id.</param>
        /// <param name="start">The start (UTC, an all-day event: the day).</param>
        /// <param name="end">The optional end.</param>
        /// <param name="allDay">Whether the event takes whole days.</param>
        /// <param name="location">The optional place.</param>
        /// <returns>The event.</returns>
        public async Task<TopicEvent> SaveEventAsync(int topicId, DateTime start, DateTime? end, bool allDay, string location)
        {
            var topicEvent = repository.GetByTopic(topicId) ?? new TopicEvent { TopicID = topicId };

            topicEvent.StartDate = start;
            topicEvent.EndDate = end;
            topicEvent.AllDay = allDay;
            topicEvent.Location = location;

            if (topicEvent.ID == 0)
            {
                topicEvent.ID = await repository.InsertAsync(topicEvent);
            }
            else
            {
                await repository.UpdateAsync(topicEvent);
            }

            return topicEvent;
        }

        /// <summary>
        /// Deletes the event of a topic with its attendees.
        /// </summary>
        /// <param name="topicId">The topic id.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task DeleteEventAsync(int topicId)
        {
            var topicEvent = repository.GetByTopic(topicId);

            if (topicEvent is null)
            {
                return;
            }

            await BoardContext.Current.GetRepository<EventAttendee>().DeleteAsync(a => a.TopicEventID == topicEvent.ID);
            await repository.DeleteByIdAsync(topicEvent.ID);
        }

        /// <summary>
        /// Moves the event of a merged topic to the other topic, if that topic has no event (otherwise it is deleted).
        /// </summary>
        /// <param name="sourceId">The merged topic.</param>
        /// <param name="targetId">The topic it was merged into.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task MoveEventAsync(int sourceId, int targetId)
        {
            if (repository.GetByTopic(targetId) is not null)
            {
                await repository.DeleteEventAsync(sourceId);
                return;
            }

            await repository.UpdateOnlyAsync(() => new TopicEvent { TopicID = targetId }, e => e.TopicID == sourceId);
        }

        /// <summary>
        /// Adds the member to the attendees of the event, or removes the member if the member is already an attendee.
        /// </summary>
        /// <param name="eventId">The event id.</param>
        /// <param name="userId">The user id.</param>
        /// <returns><c>true</c> if the member is an attendee now, <c>false</c> if the member was removed.</returns>
        public async Task<bool> ToggleAttendeeAsync(int eventId, int userId)
        {
            var attendees = BoardContext.Current.GetRepository<EventAttendee>();

            if (await attendees.DeleteAsync(a => a.TopicEventID == eventId && a.UserID == userId) > 0)
            {
                return false;
            }

            await attendees.InsertAsync(new EventAttendee { TopicEventID = eventId, UserID = userId, Created = DateTime.UtcNow });

            return true;
        }

        /// <summary>
        /// Lists the members who go to the event, in the order they said it.
        /// </summary>
        /// <param name="eventId">The event id.</param>
        /// <returns>The members.</returns>
        public List<User> ListAttendees(int eventId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            expression.Join<EventAttendee>((u, a) => a.UserID == u.ID)
                .Where<EventAttendee>(a => a.TopicEventID == eventId)
                .OrderBy<EventAttendee>(a => a.Created);

            return repository.DbAccess.Execute(db => db.Connection.Select(expression));
        }

        /// <summary>
        /// Lists the events that take place between the dates (they start before the end and end after the start),
        /// of the topics the user can read (not deleted, moved or unapproved topics).
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="boardId">The board id.</param>
        /// <param name="from">The start of the time (UTC).</param>
        /// <param name="to">The end of the time (UTC, exclusive).</param>
        /// <returns>The events with their topic and forum, ordered by the start.</returns>
        public List<Tuple<TopicEvent, Topic, Forum>> ListInRange(int userId, int boardId, DateTime from, DateTime to)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<TopicEvent>();

            expression.Join<Topic>((e, t) => t.ID == e.TopicID)
                .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                .Join<Topic, ActiveAccess>((t, x) => x.ForumID == t.ForumID)
                .Where<ActiveAccess>(x => x.UserID == userId && x.BoardID == boardId && x.ReadAccess)
                .And<Topic>(t => (t.Flags & 8) != 8 && t.TopicMovedID == null && t.LastPosted != null)
                .And<TopicEvent>(e => e.StartDate < to && (e.EndDate == null ? e.StartDate : e.EndDate) >= from)
                .OrderBy<TopicEvent>(e => e.StartDate);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<TopicEvent, Topic, Forum>(expression));
        }
    }
}
