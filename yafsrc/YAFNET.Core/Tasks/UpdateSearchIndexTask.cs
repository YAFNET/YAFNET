/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
* Copyright (C) 2014-2027 Ingo Herbote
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
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// Updates the search index with the posts changed since the last update (all posts on the first or a forced update),
/// every <see cref="BoardSettings.UpdateSearchIndexEveryXHours"/> hours at night or when the update is forced.
/// </summary>
public class UpdateSearchIndexTask : IntermittentBackgroundTask
{
    /// <summary>
    /// How long the task waits after an update that failed (e.g. the folder is not writable), before it is done again.
    /// </summary>
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The time (UTC) of the next update after one that failed.
    /// </summary>
    private DateTime retryAt = DateTime.MinValue;

    /// <summary>
    ///   Initializes a new instance of the <see cref = "UpdateSearchIndexTask" /> class.
    /// </summary>
    public UpdateSearchIndexTask()
    {
        // set interval values...
        this.StartDelayMs = 30000;

        // checks every minute if the update is due (an admin can request it)
        this.RunPeriodMs = 60000;
    }

    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    /// <value>
    /// The name of the task.
    /// </value>
    public override string TaskName => nameof(UpdateSearchIndexTask);

    /// <summary>
    /// Gets the task description.
    /// </summary>
    /// <value>
    /// The task description.
    /// </value>
    public override string TaskDescription => "Updates the search index.";

    /// <summary>
    /// Updates the search index if it is time; nothing is done during the installation. A failure is logged, the update
    /// is done again later.
    /// </summary>
    /// <returns>A task that represents the work.</returns>
    public async override Task RunOnceAsync()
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

            if (this.TimeProvider.GetUtcNow().UtcDateTime < this.retryAt)
            {
                return;
            }

            this.ForceUpdateOfOutdatedIndex();

            var forceUpdate = BoardContext.Current.BoardSettings.ForceUpdateSearchIndex;

            var lastUpdate = BoardContext.Current.BoardSettings.LastSearchIndexUpdated;
            var lastSend = GetLastSend();

            if (!this.IsTimeToUpdateSearchIndex(lastSend))
            {
                return;
            }

            // the start of the update saved it as done
            failed = () =>
            {
                this.retryAt = this.TimeProvider.GetUtcNow().UtcDateTime.Add(RetryDelay);

                RequestUpdateAgain(lastUpdate, forceUpdate);
            };

            // reload all
            if (forceUpdate)
            {
                lastSend = DateTime.MinValue;

                // a damaged index can't be written, it is created again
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
                // the application stops: the next start does the whole update again
                if (this.StoppingToken.IsCancellationRequested)
                {
                    RequestUpdateAgain(lastUpdate, forceUpdate);
                    return;
                }

                // the error is logged by the search
                if (!await this.Get<ISearch>().AddSearchIndexAsync(messages))
                {
                    failed();
                    return;
                }
            }

            this.Get<ILogger<UpdateSearchIndexTask>>().SearchIndexUpdated();
        }
        catch (Exception x)
        {
            this.Logger.TaskFailed(x, this.TaskName);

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
            this.Logger.TaskFailed(x, this.TaskName);
        }
    }

    /// <summary>
    /// All posts are indexed again when the index is gone or damaged, or when it was created by an older version or for another language of the board.
    /// </summary>
    private void ForceUpdateOfOutdatedIndex()
    {
        var boardSettings = BoardContext.Current.BoardSettings;
        var format = SearchAnalyzer.GetFormat(boardSettings.Culture);

        if (boardSettings.SearchIndexFormat != format)
        {
            boardSettings.SearchIndexFormat = format;
            boardSettings.ForceUpdateSearchIndex = true;
        }
        else if (!this.Get<ISearch>().IndexExists)
        {
            boardSettings.ForceUpdateSearchIndex = true;
        }
    }

    /// <summary>
    /// Restores the state before an update that was not finished (the start of an update saves it as done), so the
    /// posts that were not indexed are not missing in the search.
    /// </summary>
    /// <param name="lastUpdate">The time of the last update before this one.</param>
    /// <param name="forceUpdate">Whether all posts are indexed.</param>
    private static void RequestUpdateAgain(string lastUpdate, bool forceUpdate)
    {
        var boardSettings = BoardContext.Current.BoardSettings;

        boardSettings.LastSearchIndexUpdated = lastUpdate;
        boardSettings.ForceUpdateSearchIndex = forceUpdate;

        SaveState(boardSettings);
    }

    /// <summary>
    /// Saves the state of the index, not the other settings (an admin may save them at the same time).
    /// </summary>
    /// <param name="boardSettings">The board settings.</param>
    private static void SaveState(BoardSettings boardSettings)
    {
        BoardContext.Current.Get<BoardSettingsService>().SaveValues(
            boardSettings,
            nameof(BoardSettings.LastSearchIndexUpdated),
            nameof(BoardSettings.ForceUpdateSearchIndex),
            nameof(BoardSettings.SearchIndexFormat));
    }

    /// <summary>
    /// Gets the time of the last search index update from the board settings.
    /// </summary>
    /// <returns>The time of the last update, <see cref="DateTime.MinValue"/> if there was none or it can't be read.</returns>
    private static DateTime GetLastSend()
    {
        // never updated, or not a date: DateTime.MinValue
        _ = DateTime.TryParse(
            BoardContext.Current.BoardSettings.LastSearchIndexUpdated,
            CultureInfo.InvariantCulture,
            out var lastSend);

        return lastSend;
    }

    /// <summary>
    /// Determines whether it is time to update the search index: the update is forced, or the last update is older
    /// than the configured hours and it is night (before 6 am server time). If so, the time of the update is saved
    /// (and the forced update is reset).
    /// </summary>
    /// <param name="lastSend">The time (UTC) of the last update.</param>
    /// <returns>
    /// <see langword="true"/> if the search index is to be updated now.
    /// </returns>
    private bool IsTimeToUpdateSearchIndex(DateTime lastSend)
    {
        var boardSettings = BoardContext.Current.BoardSettings;

        var now = this.TimeProvider.GetUtcNow().UtcDateTime;

        var sendEveryXHours = boardSettings.UpdateSearchIndexEveryXHours;

        if (boardSettings.ForceUpdateSearchIndex)
        {
            boardSettings.LastSearchIndexUpdated = now.ToString(CultureInfo.InvariantCulture);
            boardSettings.ForceUpdateSearchIndex = false;

            SaveState(boardSettings);

            return true;
        }

        // the last update is stored in utc like the post times, the update runs at night (server time)
        var updateIndex = lastSend < now.AddHours(-sendEveryXHours)
                          && this.TimeProvider.GetLocalNow().Hour < 6;

        if (!updateIndex)
        {
            return false;
        }

        boardSettings.LastSearchIndexUpdated = now.ToString(CultureInfo.InvariantCulture);

        SaveState(boardSettings);

        return true;
    }
}