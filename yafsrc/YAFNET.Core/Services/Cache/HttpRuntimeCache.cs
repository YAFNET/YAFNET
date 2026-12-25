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

namespace YAF.Core.Services.Cache;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Caching.Memory;

/// <summary>
/// The data cache of the forum, it stores the items in the <see cref="ForumMemoryCache"/> of the application. The
/// keys are board specific (see <see cref="ITreatCacheKey"/>).
/// </summary>
public class HttpRuntimeCache : IDataCache
{
    /// <summary>
    ///   The memory of the cache.
    /// </summary>
    private readonly ForumMemoryCache _memoryCache;

    /// <summary>
    ///   The provider of the lock objects of the keys.
    /// </summary>
    private readonly IHaveLockObject _haveLockObject;

    /// <summary>
    ///   The service that makes the keys board specific.
    /// </summary>
    private readonly ITreatCacheKey _treatCacheKey;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpRuntimeCache"></see>
    ///   class.
    /// </summary>
    /// <param name="memoryCache">
    /// The memory of the cache.
    /// </param>
    /// <param name="haveLockObject">
    /// The provider of the lock objects of the keys.
    /// </param>
    /// <param name="treatCacheKey">
    /// The service that makes the keys board specific.
    /// </param>
    public HttpRuntimeCache(
        ForumMemoryCache memoryCache,
        IHaveLockObject haveLockObject,
        ITreatCacheKey treatCacheKey)
    {
        ArgumentNullException.ThrowIfNull(memoryCache);
        ArgumentNullException.ThrowIfNull(haveLockObject);
        ArgumentNullException.ThrowIfNull(treatCacheKey);

        this._memoryCache = memoryCache;
        this._haveLockObject = haveLockObject;
        this._treatCacheKey = treatCacheKey;
    }

    /// <summary>
    ///   Gets or sets a cache item (without expiration).
    /// </summary>
    /// <param name = "key">
    ///   The key.
    /// </param>
    /// <returns>The cached value, or <see langword="null"/> if there is none.</returns>
    public object this[string key]
    {
        get => this.Get(key);

        set => this.Set(key, value);
    }

    /// <summary>
    /// Gets all cache items of the forum (of all boards) whose value is a <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The type of the values (<see cref="object"/> for all items).</typeparam>
    /// <returns>
    /// The items with the keys as they were given (without the prefix and the board id).
    /// </returns>
    public IEnumerable<KeyValuePair<string, T>> GetAll<T>()
    {
        foreach (var item in this._memoryCache.Keys.OfType<string>()
                     .Where(key => key.StartsWith($"{Constants.Cache.YafCacheKey}$", StringComparison.Ordinal)))
        {
            // the item can be removed or expired in the meantime
            if (!this._memoryCache.TryGetValue(item, out var value) || value is not T typedValue)
            {
                continue;
            }

            // key parts are YAFCACHE$[Provided Name]$[Possibily More]"
            var key = item.Split('$')[1];

            yield return new KeyValuePair<string, T>(key, typedValue);
        }
    }

    /// <summary>
    /// Gets a cached value, or gets the value and caches it without expiration. A default value (e.g.
    /// <see langword="null"/>) is not cached.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <param name="getValue">
    /// The function that gets the value if it is not cached.
    /// </param>
    /// <returns>
    /// The cached or the new value.
    /// </returns>
    public T GetOrSet<T>(string key, Func<T> getValue)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(getValue);

