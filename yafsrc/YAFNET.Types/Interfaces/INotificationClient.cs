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

namespace YAF.Types.Interfaces;

using System.Threading.Tasks;

using YAF.Types.Objects;

/// <summary>
/// The methods the SignalR notification hub calls on the browser of a user.
/// </summary>
public interface INotificationClient
{
    /// <summary>
    /// Tells the client that there is new activity, the page shows the notification icon when <paramref name="alerts"/> is greater than 0.
    /// </summary>
    /// <param name="alerts">The number of new notifications.</param>
    /// <returns>A task that completes when the message is sent.</returns>
    Task NewActivityAsync(int alerts);

    /// <summary>
    /// A post was published in a forum the client can read (real-time updates of the pages).
    /// </summary>
    /// <param name="info">The ids of the post.</param>
    /// <returns>A task that completes when the message is sent.</returns>
    Task PostPublishedAsync(PostPublishedInfo info);

    /// <summary>
    /// The user has unlocked an achievement (the page loads and shows the dialog).
    /// </summary>
    /// <returns>A task that completes when the message is sent.</returns>
    Task AchievementUnlockedAsync();
}