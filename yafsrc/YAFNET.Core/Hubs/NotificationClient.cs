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

using Microsoft.AspNetCore.SignalR;

using System.Threading.Tasks;

using YAF.Types.Objects;

namespace YAF.Core.Hubs;

/// <summary>
/// Sends the notifications of the <see cref="NotificationHub"/> to the clients from outside the hub (e.g. from an
/// event handler).
/// </summary>
public class NotificationClient
{
    /// <summary>
    /// The context of the notification hub.
    /// </summary>
    private readonly IHubContext<NotificationHub, INotificationClient> notificationHub;

    /// <summary>
    /// Initializes a new instance of the <see cref="NotificationClient"/> class.
    /// </summary>
    /// <param name="hub">The context of the notification hub.</param>
    public NotificationClient(IHubContext<NotificationHub, INotificationClient> hub)
    {
        this.notificationHub = hub;
    }

    /// <summary>
    /// Tells the connections of a user that there is new activity (the page shows the notification icon if
    /// <paramref name="alerts"/> is greater than zero).
    /// </summary>
    /// <param name="userName">Name of the user.</param>
    /// <param name="alerts">The number of new alerts.</param>
    /// <returns>A task that represents the send.</returns>
    public Task SendActivityAsync(string userName, int alerts)
    {
        return this.notificationHub
            .Clients
            .User(userName)
            .NewActivityAsync(alerts);
    }

    /// <summary>
    /// Sends the published post to all connections that can read the forum
    /// (they joined the group of the forum in <see cref="NotificationHub.SubscribeAsync"/>).
    /// </summary>
    /// <param name="info">The ids of the post.</param>
    /// <returns>A task that represents the send.</returns>
    public Task SendPostPublishedAsync(PostPublishedInfo info)
    {
        return this.notificationHub
            .Clients
            .Group(NotificationHub.ForumGroup(info.ForumId))
            .PostPublishedAsync(info);
    }

    /// <summary>
    /// Tells the user that new achievements are unlocked (the page loads and shows them).
    /// </summary>
    /// <param name="userName">The name of the user.</param>
    /// <returns>A task that represents the send.</returns>
    public Task SendAchievementUnlockedAsync(string userName)
    {
        return this.notificationHub
            .Clients
            .User(userName)
            .AchievementUnlockedAsync();
    }
}