        return this.GetOrSetInternal(
            key,
            getValue,
            c => this.Add(key, c, null));
    }

    /// <summary>
    /// Gets a cached task, or starts the task and caches it without expiration. A task that fails or is canceled
    /// is removed from the cache again.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <param name="getValue">
    /// The function that gets the value if it is not cached.
    /// </param>
    /// <returns>
    /// The cached or the new task.
    /// </returns>
    public Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> getValue)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(getValue);

        return this.GetOrSetInternal(
            key,
            getValue,
            c =>
            {
                this.Add(key, c, null);

                this.RemoveWhenFailed(key, c);
            });
    }

    /// <summary>
    /// Gets a cached value, or gets the value and caches it for a time. A default value (e.g.
    /// <see langword="null"/>) is not cached.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <param name="getValue">
    /// The function that gets the value if it is not cached.
    /// </param>
    /// <param name="timeout">
    /// The time after which the cached value expires.
    /// </param>
    /// <returns>
    /// The cached or the new value.
    /// </returns>
    public T GetOrSet<T>(string key, Func<T> getValue, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(getValue);

        return this.GetOrSetInternal(
            key,
            getValue,
            c => this.Add(key, c, DateTimeOffset.UtcNow + timeout));
    }

    /// <summary>
    /// Gets a cached task, or starts the task and caches it for a time. A task that fails or is canceled is
    /// removed from the cache again.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">The key.</param>
    /// <param name="getValue">The function that gets the value if it is not cached.</param>
    /// <param name="timeout">The time after which the cached task expires.</param>
    /// <returns>The cached or the new task.</returns>
    public Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> getValue, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(getValue);

        return this.GetOrSetInternal(
            key,
            getValue,
            c =>
            {
                this.Add(key, c, DateTimeOffset.UtcNow + timeout);

                this.RemoveWhenFailed(key, c);
            });
    }

    /// <summary>
    /// Caches a value without expiration (replaces a cached value).
    /// </summary>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <param name="value">
    /// The value.
    /// </param>
    public void Set(string key, object value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);

        this._memoryCache.Set(this.CreateKey(key), value);
    }

    /// <summary>
    /// Caches a value for a time (replaces a cached value).
    /// </summary>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <param name="value">
    /// The value.
    /// </param>
    /// <param name="timeout">
    /// The time after which the cached value expires.
    /// </param>
    public void Set(string key, object value, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);

        this._memoryCache.Set(this.CreateKey(key), value, DateTimeOffset.UtcNow + timeout);
    }

    /// <summary>
    /// Gets a cached value.
    /// </summary>
    /// <param name="originalKey">
    /// The key.
    /// </param>
    /// <returns>
    /// The cached value, or <see langword="null"/> if there is none.
    /// </returns>
    public object Get(string originalKey)
    {
        ArgumentNullException.ThrowIfNull(originalKey);

        return this._memoryCache.Get(this.CreateKey(originalKey));
    }

    /// <summary>
    /// Removes a cache item.
    /// </summary>
    /// <param name="key">
    /// The key.
    /// </param>
    public void Remove(string key)
    {
        this._memoryCache.Remove(this.CreateKey(key));
    }

    /// <summary>
    /// Removes the cache items of all boards (also the items of a board that is not the current board).
    /// </summary>
    public void ClearAllBoards()
    {
        var keys = this._memoryCache.Keys.OfType<string>()
            .Where(key => key.StartsWith($"{Constants.Cache.YafCacheKey}$", StringComparison.Ordinal)).ToList();

        keys.ForEach(key => this._memoryCache.Remove(key));
    }

    /// <summary>
    /// Creates the key of the memory cache: the prefix of the forum, the key (with <c>$</c> replaced by <c>.</c>)
    /// and the board id.
    /// </summary>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <returns>
    /// The key of the memory cache.
    /// </returns>
    private string CreateKey(string key)
    {
        key = key.Replace('$', '.');
        return this._treatCacheKey.Treat($"{Constants.Cache.YafCacheKey}${key}");
    }

    /// <summary>
    /// Adds an item; an existing item (e.g. a value of another type) is kept.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    /// <param name="expiration">The time the item expires, <see langword="null"/> for no expiration.</param>
    private void Add(string key, object value, DateTimeOffset? expiration)
    {
        var actualKey = this.CreateKey(key);

        if (this._memoryCache.TryGetValue(actualKey, out _))
        {
            return;
        }

        this._memoryCache.Set(actualKey, value, new MemoryCacheEntryOptions { AbsoluteExpiration = expiration });
    }

    /// <summary>
    /// Removes a cached task again when it fails, so the next call loads the value again
    /// instead of getting the cached exception.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="task">The cached task.</param>
    private void RemoveWhenFailed(string key, Task task)
    {
        var actualKey = this.CreateKey(key);

        task.ContinueWith(
            t =>
            {
                // only remove this task, not a newer value cached in the meantime
                if (ReferenceEquals(this._memoryCache.Get(actualKey), t))
                {
                    this._memoryCache.Remove(actualKey);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.NotOnRanToCompletion | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <summary>
    /// Gets a cached value, or gets the value under the lock of the key and adds it with
    /// <paramref name="addToCacheFunction"/> (a default value is not added).
    /// </summary>
    /// <typeparam name="T">
    /// The type of the value.
    /// </typeparam>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <param name="getValue">
    /// The function that gets the value if it is not cached.
    /// </param>
    /// <param name="addToCacheFunction">
    /// The function that adds the new value to the cache.
    /// </param>
    /// <returns>
    /// The cached or the new value.
    /// </returns>
    private T GetOrSetInternal<T>(string key, Func<T> getValue, Action<T> addToCacheFunction)
    {
        var cachedItem = this.Get<T>(key);

        if (!Equals(cachedItem, default(T)))
        {
            return cachedItem;
        }

        lock (this._haveLockObject.Get(this.CreateKey(key)))
        {
            // now that we're on lockdown, try one more time...
            cachedItem = this.Get<T>(key);

            if (!Equals(cachedItem, default(T)))
            {
                return cachedItem;
            }

            // materialize the query
            cachedItem = getValue();

            if (!Equals(cachedItem, default(T)))
            {
                addToCacheFunction(cachedItem);
            }
        }

        return cachedItem;
    }
}