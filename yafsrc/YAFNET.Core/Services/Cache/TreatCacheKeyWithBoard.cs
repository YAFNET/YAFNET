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

namespace YAF.Core.Services.Cache;

/// <summary>
/// Makes the cache keys board specific: the id of the current board is added to the key.
/// </summary>
public class TreatCacheKeyWithBoard : ITreatCacheKey
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TreatCacheKeyWithBoard"/> class.
    /// </summary>
    /// <param name="haveBoardId">
    /// The provider of the id of the current board.
    /// </param>
    public TreatCacheKeyWithBoard(IHaveBoardID haveBoardId)
    {
        this.HaveBoardId = haveBoardId;
    }

    /// <summary>
    /// Gets or sets the provider of the id of the current board.
    /// </summary>
    public IHaveBoardID HaveBoardId { get; set; }

    /// <summary>
    /// Adds the id of the current board to a cache key.
    /// </summary>
    /// <param name="key">
    /// The key.
    /// </param>
    /// <returns>
    /// The key with the board id (<c>key$boardId</c>).
    /// </returns>
    public string Treat(string key)
    {
        return $"{key}${this.HaveBoardId.BoardID}";
    }
}