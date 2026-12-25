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

namespace YAF.Core.Events;

using System;

using Microsoft.AspNetCore.Http;

using YAF.Core.Helpers;
using YAF.Types.Attributes;
using YAF.Types.Models;

/// <summary>
/// Removes the push subscription of the browser for the user who logs out, otherwise the browser
/// gets the notifications of that user also when another user is logged in.
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="httpContextAccessor">The http context accessor.</param>
/// <param name="deviceSubscriptionRepository">The device subscription repository.</param>
[ExportService(ServiceLifetimeScope.OwnedByContainer)]
public class RemoveDeviceSubscriptionOnLogout(
    BoardContext boardContext,
    IHttpContextAccessor httpContextAccessor,
    IRepository<DeviceSubscription> deviceSubscriptionRepository) : IHandleEvent<UserLogoutEvent>
{
    /// <summary>
    ///     Gets the order in which the handler runs (handlers with lower values run first).
    /// </summary>
    public int Order => 10000;

    /// <summary>
    /// Deletes the push subscription of the user for the device of the current request (found by its user agent).
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(UserLogoutEvent @event)
    {
        var request = httpContextAccessor.HttpContext?.Request;

        if (request is null)
        {
            return;
        }

        // the device is stored from the encoded user agent, see SubscriptionController
        var device = PushEndpointHelper.GetDevice(PushEndpointHelper.EncodeUserAgent(request.Headers.UserAgent.ToString()));
        var boardId = boardContext.PageBoardID;

        deviceSubscriptionRepository.Delete(
            x => x.UserID == @event.UserId && x.BoardID == boardId && x.Device == device);
    }
}
