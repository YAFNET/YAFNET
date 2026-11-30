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

namespace YAF.Core.Helpers;

using System;
using System.Collections.Concurrent;

using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Decides whether a request belongs to the forum, for a forum inside of a host application
/// (see <c>UseYafCoreForArea</c>): the forum middlewares then only run for the forum requests.
/// </summary>
/// <remarks>
/// The forum pages are below the area (<c>/Forums</c>), but the API controllers, hubs and PWA endpoints of the forum
/// use root routes (<c>/api/...</c>, <c>/Posts</c>, <c>/NotificationHub</c>, ...). Instead of a list of paths the
/// endpoint of the request is checked: a controller, page or hub of the forum is a forum request.
/// </remarks>
public static class YafRequestMatcher
{
    /// <summary>
    /// The endpoints that are checked already.
    /// </summary>
    private static readonly ConcurrentDictionary<Endpoint, bool> Endpoints = new();

    /// <summary>
    /// Returns true if the path is below the forum area (usable before the routing).
    /// </summary>
    /// <param name="path">The request path.</param>
    /// <param name="area">The forum area, without an area there is no forum path.</param>
    /// <returns>True if the path is below the area.</returns>
    public static bool IsForumPath(PathString path, string area)
    {
        return area.IsSet() && path.StartsWithSegments($"/{area}", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Returns true if the request is handled by the forum: its path is below the forum area, or its endpoint is a
    /// controller, page or hub of the forum (needs the routing).
    /// </summary>
    /// <param name="context">The http context.</param>
    /// <param name="area">The forum area.</param>
    /// <returns>True if it is a forum request.</returns>
    public static bool IsYafRequest(HttpContext context, string area)
    {
        if (IsForumPath(context.Request.Path, area))
        {
            return true;
        }

        var endpoint = context.GetEndpoint();

        return endpoint is not null && Endpoints.GetOrAdd(endpoint, e => IsYafEndpoint(e, area));
    }

    /// <summary>
    /// Returns true if the endpoint is a controller, page or hub of the forum.
    /// </summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="area">The forum area.</param>
    /// <returns>True if it is an endpoint of the forum.</returns>
    private static bool IsYafEndpoint(Endpoint endpoint, string area)
    {
        if (endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is { } action)
        {
            return IsYafType(action.ControllerTypeInfo);
        }

        if (endpoint.Metadata.GetMetadata<CompiledPageActionDescriptor>() is { } compiledPage)
        {
            return IsYafType(compiledPage.HandlerTypeInfo) || IsForumArea(compiledPage.AreaName, area);
        }

        if (endpoint.Metadata.GetMetadata<PageActionDescriptor>() is { } page)
        {
            return IsForumArea(page.AreaName, area);
        }

        return endpoint.Metadata.GetMetadata<HubMetadata>() is { } hub && IsYafType(hub.HubType);
    }

    /// <summary>
    /// Returns true if the type is (or derives from) a type of the forum, or uses the forum services.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>True if it is a type of the forum.</returns>
    private static bool IsYafType(Type type)
    {
        if (typeof(IHaveServiceLocator).IsAssignableFrom(type))
        {
            return true;
        }

        for (var current = type; current != null; current = current.BaseType)
        {
            if (current.Assembly == typeof(YafRequestMatcher).Assembly)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns true if the page area is the forum area.
    /// </summary>
    /// <param name="pageArea">The area of the page.</param>
    /// <param name="area">The forum area.</param>
    /// <returns>True if it is the forum area.</returns>
    private static bool IsForumArea(string pageArea, string area)
    {
        return area.IsSet() && string.Equals(pageArea, area, StringComparison.OrdinalIgnoreCase);
    }
}
