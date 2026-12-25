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

using Microsoft.Extensions.Caching.Memory;

/// <summary>
/// The memory of the forum caches (the data cache and the board settings), one instance per application. It is not
/// the <see cref="IMemoryCache"/> of the application: a size limit there would reject the entries of the forum, and
/// clearing the forum cache must not touch entries of others.
/// </summary>
public class ForumMemoryCache : MemoryCache
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ForumMemoryCache"/> class.
    /// </summary>
    public ForumMemoryCache()
        : base(new MemoryCacheOptions())
    {
    }
}
