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

namespace YAF.Core.WebPush;

using System;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;

using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// Creates the requests that send a notification to the push service of a browser (RFC 8030).
/// </summary>
public static class WebPushRequest
{
    /// <summary>
    /// How long the push service keeps the message for a device that is offline.
    /// </summary>
    private readonly static TimeSpan TimeToLive = TimeSpan.FromDays(28);

    /// <summary>
    /// Creates the request with the encrypted payload.
    /// </summary>
    /// <param name="subscription">The subscription of the device.</param>
    /// <param name="payload">The payload, the service worker of the forum reads it.</param>
    /// <param name="keys">The VAPID keys of the forum.</param>
    /// <param name="subject">The contact of the forum (a mailto: or https: address).</param>
    /// <param name="now">The current time.</param>
    /// <returns>The request.</returns>
    /// <exception cref="InvalidPushSubscriptionException">The keys of the subscription are not valid.</exception>
    /// <exception cref="ArgumentException">The VAPID keys are not valid or the payload is too long.</exception>
    public static HttpRequestMessage Create(
        DeviceSubscription subscription,
        string payload,
        VapidConfiguration keys,
        string subject,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        ArgumentNullException.ThrowIfNull(payload);

        var endpoint = new Uri(subscription.EndPoint);
        var authorization = VapidHelper.CreateAuthorization(keys, endpoint, subject, now);

        var content = new ByteArrayContent(Encrypt(subscription, payload));
        content.Headers.ContentType = new MediaTypeHeaderValue(MediaTypeNames.Application.Octet);
        content.Headers.ContentEncoding.Add("aes128gcm");

        var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = content };
        request.Headers.Authorization = authorization;
        request.Headers.Add("TTL", ((long)TimeToLive.TotalSeconds).ToString(CultureInfo.InvariantCulture));

        return request;
    }

    private static byte[] Encrypt(DeviceSubscription subscription, string payload)
    {
        try
        {
            return WebPushEncryption.Encrypt(
                P256KeyHelper.Decode(subscription.P256dh),
                P256KeyHelper.Decode(subscription.Auth),
                Encoding.UTF8.GetBytes(payload));
        }
        catch (FormatException x)
        {
            throw new InvalidPushSubscriptionException("The keys of the push subscription are not valid.", x);
        }
    }
}
