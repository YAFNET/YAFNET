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

using System;

namespace YAF.Core.Helpers;

using System.Threading;

using Microsoft.Extensions.Caching.Memory;

using YAF.Core.Services.Cache;

/// <summary>
///     Provides the settings of the current board, loaded from the database and kept in the memory cache.
/// </summary>
public class CurrentBoardSettings : IReadWriteProvider<BoardSettings>
{
    /// <summary>
    ///     Provides the id of the current board.
    /// </summary>
    private readonly IHaveBoardID haveBoardId;

    /// <summary>
    ///     Injects the services into the loaded settings.
    /// </summary>
    private readonly IInjectServices injectServices;

    /// <summary>
    ///     The memory of the forum caches.
    /// </summary>
    private readonly ForumMemoryCache memoryCache;

    /// <summary>
    ///     Makes the cache key specific to the board.
    /// </summary>
    private readonly ITreatCacheKey treatCacheKey;

    /// <summary>
    ///     The version of the cached settings of all boards: it changes when settings are removed from the cache
    ///     or replaced (a reset, a new instance).
    /// </summary>
    private static long version;

    /// <summary>
    ///     The settings that the instance has read, see <see cref="Instance"/>.
    /// </summary>
    private Snapshot snapshot;

    /// <summary>
    /// Initializes a new instance of the <see cref="CurrentBoardSettings"/> class.
    /// </summary>
    /// <param name="injectServices">
    /// The inject services.
    /// </param>
    /// <param name="haveBoardId">
    /// The have board id.
    /// </param>
    /// <param name="treatCacheKey">
    /// The treat Cache Key.
    /// </param>
    /// <param name="memoryCache">
    /// The memory of the forum caches.
    /// </param>
    public CurrentBoardSettings(
        IInjectServices injectServices,
        IHaveBoardID haveBoardId,
        ITreatCacheKey treatCacheKey,
        ForumMemoryCache memoryCache)
    {
        ArgumentNullException.ThrowIfNull(injectServices);
        ArgumentNullException.ThrowIfNull(haveBoardId);
        ArgumentNullException.ThrowIfNull(treatCacheKey);
        ArgumentNullException.ThrowIfNull(memoryCache);

        this.injectServices = injectServices;
        this.haveBoardId = haveBoardId;
        this.treatCacheKey = treatCacheKey;
        this.memoryCache = memoryCache;
    }

    /// <summary>
    ///     Gets or sets the board settings in the cache (<see langword="null"/> resets them). Reading them loads them
    ///     from the database if they are not cached. The instance keeps the settings it has read until the cached settings change (a page reads them
    ///     hundreds of times, every read of the memory cache took about 1 µs).
    /// </summary>
    public BoardSettings Instance
    {
        get
        {
            // read before the cache: a change while the settings are read is seen by the next read
            var currentVersion = Interlocked.Read(ref version);
            var boardId = this.haveBoardId.BoardID;
            var current = this.snapshot;

            if (current != null && current.Version == currentVersion && current.BoardId == boardId)
            {
                return current.Settings;
            }

            var key = this.treatCacheKey.Treat(Constants.Cache.BoardSettings);

            if (!this.memoryCache.TryGetValue(key, out BoardSettings boardSettings))
            {
                boardSettings = BoardContext.Current.Get<BoardSettingsService>().LoadBoardSettings(boardId, null);

                // inject
                this.injectServices.Inject(boardSettings);

                this.Store(key, boardSettings);
            }

            this.snapshot = new Snapshot(boardSettings, boardId, currentVersion);

            return boardSettings;
        }

        set
        {
            // null resets the settings (it was ignored, the cache does not take null)
            if (value is null)
            {
                this.Reset();
                return;
            }

            this.Store(this.treatCacheKey.Treat(Constants.Cache.BoardSettings), value);
            this.snapshot = null;
        }
    }

    /// <summary>
    /// Removes the board settings from the cache, so they are loaded again on the next access.
    /// </summary>
    public void Reset()
    {
        this.memoryCache.Remove(this.treatCacheKey.Treat(Constants.Cache.BoardSettings));
        Interlocked.Increment(ref version);
        this.snapshot = null;
    }

    /// <summary>
    /// Caches the settings. The version changes at once, so the other instances read the cache again (the removed
    /// callback of the memory cache runs later on another thread, it only covers a removal by others).
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="settings">The settings.</param>
    private void Store(string key, BoardSettings settings)
    {
        this.memoryCache.Set(
            key,
            settings,
            new MemoryCacheEntryOptions().RegisterPostEvictionCallback((_, _, _, _) => Interlocked.Increment(ref version)));

        Interlocked.Increment(ref version);
    }

    /// <summary>
    /// The settings that an instance has read.
    /// </summary>
    /// <param name="Settings">The settings.</param>
    /// <param name="BoardId">The id of the board.</param>
    /// <param name="Version">The version of the cached settings.</param>
    private sealed record Snapshot(BoardSettings Settings, int BoardId, long Version);
}