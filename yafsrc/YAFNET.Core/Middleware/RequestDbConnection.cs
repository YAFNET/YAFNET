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

namespace YAF.Core.Middleware;

using System;
using System.Threading.Tasks;

using YAF.Core.Data;

/// <summary>
/// Runs the commands of a request on one database connection (<see cref="DbConnectionScope"/>). Not for the
/// connections of the hubs (they last as long as the page is open) and the install wizard (it changes the database).
/// </summary>
/// <param name="next">The next middleware.</param>
public class RequestDbConnection(RequestDelegate next)
{
    /// <summary>
    /// The paths whose requests open a connection for each command.
    /// </summary>
    private static readonly string[] ExcludedSegments = ["NotificationHub", "ChatHub", "Install"];

    /// <summary>
    /// Runs the request in a connection scope.
    /// </summary>
    /// <param name="context">The http context.</param>
    /// <returns>The task.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (!UsesOneConnection(context))
        {
            await next(context);
            return;
        }

        using var scope = DbConnectionScope.Begin();

        await next(context);
    }

    /// <summary>
    /// Checks if the commands of a request use one connection.
    /// </summary>
    /// <param name="context">The http context.</param>
    /// <returns>Whether the request uses one connection.</returns>
    public static bool UsesOneConnection(HttpContext context)
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            return false;
        }

        var segments = context.Request.Path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];

        return !segments.Any(segment => ExcludedSegments.Contains(segment, StringComparer.OrdinalIgnoreCase));
    }
}
