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

using YAF.Types.Interfaces.Events;

/// <summary>
///     The kind of change of a <see cref="RepositoryEvent{T}"/>.
/// </summary>
public enum RepositoryEventType
{
    /// <summary>
    ///     An entity was added.
    /// </summary>
    New,

    /// <summary>
    ///     An entity was updated.
    /// </summary>
    Update,

    /// <summary>
    ///     An entity was deleted.
    /// </summary>
    Delete
}

/// <summary>
/// Raised by a repository when entities of <typeparamref name="T"/> were added, updated or deleted
/// (e.g. to clear cached data of that type).
/// </summary>
/// <typeparam name="T">
/// The type of the entity that was changed.
/// </typeparam>
#pragma warning disable S2326
public class RepositoryEvent<T> : IAmEvent
    where T : class, IEntity
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RepositoryEvent{T}"/> class.
    /// </summary>
    /// <param name="repositoryEventType">
    /// The repository event type.
    /// </param>
    public RepositoryEvent(RepositoryEventType repositoryEventType)
    {
        this.RepositoryEventType = repositoryEventType;
    }

    /// <summary>
    ///     Gets or sets the repository event type.
    /// </summary>
    public RepositoryEventType RepositoryEventType { get; set; }
}
#pragma warning restore S2326