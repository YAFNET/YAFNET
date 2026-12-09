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

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using YAF.Core.Hubs;

namespace YAF.Core.Extensions;

/// <summary>
/// Extensions for the <see cref="IEndpointRouteBuilder"/>.
/// </summary>
public static class IEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps the SignalR hubs of the forum: the notification hub (<c>/NotificationHub</c>) and the chat hub
    /// (<c>/ChatHub</c>).
    /// </summary>
    /// <param name="endpoints">The endpoints.</param>
    public static void MapYafHubs(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHub<NotificationHub>("/NotificationHub");
        endpoints.MapHub<ChatHub>("/ChatHub");
    }
}