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
using System.Threading.Tasks;

using YAF.Core.Services;
using YAF.Types.Models;

/// <summary>
/// The MailQueue repository extensions.
/// </summary>
public static class MailQueueRepositoryExtensions
{
    /// <summary>
    /// The pending state.
    /// </summary>
    private const int Pending = (int)MailQueueStatus.Pending;

    /// <summary>
    /// The sent state.
    /// </summary>
    private const int Sent = (int)MailQueueStatus.Sent;

    /// <summary>
    /// The failed state.
    /// </summary>
    private const int Failed = (int)MailQueueStatus.Failed;

    /// <param name="repository">The repository.</param>
    extension(IRepository<MailQueue> repository)
    {
        /// <summary>
        /// Takes due mails for a sender: each mail is locked until <paramref name="lockedUntil"/>, a mail that another
        /// sender (e.g. another server of a web farm) took at the same time is left out.
        /// </summary>
        /// <param name="now">The time (UTC).</param>
        /// <param name="lockedUntil">Until when the mails are locked.</param>
        /// <param name="count">The most mails.</param>
        /// <returns>The mails of the sender, the oldest first.</returns>
        public async Task<List<MailQueue>> ClaimDueAsync(DateTime now, DateTime lockedUntil, int count)
        {
            var expression = repository.DbAccess.From<MailQueue>();

            expression.Where(
                    m => m.Status == Pending && m.NextAttempt <= now && (m.LockedUntil == null || m.LockedUntil < now))
                .OrderBy(m => m.NextAttempt).ThenBy(m => m.ID).Limit(count);

            var due = await repository.DbAccess.ExecuteAsync(db => db.SelectAsync(expression));

            var claimed = new List<MailQueue>();

            foreach (var mail in due)
            {
                var id = mail.ID;

                // only when no other sender locked it in the meantime
                var updated = await repository.UpdateOnlyAsync(
                    () => new MailQueue { LockedUntil = lockedUntil },
                    m => m.ID == id && m.Status == Pending && (m.LockedUntil == null || m.LockedUntil < now));

                if (updated == 1)
                {
                    mail.LockedUntil = lockedUntil;
                    claimed.Add(mail);
                }
            }

            return claimed;
        }

        /// <summary>
        /// Marks the mail as sent (the mail server accepted it): the content is removed, the mail is kept for the
        /// limit per hour and the mail queue page.
        /// </summary>
        /// <param name="id">The mail id.</param>
        /// <param name="tries">The attempts.</param>
        /// <param name="now">The time (UTC).</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task MarkSentAsync(int id, int tries, DateTime now)
        {
            return repository.UpdateOnlyAsync(
                () => new MailQueue
                      {
                          Status = Sent, SentOn = now, Tries = tries, Message = null, LastError = null, LockedUntil = null
                      },
                m => m.ID == id);
        }

        /// <summary>
        /// Marks the mail as failed: it is not sent again.
        /// </summary>
        /// <param name="id">The mail id.</param>
        /// <param name="tries">The attempts.</param>
        /// <param name="error">The error.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task MarkFailedAsync(int id, int tries, string error)
        {
            var lastError = error.Truncate(1000);

            return repository.UpdateOnlyAsync(
                () => new MailQueue { Status = Failed, Tries = tries, LastError = lastError, LockedUntil = null },
                m => m.ID == id);
        }

        /// <summary>
        /// Schedules another attempt to send the mail at <paramref name="nextAttempt"/>.
        /// </summary>
        /// <param name="id">The mail id.</param>
        /// <param name="tries">The attempts.</param>
        /// <param name="nextAttempt">The next attempt (UTC).</param>
        /// <param name="error">The error.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task RetryLaterAsync(int id, int tries, DateTime nextAttempt, string error)
        {
            var lastError = error.Truncate(1000);

            return repository.UpdateOnlyAsync(
                () => new MailQueue { Tries = tries, NextAttempt = nextAttempt, LastError = lastError, LockedUntil = null },
                m => m.ID == id);
        }

        /// <summary>
        /// Releases the lock of a mail the sender did not try (e.g. after a lost connection): the next sender takes it.
        /// </summary>
        /// <param name="id">The mail id.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task ReleaseAsync(int id)
        {
            return repository.UpdateOnlyAsync(() => new MailQueue { LockedUntil = null }, m => m.ID == id);
        }

        /// <summary>
        /// Pauses the sending when the mail server throttles it: no waiting mail is sent before
        /// <paramref name="until"/> (saved in the queue, so the pause is kept after a restart and on the other
        /// servers of a web farm).
        /// </summary>
        /// <param name="until">The end of the pause (UTC).</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task PauseAsync(DateTime until)
        {
            return repository.UpdateOnlyAsync(
                () => new MailQueue { NextAttempt = until },
                m => m.Status == Pending && m.NextAttempt < until);
        }

        /// <summary>
        /// Counts the mails the mail server accepted since <paramref name="since"/>.
        /// </summary>
        /// <param name="since">The time (UTC).</param>
        /// <returns>The number of mails.</returns>
        public Task<long> CountSentSinceAsync(DateTime since)
        {
            return repository.CountAsync(m => m.Status == Sent && m.SentOn >= since);
        }

        /// <summary>
        /// Sends failed or waiting mails at once (the admin fixed the mail settings): they get new attempts.
        /// </summary>
        /// <param name="ids">The mail ids (null: all failed and waiting mails).</param>
        /// <param name="now">The time (UTC).</param>
        /// <returns>The number of mails that get a new attempt.</returns>
        public Task<int> RetryNowAsync(IList<int> ids, DateTime now)
        {
            // whole seconds like the time of the sender, with the fraction the mails were not due yet when it was woken up
            // (SQL Server and PostgreSQL) and waited for the next run of the background task
            now = MailQueueProcessor.Truncate(now);

            if (ids is null)
            {
                return repository.UpdateOnlyAsync(
                    () => new MailQueue { Status = Pending, NextAttempt = now, Tries = 0, LockedUntil = null },
                    m => m.Status == Failed || m.Status == Pending);
            }

            return ids.Count == 0
                       ? Task.FromResult(0)
                       : repository.UpdateOnlyAsync(
                           () => new MailQueue { Status = Pending, NextAttempt = now, Tries = 0, LockedUntil = null },
                           m => Sql.In(m.ID, ids) && (m.Status == Failed || m.Status == Pending));
        }

        /// <summary>
        /// Deletes the sent mails older than <paramref name="sentBefore"/> and the failed mails queued before
        /// <paramref name="failedBefore"/>.
        /// </summary>
        /// <param name="sentBefore">The time (UTC).</param>
        /// <param name="failedBefore">The time (UTC).</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task CleanUpAsync(DateTime sentBefore, DateTime failedBefore)
        {
            await repository.DeleteAsync(m => m.Status == Sent && m.SentOn < sentBefore);
            await repository.DeleteAsync(m => m.Status == Failed && m.Created < failedBefore);
        }
    }
}
