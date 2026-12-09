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

namespace YAF.Types.Interfaces;

using YAF.Types.EventProxies;

/// <summary>
///     Raises the <see cref="RepositoryEvent{T}"/> of a repository after its table was changed.
/// </summary>
public static class IRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type of the entity.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity
    {
        /// <summary>
        /// Raises the event that entities were deleted.
        /// </summary>
        public void FireDeleted()
        {
            repository.DbEvent.Raise(new RepositoryEvent<T>(RepositoryEventType.Delete));
        }

        /// <summary>
        /// Raises the event that an entity was added.
        /// </summary>
        public void FireNew()
        {
            repository.DbEvent.Raise(new RepositoryEvent<T>(RepositoryEventType.New));
        }

        /// <summary>
        /// Raises the event that entities were updated.
        /// </summary>
        public void FireUpdated()
        {
            repository.DbEvent.Raise(new RepositoryEvent<T>(RepositoryEventType.Update));
        }
    }
}