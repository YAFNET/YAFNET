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

namespace YAF.Core.Events;

using System;
using System.Collections.Generic;

using Microsoft.Extensions.Logging;

/// <summary>
/// Raises events: calls all <see cref="IHandleEvent{T}"/> and <see cref="IFireEvent{T}"/> handlers of the event
/// that are registered in the service locator, ordered by their <c>Order</c>.
/// </summary>
public class ServiceLocatorEventRaiser : IRaiseEvent
{
    /// <summary>
    ///     The service locator.
    /// </summary>
    private readonly IServiceLocator _serviceLocator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceLocatorEventRaiser"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service Locator.
    /// </param>
    /// <param name="logger">
    /// The logger.
    /// </param>
    public ServiceLocatorEventRaiser(IServiceLocator serviceLocator, ILogger<ServiceLocatorEventRaiser> logger)
    {
        this.Logger = logger;
        this._serviceLocator = serviceLocator;
    }

    /// <summary>
    ///     Gets or sets the logger.
    /// </summary>
    public ILogger Logger { get; set; }

    /// <summary>
    /// Raises the event: calls the handlers one after the other, an exception of a handler stops the others.
    /// </summary>
    /// <param name="eventObject">
    ///     The event object.
    /// </param>
    /// <typeparam name="T">
    /// The type of the event.
    /// </typeparam>
    public void Raise<T>(T eventObject) where T : IAmEvent
    {
        foreach (var x in this.GetAggregatedAndOrderedEventHandlers<T>())
        {
            x.Handle(eventObject);
        }
    }

    /// <summary>
    /// Raises the event and isolates the handlers: an exception of a handler is logged and the next handler is called.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the event.
    /// </typeparam>
    /// <param name="eventObject">
    /// The event object.
    /// </param>
    /// <param name="logExceptionAction">
    /// Called with the name of the handler type and the exception; if <see langword="null"/>, the exception is written to the logger.
    /// </param>
    public void RaiseIsolated<T>(T eventObject, Action<string, Exception> logExceptionAction)
        where T : IAmEvent
    {
        this.GetAggregatedAndOrderedEventHandlers<T>().ForEach(
            theHandler =>
            {

                try
                {
                    theHandler.Handle(eventObject);
                }
                catch (Exception ex)
                {
                    if (logExceptionAction != null)
                    {
                        logExceptionAction(theHandler.GetType().Name, ex);
                    }
                    else
                    {
                        this.Logger.Error(ex, $"Exception Raising Event to Handler: {theHandler.GetType().Name}");
                    }
                }
            });
    }

    /// <summary>
    ///     Gets the handlers of the event (the event handlers and the fire event converters), ordered by their <c>Order</c>.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the event.
    /// </typeparam>
    /// <returns>
    ///     The ordered handlers.
    /// </returns>
    private IList<IHandleEvent<T>> GetAggregatedAndOrderedEventHandlers<T>() where T : IAmEvent
    {
        return [.. this._serviceLocator.Get<IEnumerable<IHandleEvent<T>>>()
            .Concat(this._serviceLocator.Get<IEnumerable<IFireEvent<T>>>())
            .OrderBy(x => x.Order)];
    }
}