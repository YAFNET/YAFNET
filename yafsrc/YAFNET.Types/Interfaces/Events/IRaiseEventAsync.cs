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
/// Raises async events: calls all <see cref="IHandleEventAsync{TEvent}"/> and <see cref="IFireEventAsync{T}"/> of the event in their order.
/// </summary>
public interface IRaiseEventAsync
{
    /// <summary>
    /// Raises the event, the handlers are awaited one after the other. An exception of a handler stops the other handlers and is thrown.
    /// </summary>
    /// <param name="eventObject">
    ///     The event object.
    /// </param>
    /// <typeparam name="T">
    /// The type of the event.
    /// </typeparam>
    /// <returns>A task that completes when all handlers are done.</returns>
    Task RaiseAsync<T>(T eventObject) where T : IAmEventAsync;

    /// <summary>
    /// Raises the event, an exception of a handler is caught and logged, the other handlers are still called.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the event.
    /// </typeparam>
    /// <param name="eventObject">
    /// The event object.
    /// </param>
    /// <param name="logExceptionAction">
    /// Called with the name of the handler class and the exception, or <c>null</c> to log the exception with the logger.
    /// </param>
    /// <returns>A task that completes when all handlers are done.</returns>
    Task RaiseIsolatedAsync<T>(T eventObject, Action<string, Exception> logExceptionAction) where T : IAmEventAsync;
}