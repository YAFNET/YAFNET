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

using YAF.Types.Models;

/// <summary>
///     The banned Country repository extensions.
/// </summary>
public static class BannedCountryRepositoryExtensions
{
    /// <summary>
    /// Adds a new country ban or changes an existing one of the current board.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="id">
    /// The id of the ban to change (<see langword="null"/> for a new ban).
    /// </param>
    /// <param name="mask">
    /// The country (code).
    /// </param>
    /// <param name="boardId">
    /// The board Id of a new ban (default: the current board).
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the ban was saved; <see langword="false"/> if another ban of the board has the same country.
    /// </returns>
    public static bool Save(
        this IRepository<BannedCountry> repository,
        int? id,
        string mask,
        int? boardId = null)
    {
        // a country can only be banned once (also when an entry is changed)
        if (repository.Exists(b => b.BoardID == repository.BoardID && b.Country == mask && b.ID != (id ?? 0)))
        {
            return false;
        }

        if (id.HasValue)
        {
            repository.UpdateOnly(
                () => new BannedCountry { Country = mask },
                b => b.ID == id.Value && b.BoardID == repository.BoardID);

            // UpdateOnly raises no event, the cached list of the banned countries must be refreshed
            repository.FireUpdated();

            return true;
        }

        repository.Insert(
            new BannedCountry
            {
                    BoardID = boardId ?? repository.BoardID,
                    Country = mask
                });

        return true;
    }
}