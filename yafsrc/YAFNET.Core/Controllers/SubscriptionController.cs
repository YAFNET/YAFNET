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

using YAF.Core.Model;
using YAF.Types.Attributes;

namespace YAF.Core.Controllers;

using System.Threading.Tasks;

using Microsoft.AspNetCore.OutputCaching;

using YAF.Core.BasePages;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The Push Notification Subscription controller.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class SubscriptionController : ForumBaseController
{
    /// <summary>
    /// Subscribes the device of the current user to the push notifications, or updates the existing subscription
    /// of the device (the device is taken from the user agent).
    /// </summary>
    /// <param name="deviceSubscription">The push subscription of the browser (endpoint and keys).</param>
    /// <returns>OK, or bad request when push notifications are off, the user is a guest or the subscription is invalid or has an endpoint that is not allowed.</returns>
    [ValidateAntiForgeryToken]
    [OutputCache]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpPost("SubscribeDevice")]
    public async Task<IActionResult> SubscribeDevice([FromBody] DeviceSubscription deviceSubscription)
    {
        // guests get no notifications, the forum sends a request to the endpoint for every notification
        if (!this.Get<VapidConfiguration>().IsPwaEnabled() || this.PageBoardContext.IsGuest
            || deviceSubscription is null || !PushEndpointHelper.IsAllowedEndpoint(deviceSubscription.EndPoint)
            || deviceSubscription.P256dh.IsNotSet() || deviceSubscription.Auth.IsNotSet())
        {
            return this.BadRequest();
        }

        var userAgent = PushEndpointHelper.EncodeUserAgent(this.HttpContext.Request.Headers.UserAgent.ToString());

        var device = PushEndpointHelper.GetDevice(userAgent);

        deviceSubscription.Device = device;
        deviceSubscription.UserAgent = userAgent;

        await this.GetRepository<DeviceSubscription>().AddSubscriptionAsync(deviceSubscription);

        return this.Ok();
    }

    /// <summary>
    /// Unsubscribes the device of the current user from the push notifications. The device is taken from the user agent.
    /// </summary>
    /// <param name="deviceSubscription">The push subscription of the browser (not used).</param>
    /// <returns>OK, or bad request when push notifications are off.</returns>
    [ValidateAntiForgeryToken]
    [OutputCache]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [HttpPost("UnSubscribeDevice")]
    public async Task<IActionResult> UnSubscribeDevice([FromBody] DeviceSubscription deviceSubscription)
    {
        if (!this.Get<VapidConfiguration>().IsPwaEnabled())
        {
            return this.BadRequest();
        }

        var device = PushEndpointHelper.GetDevice(
            PushEndpointHelper.EncodeUserAgent(this.HttpContext.Request.Headers.UserAgent.ToString()));

        await this.GetRepository<DeviceSubscription>().DeleteSubscriptionAsync(device);

        return this.Ok();
    }
}