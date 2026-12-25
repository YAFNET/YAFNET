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

namespace YAF.Core.Model;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

using YAF.Core.Logger;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
///     The event log repository extensions.
/// </summary>
public static class EventLogRepositoryExtensions
{
    /// <summary>
    /// Determines whether a text is a trace id the event log can be filtered by (the hex trace id of W3C trace
    /// context or the identifier of a request: letters, digits, colons, dots and dashes, at most 64 characters).
    /// </summary>
    /// <param name="traceId">The text.</param>
    /// <returns><see langword="true"/> if it is a trace id.</returns>
    public static bool IsTraceId(string traceId)
    {
        return traceId is { Length: > 0 and <= 64 }
               && traceId.All(c => char.IsAsciiLetterOrDigit(c) || c is ':' or '.' or '-');
    }

    /// <summary>
    /// The event types of the spam log.
    /// </summary>
    private readonly static int[] SpamTypes = EventLogCategories.SpamTypes;

    /// <summary>
    /// The event types of the audit log.
    /// </summary>
    private readonly static int[] AuditTypes = EventLogCategories.AuditTypes;

    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<EventLog> repository)
    {
        /// <summary>
        /// Gets a page of the event log entries of the board in a period (the newest first) with their users (the old
        /// entries are deleted by the event log clean up task, see <c>DeleteOld</c>).
        /// </summary>
        /// <param name="boardId">
        /// The board id (default: the current board).
        /// </param>
        /// <param name="guestUserId">
        /// The guest user of the board, the entries without a user are listed with it.
        /// </param>
        /// <param name="pageIndex">
        /// The zero based page index.
        /// </param>
        /// <param name="pageSize">
        /// The page size.
        /// </param>
        /// <param name="sinceDate">
        /// The since date.
        /// </param>
        /// <param name="toDate">
        /// The to date.
        /// </param>
        /// <param name="eventType">
        /// Only the entries of this type (<see langword="null"/> for all types).
        /// </param>
        /// <param name="spamOnly">
        /// A value indicating whether only the spam entries (the spam log) are listed.
        /// </param>
        /// <param name="traceId">
        /// Only the entries of the request with this trace id (see <see cref="IsTraceId"/>), <see langword="null"/>
        /// for all entries.
        /// </param>
        /// <param name="audit">
        /// <see langword="true"/>: only the entries of the audit log, <see langword="false"/>: without them (the event
        /// log), <see langword="null"/>: all entries.
        /// </param>
        /// <returns>
        /// The entries of the page; <c>TotalRows</c> holds the number of all listed entries.
        /// </returns>
        public List<PagedEventLog> ListPaged(int? boardId,
            int guestUserId,
            int pageIndex,
            int pageSize,
            DateTime sinceDate,
            DateTime toDate,
            int? eventType,
            bool spamOnly = false,
            string traceId = null,
            bool? audit = null)
        {
            return repository.DbAccess.Execute(
                db =>
                {
                    var expression = repository.DbAccess.From<EventLog>();

                    // an entry can be written after its user was deleted (e.g. by the spam check), it is listed without a user
                    expression.LeftJoin<User>((e, u) => u.ID == (e.UserID ?? guestUserId));

                    var board = boardId ?? repository.BoardID;

                    // the entries of the board, entries without a board (older versions, background tasks) by
                    // the board of their user, without a user they are listed for every board
                    expression.Where<EventLog, User>(
                        (a, b) => (a.BoardID == board || (a.BoardID == null && b.BoardID == board))
                                  && a.EventTime >= sinceDate && a.EventTime <= toDate);

                    if (eventType.HasValue)
                    {
                        expression.And(a => a.Type == eventType);
                    }

                    if (IsTraceId(traceId))
                    {
                        // the trace id of the entry or of an earlier occurrence of a repeated error (TraceIds)
                        var quoted = $"\"{traceId}\"";
                        expression.And(a => a.TraceId == traceId || a.Description.Contains(quoted));
                    }

                    if (spamOnly)
                    {
                        expression.And(a => Sql.In(a.Type, SpamTypes));
                    }

                    AuditFilter(expression, audit);

                    // -- count total
                    var countTotalQuery = expression.Clone()
                        .SelectCount(expression.Column<EventLog>(x => x.ID));

                    expression.Select<EventLog, User>(
                        (a, b) => new
                        {
                            a.UserID,
                            a.ID,
                            a.EventTime,
                            a.Source,
                            a.Description,
                            a.Type,
                            b.Name,
                            b.DisplayName,
                            b.Suspended,
                            b.UserStyle,
                            b.Flags,
                            a.TraceId,
                            a.Occurrences,
                            a.FirstEventTime,
                            TotalRows = Sql.Query<int>(countTotalQuery)
                        });

                    // the time of the last occurrence of a repeated entry
                    expression.OrderByDescending(a => a.EventTime).ThenByDescending(a => a.ID);

                    // Set Paging
                    expression.Page(pageIndex + 1, pageSize);

                    var entries = db.Select<PagedEventLog>(expression);

                    entries.FindAll(e => e.Name is null).ForEach(e => e.UserID = 0);

                    return entries;
                });
        }

        /// <summary>
        /// Counts the log entries of a board in a period by their type (like they are listed in the event log).
        /// </summary>
        /// <param name="boardId">The board id.</param>
        /// <param name="guestUserId">The guest user of the board, the entries without a user are counted with it.</param>
        /// <param name="sinceDate">The since date.</param>
        /// <param name="toDate">The to date.</param>
        /// <param name="traceId">
        /// Only the entries of the request with this trace id, <see langword="null"/> for all entries.
        /// </param>
        /// <param name="audit">
        /// <see langword="true"/>: only the entries of the audit log, <see langword="false"/>: without them,
        /// <see langword="null"/>: all entries.
        /// </param>
        /// <returns>The number of the entries of each type.</returns>
        public Dictionary<int, int> CountByType(int boardId, int guestUserId, DateTime sinceDate, DateTime toDate, string traceId = null, bool? audit = null)
        {
            return repository.DbAccess.Execute(
                db =>
                {
                    var expression = repository.DbAccess.From<EventLog>();

                    // an entry can be written after its user was deleted (e.g. by the spam check), it is listed without a user
                    expression.LeftJoin<User>((e, u) => u.ID == (e.UserID ?? guestUserId));

                    expression.Where<EventLog, User>(
                        (a, b) => (a.BoardID == boardId || (a.BoardID == null && b.BoardID == boardId))
                                  && a.EventTime >= sinceDate && a.EventTime <= toDate);

                    if (IsTraceId(traceId))
                    {
                        // the trace id of the entry or of an earlier occurrence of a repeated error (TraceIds)
                        var quoted = $"\"{traceId}\"";
                        expression.And(a => a.TraceId == traceId || a.Description.Contains(quoted));
                    }

                    AuditFilter(expression, audit);

                    expression.GroupBy(a => a.Type).Select(a => new { a.Type, Count = Sql.Count(a.ID) });

                    return db.Dictionary<int, int>(expression);
                });
        }

        /// <summary>
        /// Deletes log entries of a board: the entries written on the board and the entries without a board of
        /// its users. The entries without a board and without a user are listed for every board, only a host
        /// admin deletes them (an admin of one board deleted them for all boards).
        /// </summary>
        /// <param name="boardId">The board.</param>
        /// <param name="id">Only this entry (null: all entries of the board).</param>
        /// <param name="spamOnly">Only the spam entries (the spam log).</param>
        /// <param name="includeGlobal">Also the entries without a board and without a user (host admin).</param>
        /// <param name="audit">
        /// <see langword="false"/>: not the entries of the audit log (they are only deleted when they are older than the
        /// days the board keeps them), <see langword="null"/>: all entries.
        /// </param>
        /// <returns>The number of deleted entries.</returns>
        public Task<int> DeleteBoardEntriesAsync(int boardId, int? id = null, bool spamOnly = false, bool includeGlobal = false, bool? audit = null)
        {
            return repository.DbAccess.ExecuteAsync(
                db =>
                {
                    var boardUsers = db.From<User>().Where(u => u.BoardID == boardId).Select(u => u.ID);

                    var q = db.From<EventLog>();

                    if (includeGlobal)
                    {
                        q.Where(
                            e => e.BoardID == boardId
                                 || (e.BoardID == null && (e.UserID == null || Sql.In(e.UserID, boardUsers))));
                    }
                    else
                    {
                        q.Where(e => e.BoardID == boardId || (e.BoardID == null && Sql.In(e.UserID, boardUsers)));
                    }

                    if (id.HasValue)
                    {
                        q.And(e => e.ID == id.Value);
                    }

                    if (spamOnly)
                    {
                        q.And(e => Sql.In(e.Type, SpamTypes));
                    }

                    AuditFilter(q, audit);

                    return db.DeleteAsync(q);
                });
        }

        /// <summary>
        /// Deletes the old entries (the event log clean up task runs it every hour): the diagnostic entries of each board
        /// that are older than the days the board keeps them, the entries without a board (e.g. of a background task)
        /// that are older than the longest of these days, then the oldest diagnostic entries when there are more than the
        /// number of entries that are kept (only above that number + 50, so the entries aren't deleted on every run).
        /// The entries of the audit log are kept for their own days and don't count for the number of entries: many
        /// errors don't push them out.
        /// </summary>
        /// <param name="maxDaysByBoard">The days each board keeps its entries (EventLogMaxDays), by the id of the board.</param>
        /// <param name="maxRows">The number of entries that are kept (EventLogMaxMessages).</param>
        /// <param name="auditDaysByBoard">
        /// The days each board keeps the entries of its audit log (AuditLogMaxDays), by the id of the board;
        /// <see langword="null"/>: the days of the event log.
        /// </param>
        /// <returns>The number of deleted entries.</returns>
        public int DeleteOld(
            IReadOnlyDictionary<int, int> maxDaysByBoard,
            int maxRows,
            IReadOnlyDictionary<int, int> auditDaysByBoard = null)
        {
            ArgumentNullException.ThrowIfNull(maxDaysByBoard);

            auditDaysByBoard ??= maxDaysByBoard;

            // the times of the entries are UTC
            var now = DateTime.UtcNow;
            var deleted = 0;

            deleted += DeleteOlder(repository, maxDaysByBoard, now, false);
            deleted += DeleteOlder(repository, auditDaysByBoard, now, true);

            var total = repository.DbAccess.Execute(
                db => db.Count<EventLog>(x => !Sql.In(x.Type, AuditTypes)));

            if (total < maxRows + 50)
            {
                return deleted;
            }

            var expression = repository.DbAccess.From<EventLog>();

            expression.Where(x => !Sql.In(x.Type, AuditTypes)).OrderBy(x => x.EventTime).ThenBy(x => x.ID)
                .Limit((int)(total - maxRows)).Select(x => x.ID);

            var oldestIds = repository.DbAccess.Execute(db => db.Column<int>(expression));

            // in parts: the first run on a big table can delete many entries
            foreach (var chunk in oldestIds.Chunk(500))
            {
                deleted += repository.DbAccess.Execute(db => db.DeleteByIds<EventLog>(chunk));
            }

            return deleted;
        }

        /// <summary>
        /// Removes the personal data of the visitors from the old entries (the board setting EventLogAnonymizeDays,
        /// the event log clean up task runs it every hour): the IP address and the user agent of the request and the IP
        /// addresses in the message (see <see cref="EventLogPrivacy"/>) of the entries of each board that are older
        /// than the days of the board, the entries without a board after the shortest of these days. Only the entries
        /// that still have an IP address or a user agent are read.
        /// </summary>
        /// <param name="daysByBoard">The days after which each board removes the data (0: never), by the id of the board.</param>
        /// <returns>The number of changed entries.</returns>
        public int AnonymizeOld(IReadOnlyDictionary<int, int> daysByBoard)
        {
            ArgumentNullException.ThrowIfNull(daysByBoard);

            var now = DateTime.UtcNow;
            var boards = daysByBoard.Where(d => d.Value > 0).ToList();
            var changed = 0;

            foreach (var (boardId, days) in boards)
            {
                var limit = now.AddDays(-days);

                changed += repository.Anonymize(
                    id => e => e.ID > id && e.BoardID == boardId && e.EventTime < limit
                               && (e.Description.Contains("\"UserIP\":\"") || e.Description.Contains("\"UserAgent\":\"")));
            }

            if (boards.Count > 0)
            {
                var shortest = now.AddDays(-boards.Min(b => b.Value));

                changed += repository.Anonymize(
                    id => e => e.ID > id && e.BoardID == null && e.EventTime < shortest
                               && (e.Description.Contains("\"UserIP\":\"") || e.Description.Contains("\"UserAgent\":\"")));
            }

            return changed;
        }

        /// <summary>
        /// Deletes the entries of the audit log or the other entries of each board that are older than the days of the
        /// board, the entries without a board after the longest of these days.
        /// </summary>
        /// <param name="eventLog">The repository.</param>
        /// <param name="daysByBoard">The days, by the id of the board.</param>
        /// <param name="now">The current time (UTC).</param>
        /// <param name="audit">The entries of the audit log (true) or the other entries (false).</param>
        /// <returns>The number of deleted entries.</returns>
        private static int DeleteOlder(IRepository<EventLog> eventLog, IReadOnlyDictionary<int, int> daysByBoard, DateTime now, bool audit)
        {
            var deleted = 0;

            foreach (var (boardId, days) in daysByBoard)
            {
                var limit = now.AddDays(-days);

                deleted += audit
                               ? eventLog.Delete(x => x.BoardID == boardId && x.EventTime < limit && Sql.In(x.Type, AuditTypes))
                               : eventLog.Delete(x => x.BoardID == boardId && x.EventTime < limit && !Sql.In(x.Type, AuditTypes));
            }

            if (daysByBoard.Count > 0)
            {
                var longest = now.AddDays(-daysByBoard.Values.Max());

                deleted += audit
                               ? eventLog.Delete(x => x.BoardID == null && x.EventTime < longest && Sql.In(x.Type, AuditTypes))
                               : eventLog.Delete(x => x.BoardID == null && x.EventTime < longest && !Sql.In(x.Type, AuditTypes));
            }

            return deleted;
        }

        /// <summary>
        /// Removes the personal data of the entries that match, in parts of 500 entries (by their id, so each entry is
        /// read once).
        /// </summary>
        /// <param name="criteria">The entries after an id that are changed.</param>
        /// <returns>The number of changed entries.</returns>
        private int Anonymize(Func<int, Expression<Func<EventLog, bool>>> criteria)
        {
            var changed = 0;
            var lastId = 0;

            while (true)
            {
                var id = lastId;
                var entries = repository.DbAccess.Execute(
                    db => db.Select(
                        db.From<EventLog>().Where(criteria(id)).OrderBy(e => e.ID).Limit(500)));

                foreach (var entry in entries)
                {
                    var description = EventLogPrivacy.Anonymize(entry.Description);

                    if (description != entry.Description)
                    {
                        repository.UpdateOnly(() => new EventLog { Description = description }, e => e.ID == entry.ID);
                        changed++;
                    }
                }

                if (entries.Count < 500)
                {
                    return changed;
                }

                lastId = entries[^1].ID;
            }
        }
    }

    /// <summary>
    /// Filters the entries of the audit log.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <param name="audit">
    /// <see langword="true"/>: only the entries of the audit log, <see langword="false"/>: without them,
    /// <see langword="null"/>: all entries.
    /// </param>
    private static void AuditFilter(Query<EventLog> expression, bool? audit)
    {
        switch (audit)
        {
            case true:
                expression.And(a => Sql.In(a.Type, AuditTypes));
                break;
            case false:
                expression.And(a => !Sql.In(a.Type, AuditTypes));
                break;
        }
    }

}