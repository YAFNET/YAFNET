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

namespace YAF.Core.Tasks;

using System;
using System.Collections.Concurrent;
using System.Threading;

using YAF.Core.Model;
using YAF.Types.Constants;
using YAF.Types.Models;

/// <summary>
/// The Update Search Index task.
/// </summary>
public class UpdateSearchIndexTask : LongBackgroundTask
{
    /// <summary>
    /// How long the task waits after an update that failed (e.g. the folder is not writable), before it is done again.
    /// </summary>
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The time (utc) of the next update of a board after one that failed (every run is a new instance of the task).
    /// </summary>
    private static readonly ConcurrentDictionary<int, DateTime> Retries = new();

    /// <summary>
    ///   Initializes a new instance of the <see cref = "UpdateSearchIndexTask" /> class.
    /// </summary>
    public UpdateSearchIndexTask()
    {
        // set interval values...
        this.StartDelayMs = 30000;
    }

    /// <summary>
    ///   Gets TaskName.
    /// </summary>
    public static string TaskName { get; } = "UpdateSearchIndexTask";

    /// <summary>
    /// The run once.
    /// </summary>
    public override void RunOnce()
    {
        // restores the state before the update if it fails
        Action failed = null;

        try
        {
            Thread.BeginCriticalRegion();

            // during the installation the board settings are of no board
            if (BoardContext.Current == null || BoardContext.Current.BoardSettings.BoardId == 0)
            {
                return;
            }

            var boardSettings = BoardContext.Current.BoardSettings;

            if (Retries.TryGetValue(boardSettings.BoardId, out var retryAt) && DateTime.UtcNow < retryAt)
            {
                return;
            }

            // all posts are indexed again when the index is gone or damaged
            if (!this.Get<ISearch>().IndexExists)
            {
                boardSettings.ForceUpdateSearchIndex = true;
            }

            var forceUpdate = boardSettings.ForceUpdateSearchIndex;
            var lastUpdate = boardSettings.LastSearchIndexUpdated;

            var lastSend = GetLastSend();

            if (!IsTimeToUpdateSearchIndex(lastSend))
            {
                return;
            }

            // the start of the update saved it as done
            failed = () =>
                {
                    Retries[boardSettings.BoardId] = DateTime.UtcNow.Add(RetryDelay);

                    boardSettings.LastSearchIndexUpdated = lastUpdate;
                    boardSettings.ForceUpdateSearchIndex = forceUpdate;

                    this.Get<BoardSettingsService>().SaveRegistry(boardSettings);
                };

            // reload all
            if (forceUpdate)
            {
                lastSend = DateTime.MinValue;

                // a damaged index can't be written, it is created again (the error is logged by the search)
                if (!this.Get<ISearch>().IndexExists && !this.Get<ISearch>().ClearSearchIndex())
                {
                    failed();
                    return;
                }
            }

            var forums = this.GetRepository<Forum>().ListAll(BoardContext.Current.PageBoardID);
            var topicTags = this.GetRepository<TopicTag>().ListAll();

            // new and edited posts are indexed when they are saved, so only the posts changed since the last
            // update are indexed again (not every post of the forum), all posts only on the first or a forced update
            DateTime? changedSince = lastSend == DateTime.MinValue ? null : lastSend;

            foreach (var messages in from forum in forums.Select(forum => forum.Item2)
                     where forum.LastPosted.HasValue && forum.LastPosted.Value > lastSend
                     select this.GetRepository<Message>().GetAllSearchMessagesByForum(forum.ID, topicTags, changedSince))
            {
                this.Get<ISearch>().AddSearchIndexAsync(messages).Wait();
            }

            this.Get<ILoggerService>().Log(
                "search index updated",
                EventLogTypes.Information,
                null,
                "Update Search Index Task");
        }
        catch (Exception x)
        {
            this.Logger.Error(x, $"Error In {TaskName} Task");

            this.RestoreState(failed);
        }
        finally
        {
            Thread.EndCriticalRegion();
        }
    }

    /// <summary>
    /// Restores the state before an update that failed with an error (e.g. of the database, saving the state can fail
    /// as well).
    /// </summary>
    /// <param name="failed">Restores the state, null if the update was not started.</param>
    private void RestoreState(Action failed)
    {
        try
        {
            failed?.Invoke();
        }
        catch (Exception x)
        {
            this.Logger.Error(x, $"Error In {TaskName} Task");
        }
    }

    /// <summary>
    /// Gets the last send.
    /// </summary>
    /// <returns>DateTime.</returns>
    private static DateTime GetLastSend()
    {
        var lastSend = DateTime.MinValue;

        var boardSettings = BoardContext.Current.BoardSettings;

        if (!boardSettings.LastSearchIndexUpdated.IsSet())
        {
            return lastSend;
        }

        try
        {
            lastSend = Convert.ToDateTime(boardSettings.LastSearchIndexUpdated, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            lastSend = DateTime.MinValue;
        }

        return lastSend;
    }

    /// <summary>
    /// The is time to update search index.
    /// </summary>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    private static bool IsTimeToUpdateSearchIndex(DateTime lastSend)
    {
        var boardSettings = BoardContext.Current.BoardSettings;

        var sendEveryXHours = boardSettings.UpdateSearchIndexEveryXHours;

        if (boardSettings.ForceUpdateSearchIndex)
        {
            // utc, it is compared with the (utc) times of the posts
            boardSettings.LastSearchIndexUpdated = DateTime.UtcNow.ToString(CultureInfo.InvariantCulture);
            boardSettings.ForceUpdateSearchIndex = false;

            BoardContext.Current.Get<BoardSettingsService>().SaveRegistry(boardSettings);

            return true;
        }

        // the last update is utc, the night (12 to 6 am) is the time of the server
        var updateIndex = lastSend < DateTime.UtcNow.AddHours(-sendEveryXHours)
                          && DateTime.Now < DateTime.Today.AddHours(6);

        if (!updateIndex)
        {
            return false;
        }

        // utc, it is compared with the (utc) times of the posts
        boardSettings.LastSearchIndexUpdated = DateTime.UtcNow.ToString(CultureInfo.InvariantCulture);

        BoardContext.Current.Get<BoardSettingsService>().SaveRegistry(boardSettings);

        return true;
    }
}