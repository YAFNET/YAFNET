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

namespace YAF.Types.Objects;

/// <summary>
/// The data of the current user that is loaded on demand (the counts of the notifications and of the unread
/// private messages, the suspension, ...).
/// </summary>
public class UserLazyData
{
    /// <summary>
    /// Gets or sets the provider user key (the id of the ASP.NET Identity user).
    /// </summary>
    public string ProviderUserKey { get; set; }

    /// <summary>
    /// Gets or sets the date until the user is suspended, or <see langword="null"/>.
    /// </summary>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the reason of the suspension.
    /// </summary>
    public string SuspendedReason { get; set; }

    /// <summary>
    /// Gets or sets the time zone of the user.
    /// </summary>
    public string TimeZoneUser { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is the guest user.
    /// </summary>
    public bool IsGuest { get; set; }

    /// <summary>
    /// Gets or sets the number of the unapproved and reported posts in the forums that the user moderates.
    /// </summary>
    public int ModeratePosts { get; set; }

    /// <summary>
    /// Gets or sets the number of unread notifications of replies in watched forums and topics.
    /// </summary>
    public int WatchTopic { get; set; }

    /// <summary>
    /// Gets or sets the number of unread notifications of received thanks.
    /// </summary>
    public int ReceivedThanks { get; set; }

    /// <summary>
    /// Gets or sets the number of unread notifications of mentions.
    /// </summary>
    public int Mention { get; set; }

    /// <summary>
    /// Gets or sets the number of unread notifications of quoted posts.
    /// </summary>
    public int Quoted { get; set; }

    /// <summary>
    /// Gets or sets the unread notifications of unlocked achievements.
    /// </summary>
    public int UnlockedAchievements { get; set; }

    /// <summary>
    /// Gets or sets the unread notifications of moderation actions and decided appeals.
    /// </summary>
    public int Moderation { get; set; }

    /// <summary>
    /// Gets or sets the number of unread private messages.
    /// </summary>
    public int UnreadPrivate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user has private messages (sent or received, not deleted).
    /// </summary>
    /// <value><c>true</c> if the user has private messages; otherwise, <c>false</c>.</value>
    public bool UserHasPrivateConversations { get; set; }

    /// <summary>
    /// Gets or sets the number of pending friend requests.
    /// </summary>
    public int PendingBuddies { get; set; }

    /// <summary>
    /// Gets or sets the date of the newest pending friend request.
    /// </summary>
    public DateTime LastPendingBuddies { get; set; }

    /// <summary>
    /// Gets or sets the date of the newest unread private message.
    /// </summary>
    public DateTime LastUnreadPrivate { get; set; }

    /// <summary>
    /// Gets or sets the number of albums.
    /// </summary>
    public int NumAlbums { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user has friends.
    /// </summary>
    public bool UserHasBuddies { get; set; }
}