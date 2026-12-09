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

namespace YAF.Types.EventProxies;

using System.Runtime.Caching;

using YAF.Types.Interfaces.Events;

/// <summary>
/// An item was removed from the cache (removed, expired or evicted).
/// </summary>
public class CacheItemRemovedEvent : IAmEvent
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CacheItemRemovedEvent"/> class.
    /// </summary>
    /// <param name="arguments">
    /// The arguments of the removed callback of the cache.
    /// </param>
    public CacheItemRemovedEvent(CacheEntryRemovedArguments arguments)
    {
        this.Key = arguments.CacheItem.Key;
        this.Value = arguments.CacheItem.Value;
        this.Reason = arguments.RemovedReason;
    }

    /// <summary>
    /// Gets or sets the key of the removed item.
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// Gets or sets the reason why the item was removed.
    /// </summary>
    public CacheEntryRemovedReason Reason { get; set; }

    /// <summary>
    /// Gets or sets the value of the removed item.
    /// </summary>
    public object Value { get; set; }
}