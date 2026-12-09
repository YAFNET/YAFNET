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

using System.Threading.Tasks;

namespace YAF.Types.Interfaces.Events;

/// <summary>
/// Handles an async event. The classes are registered in the dependency injection container and called by <see cref="IRaiseEventAsync"/>.
/// </summary>
/// <typeparam name="TEvent">
/// The event class that is handled.
/// </typeparam>
public interface IHandleEventAsync<in TEvent>
    where TEvent : IAmEventAsync
{
    /// <summary>
    ///     Gets the order in which the handlers of an event are called (lowest first).
    /// </summary>
    int Order { get; }

    /// <summary>
    /// Handles the event.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    /// <returns>A task that completes when the event is handled.</returns>
    Task HandleAsync(TEvent @event);
}