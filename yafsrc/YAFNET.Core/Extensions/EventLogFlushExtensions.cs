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

namespace YAF.Core.Extensions;

using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Types.Interfaces;

/// <summary>
/// Extensions to wait for the event log entries that are written in the background.
/// </summary>
public static class EventLogFlushExtensions
{
    /// <summary>
    /// Waits until the event log entries that are queued are written (they are written in the background), e.g.
    /// before a page lists the entries: an entry that was just written is listed too.
    /// </summary>
    /// <param name="services">The services of the application (the logger providers).</param>
    /// <param name="timeout">The longest time to wait, one second by default.</param>
    /// <returns><see langword="true"/> if all entries are written (also without the event log of the forum).</returns>
    public static bool FlushEventLog(this IServiceProvider services, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        return FlushEventLog(services.GetServices<ILoggerProvider>(), timeout);
    }

    /// <summary>
    /// Waits until the event log entries that are queued are written (they are written in the background), e.g.
    /// before a page lists the entries: an entry that was just written is listed too.
    /// </summary>
    /// <param name="serviceLocator">The services of the forum (the logger providers).</param>
    /// <param name="timeout">The longest time to wait, one second by default.</param>
    /// <returns><see langword="true"/> if all entries are written (also without the event log of the forum).</returns>
    public static bool FlushEventLog(this IServiceLocator serviceLocator, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(serviceLocator);

        return FlushEventLog(serviceLocator.Get<IEnumerable<ILoggerProvider>>(), timeout);
    }

    /// <summary>
    /// Waits until the queued entries of the event log providers are written.
    /// </summary>
    /// <param name="providers">The logger providers.</param>
    /// <param name="timeout">The longest time to wait, one second by default.</param>
    /// <returns><see langword="true"/> if all entries are written.</returns>
    private static bool FlushEventLog(IEnumerable<ILoggerProvider> providers, TimeSpan? timeout)
    {
        return providers.OfType<DbLoggerProvider>()
            .Select(provider => provider.Writer.Flush(timeout ?? TimeSpan.FromSeconds(1)))
            .ToList()
            .TrueForAll(written => written);
    }
}
