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

using Microsoft.Extensions.Logging;

using YAF.Core.Model;
using YAF.Core.WebPush;
using YAF.Types.Objects;

namespace YAF.Core.Services;

using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Web;

using YAF.Core.Helpers;

using YAF.Types.Models;

/// <summary>
/// Sends the browser push notifications (Web Push) of new topics and replies to the devices of the users.
/// </summary>
/// <param name="boardContext">Gets the current board context.</param>
/// <param name="localization">Gets the texts in the language of the current user.</param>
/// <param name="userDisplayName">The user display name.</param>
/// <param name="badWordReplace">The bad word replace.</param>
/// <param name="boardSettings">Gets the current settings of the board (they change when an administrator saves them).</param>
/// <param name="vapidConfiguration">The vapid configuration.</param>
/// <param name="httpClientFactory">The http client factory.</param>
/// <param name="logger">The logger.</param>
/// <param name="deviceSubscriptionRepository">The device subscription repository.</param>
/// <param name="activityRepository">The activity repository.</param>
/// <param name="timeProvider">The clock.</param>
public class SendPushNotification(
    Func<BoardContext> boardContext,
    Func<ILocalization> localization,
    IUserDisplayName userDisplayName,
    IBadWordReplace badWordReplace,
    Func<BoardSettings> boardSettings,
    VapidConfiguration vapidConfiguration,
    IHttpClientFactory httpClientFactory,
    ILogger<SendPushNotification> logger,
    IRepository<DeviceSubscription> deviceSubscriptionRepository,
    IRepository<Activity> activityRepository,
    TimeProvider timeProvider) : ISendPushNotification
{
    /// <summary>
    /// The options of the notification payload (as before with Newtonsoft.Json: indented, texts not escaped,
    /// an escaped text would need more of the few kilobytes a push message can have).
    /// </summary>
    private static readonly JsonSerializerOptions PayloadJsonOptions = new()
    {
        WriteIndented = true,
        Encoder = MinimalJsonEncoder.Instance
    };

    /// <summary>
    /// Sends the push notification of a new topic or reply to all devices of a user (with the number of unread
    /// watch notifications).
    /// </summary>
    /// <param name="user">The user who gets the notification.</param>
    /// <param name="message">The new message.</param>
    /// <param name="newTopic">Whether the message starts a new topic.</param>
    /// <param name="subject">The subject of the notification.</param>
    /// <param name="topicLink">The link of the topic.</param>
    /// <param name="languageFile">The language file of the user.</param>
    public async Task SendTopicPushNotificationAsync(User user, Message message, bool newTopic, string subject, string topicLink, string languageFile)
    {
        // Get the user's push subscription(s)
        var boardId = boardContext().PageBoardID;

        var subscriptions = await deviceSubscriptionRepository
            .GetAsync(d => d.BoardID == boardId && d.UserID == user.ID);

        var unreadWatchTopics = activityRepository.GetUnreadWatchTopics(user.ID);

        if (subscriptions.NullOrEmpty())
        {
            return;
        }

        var notification = this.GetTopicNotification(message, newTopic, subject, topicLink, languageFile);

        notification.UnreadCount = unreadWatchTopics;

        foreach (var deviceSubscription in subscriptions)
        {
            await this.SendPushNotificationAsync(deviceSubscription, notification);
        }
    }

    /// <summary>
    /// Gets the notification of a new topic or post, in the language of the user (not of the poster).
    /// </summary>
    /// <param name="message">The message (with its topic).</param>
    /// <param name="newTopic">If it is a new topic.</param>
    /// <param name="subject">The subject.</param>
    /// <param name="topicLink">The topic link.</param>
    /// <param name="languageFile">The language file of the user.</param>
    /// <returns>The notification.</returns>
    public PushNotification GetTopicNotification(Message message, bool newTopic, string subject, string topicLink, string languageFile)
    {
        var icon = newTopic
            ? "data:image/svg+xml,<svg style=\"fill:white\" xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 640 640\"><!--!Font Awesome Free by @fontawesome - https://fontawesome.com License - https://fontawesome.com/license/free Copyright 2025 Fonticons, Inc.--><path d=\"M416 208C416 305.2 330 384 224 384C197.3 384 171.9 379 148.8 370L67.2 413.2C57.9 418.1 46.5 416.4 39 409C31.5 401.6 29.8 390.1 34.8 380.8L70.4 313.6C46.3 284.2 32 247.6 32 208C32 110.8 118 32 224 32C330 32 416 110.8 416 208zM416 576C321.9 576 243.6 513.9 227.2 432C347.2 430.5 451.5 345.1 463 229.3C546.3 248.5 608 317.6 608 400C608 439.6 593.7 476.2 569.6 505.6L605.2 572.8C610.1 582.1 608.4 593.5 601 601C593.6 608.5 582.1 610.2 572.8 605.2L491.2 562C468.1 571 442.7 576 416 576z\"/></svg>"
            : "data:image/svg+xml,<svg style=\"fill:white\" xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 640 640\"><!--!Font Awesome Free by @fontawesome - https://fontawesome.com License - https://fontawesome.com/license/free Copyright 2025 Fonticons, Inc.--><path d=\"M576 304C576 436.5 461.4 544 320 544C282.9 544 247.7 536.6 215.9 523.3L97.5 574.1C88.1 578.1 77.3 575.8 70.4 568.3C63.5 560.8 62 549.8 66.8 540.8L115.6 448.6C83.2 408.3 64 358.3 64 304C64 171.5 178.6 64 320 64C461.4 64 576 171.5 576 304z\"/></svg>";

        return new PushNotification
               {
                   Title = subject,
                   Body = this.GetTopicNotificationText(message, newTopic, languageFile),
                   Image = "/assets/apple-splash-1136-640.webp",
                   Icon = icon,
                   Badge = icon,
                   Actions = new PushNotificationAction
                             {
                                 Url = topicLink,
                                 Action = localization().GetText("MESSAGEHISTORY", "TOMESSAGE", languageFile),
                                 Close = localization().GetText("POSTS", "CLOSE_TEXT", languageFile)
                             }
               };
    }

    /// <summary>
    /// Gets the text of the notification of a new topic or post.
    /// </summary>
    /// <param name="message">The message (with its topic).</param>
    /// <param name="newTopic">If it is a new topic.</param>
    /// <param name="languageFile">The language file of the user.</param>
    /// <returns>The text.</returns>
    public string GetTopicNotificationText(Message message, bool newTopic, string languageFile)
    {
        var postedUserName = userDisplayName.GetNameById(message.UserID);

        // the notification is text: the topic name is stored html encoded (like in the mail, with the bad words replaced)
        var topicName = HttpUtility.HtmlDecode(badWordReplace.Replace(message.Topic.TopicName));

        return string.Format(
            localization().GetText("ACCOUNT", newTopic ? "WATCH_FORUM_MSG" : "WATCH_TOPIC_MSG", languageFile),
            postedUserName,
            topicName);
    }

    /// <summary>
    /// Sends the push notification to the device.
    /// </summary>
    /// <param name="deviceSubscription">The device subscription.</param>
    /// <param name="notification">The notification.</param>
    private async Task SendPushNotificationAsync(DeviceSubscription deviceSubscription, PushNotification notification)
    {
        // subscriptions stored before the endpoint was checked, the forum must not send requests to any address
        if (!PushEndpointHelper.IsAllowedEndpoint(deviceSubscription.EndPoint))
        {
            await this.DeleteSubscriptionAsync(deviceSubscription);
            return;
        }

        var payload = JsonSerializer.Serialize(notification, PayloadJsonOptions);

        try
        {
            using var request = WebPushRequest.Create(
                deviceSubscription,
                payload,
                vapidConfiguration,
                $"mailto:{boardSettings().ForumEmail}",
                timeProvider.GetUtcNow());

            using var client = httpClientFactory.CreateClient();
            using var response = await client.SendAsync(request);

            if (response.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                // the subscription expired or the user revoked it in the browser
                await this.DeleteSubscriptionAsync(deviceSubscription);
                return;
            }

            if (!response.IsSuccessStatusCode)
            {
                // the push services explain the error in the response (e.g. wrong VAPID keys)
                var reason = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    $"The push service {request.RequestUri?.Host} refused the notification: {(int)response.StatusCode} {response.ReasonPhrase} {reason.Truncate(500)}",
                    null,
                    response.StatusCode);
            }
        }
        catch (InvalidPushSubscriptionException)
        {
            // the keys of the browser are no valid keys, no notification can ever be encrypted for this subscription
            await this.DeleteSubscriptionAsync(deviceSubscription);
        }
        catch (Exception x)
        {
            logger.Log(null, this, x, EventLogTypes.Information);
        }
    }

    /// <summary>
    /// Deletes a push subscription that can not be used anymore.
    /// </summary>
    /// <param name="deviceSubscription">The device subscription.</param>
    private Task DeleteSubscriptionAsync(DeviceSubscription deviceSubscription)
    {
        return deviceSubscriptionRepository.DeleteAsync(
            d => d.UserID == deviceSubscription.UserID && d.BoardID == deviceSubscription.BoardID
                                                       && d.Device == deviceSubscription.Device);
    }
}