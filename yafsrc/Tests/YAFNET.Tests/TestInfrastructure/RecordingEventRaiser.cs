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

namespace YAF.Tests.TestInfrastructure;

using System.Threading.Tasks;

using YAF.Types.Interfaces.Events;

/// <summary>
/// An <see cref="IRaiseEvent"/> / <see cref="IRaiseEventAsync"/> that runs only the handlers of <see cref="Handler"/> and
/// records every raised event, so tests can assert e.g. cache invalidation events.
/// </summary>
public class RecordingEventRaiser : IRaiseEvent, IRaiseEventAsync
{
    private readonly List<object> events = [];

    /// <summary>
    /// Gets all raised events, in order.
    /// </summary>
    public IReadOnlyList<object> Events => this.events;

    /// <summary>
    /// Gets or sets an action that runs for every raised event (e.g. to change data while the code under test runs).
    /// </summary>
    public Action<object> OnRaise { get; set; }

    /// <summary>
    /// Gets or sets an action that runs the handlers of the events that need them (see <see cref="TestBoardContext"/>).
    /// </summary>
    public Action<object> Handler { get; set; }

    /// <summary>
    /// Gets the raised events of the given type.
    /// </summary>
    public IEnumerable<T> OfType<T>()
    {
        return this.events.OfType<T>();
    }

    public void Raise<T>(T eventObject)
        where T : IAmEvent
    {
        this.events.Add(eventObject);
        this.Handler?.Invoke(eventObject);
        this.OnRaise?.Invoke(eventObject);
    }

    public void RaiseIsolated<T>(T eventObject, Action<string, Exception> logExceptionAction)
        where T : IAmEvent
    {
        this.events.Add(eventObject);
        this.Handler?.Invoke(eventObject);
        this.OnRaise?.Invoke(eventObject);
    }

    public Task RaiseAsync<T>(T eventObject)
        where T : IAmEventAsync
    {
        this.events.Add(eventObject);
        this.Handler?.Invoke(eventObject);
        this.OnRaise?.Invoke(eventObject);
        return Task.CompletedTask;
    }

    public Task RaiseIsolatedAsync<T>(T eventObject, Action<string, Exception> logExceptionAction)
        where T : IAmEventAsync
    {
        this.events.Add(eventObject);
        this.Handler?.Invoke(eventObject);
        this.OnRaise?.Invoke(eventObject);
        return Task.CompletedTask;
    }
}
