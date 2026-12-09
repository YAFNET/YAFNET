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

using System.Text.Json.Serialization;

namespace YAF.Types.Objects;

/// <summary>
/// A browser push notification, sent as JSON to the service worker that shows it.
/// </summary>
public class PushNotification
{
    /// <summary>
    /// A string representing the body text of the notification, which is displayed below the title. The default is the empty string.
    /// </summary>
    [JsonPropertyName("body")]
    public string Body { get; set; }

    /// <summary>
    /// Defines a title for the notification, which is shown at the top of the notification window.
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; set; }

    /// <summary>
    /// A string containing the URL of an image to be displayed in the notification.
    /// </summary>
    [JsonPropertyName("image")]
    public string Image { get; set; }

    /// <summary>
    /// A string containing the URL of an icon to be displayed in the notification.
    /// </summary>
    [JsonPropertyName("icon")]
    public string Icon { get; set; }

    /// <summary>
    /// A string containing the URL of the image used to represent the notification when there isn't enough space to display the notification itself; for example, the Android Notification Bar.
    /// On Android devices, the badge should accommodate devices up to 4x resolution, about 96x96px, and the image will be automatically masked.
    /// </summary>
    [JsonPropertyName("badge")]
    public string Badge { get; set; }

    /// <summary>
    /// Gets or sets the number of unread notifications (shown as the app badge).
    /// </summary>
    /// <value>
    /// The number of unread notifications.
    /// </value>
    [JsonPropertyName("unreadCount")]
    public int UnreadCount { get; set; }

    /// <summary>
    /// Gets or sets the data of the two action buttons of the notification (open the post, close).
    /// </summary>
    [JsonPropertyName("data")]
    public PushNotificationAction Actions { get; set; }
}

/// <summary>
/// The data of the action buttons of a push notification: the service worker shows a button that opens
/// <see cref="Url"/> and a close button.
/// </summary>
public class PushNotificationAction
{
    /// <summary>
    /// The URL that the first action button opens (e.g. the post).
    /// </summary>
    [JsonPropertyName("url")]
    public string Url { get; set; }

    /// <summary>
    /// The text of the button that opens <see cref="Url"/>.
    /// </summary>
    [JsonPropertyName("action")]
    public string Action { get; set; }

    /// <summary>
    /// The text of the close button.
    /// </summary>
    [JsonPropertyName("close")]
    public string Close { get; set; }
}