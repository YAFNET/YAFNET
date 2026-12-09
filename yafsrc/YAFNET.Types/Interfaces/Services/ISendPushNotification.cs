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

namespace YAF.Types.Interfaces.Services;

using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// Sends browser push notifications.
/// </summary>
public interface ISendPushNotification
{
    /// <summary>
    /// Sends the browser push notification of a new topic or a reply to all push subscriptions (devices) of the user.
    /// </summary>
    /// <param name="user">The user who gets the notification.</param>
    /// <param name="message">The new message.</param>
    /// <param name="newTopic">If set to <c>true</c> the message starts a new topic, otherwise it is a reply.</param>
    /// <param name="subject">The subject of the topic.</param>
    /// <param name="topicLink">The link the notification opens.</param>
    /// <param name="languageFile">The language file of the user.</param>
    Task SendTopicPushNotificationAsync(User user, Message message, bool newTopic, string subject, string topicLink, string languageFile);
}