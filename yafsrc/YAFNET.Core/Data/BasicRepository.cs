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

namespace YAF.Core.Data;

/// <summary>
/// The repository of a table: holds the database access, the board id and the event raisers; the queries are the
/// extension methods of <see cref="IRepository{T}"/>.
/// </summary>
/// <typeparam name="T">
/// The entity (table) type.
/// </typeparam>
public class BasicRepository<T> : IRepository<T>
    where T : IEntity
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BasicRepository{T}"/> class.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="raiseEvent">The event raiser.</param>
    /// <param name="raiseAsyncEvent">The asynchronous event raiser.</param>
    /// <param name="haveBoardId">The source of the current board id.</param>
    public BasicRepository(
        IDbAccess dbAccess,
        IRaiseEvent raiseEvent,
        IRaiseEventAsync raiseAsyncEvent,
        IHaveBoardID haveBoardId)
    {
        this.DbAccess = dbAccess;
        this.DbEvent = raiseEvent;
        this.DbAsyncEvent = raiseAsyncEvent;
        this.BoardID = haveBoardId.BoardID;
    }

    /// <summary>
    ///     Gets or sets the board id.
    /// </summary>
    public int BoardID { get; set; }

    /// <summary>
    /// Gets the database access.
    /// </summary>
    public IDbAccess DbAccess { get; }

    /// <summary>
    ///     Gets the event raiser that raises the repository events (new, update, delete).
    /// </summary>
    public IRaiseEvent DbEvent { get; }

    /// <summary>
    /// Gets the asynchronous event raiser.
    /// </summary>
    /// <value>The asynchronous event raiser.</value>
    public IRaiseEventAsync DbAsyncEvent { get; }

    /// <summary>
    /// Gets the repository of another entity with the same database access, event raisers and board id.
    /// </summary>
    /// <typeparam name="TOther">The type of the other entity.</typeparam>
    /// <returns>The repository.</returns>
    public IRepository<TOther> GetRepository<TOther>()
        where TOther : IEntity
    {
        return new BasicRepository<TOther>(this.DbAccess, this.DbEvent, this.DbAsyncEvent, this);
    }
}