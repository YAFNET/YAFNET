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

namespace YAF.Types.Interfaces.Data;

using YAF.Types.Interfaces.Events;

/// <summary>
/// The repository of an entity (a table). The queries are extension methods of this interface.
/// </summary>
/// <typeparam name="T">
/// The type of the entity.
/// </typeparam>
#pragma warning disable S2326
public interface IRepository<T> : IEntity, IHaveBoardID
{
    /// <summary>
    /// Gets the database access.
    /// </summary>
    IDbAccess DbAccess { get; }

    /// <summary>
    ///     Gets the event raiser for the repository events (e.g. to clear caches after a change).
    /// </summary>
    IRaiseEvent DbEvent { get; }

    /// <summary>
    ///     Gets the asynchronous event raiser.
    /// </summary>
    IRaiseEventAsync DbAsyncEvent { get; }

    /// <summary>
    /// Gets the repository of another entity with the same database access, event raisers and board id. The queries
    /// that need other tables use it instead of the services of the current request.
    /// </summary>
    /// <typeparam name="TOther">
    /// The type of the other entity.
    /// </typeparam>
    /// <returns>
    /// The repository.
    /// </returns>
    IRepository<TOther> GetRepository<TOther>()
        where TOther : IEntity;
}
#pragma warning restore S2326