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

using ServiceStack.DataAnnotations;

namespace YAF.Types.Objects.Model;

/// <summary>
/// An active user (a user or guest who is online) with the page the user visits.
/// </summary>
public class ActiveUser
{
    /// <summary>
    /// Gets or sets the user identifier.
    /// </summary>
    /// <value>The user identifier.</value>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the name of the user.
    /// </summary>
    /// <value>The name of the user.</value>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user.
    /// </summary>
    /// <value>The display name of the user.</value>
    public string UserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is hidden from the active users list ("hide me").
    /// </summary>
    /// <value><c>true</c> if the user is hidden; otherwise, <c>false</c>.</value>
    public bool IsActiveExcluded { get; set; }

    /// <summary>
    /// Gets or sets the flags of the active entry (see <see cref="YAF.Types.Flags.ActiveFlags"/>).
    /// </summary>
    /// <value>The flags.</value>
    public int Flags { get; set; }

    /// <summary>
    /// Gets the flags of the active entry (guest, crawler, ...).
    /// </summary>
    /// <value>The active flags.</value>
    [Ignore]
    public ActiveFlags ActiveFlags => new(this.Flags);

    /// <summary>
    /// Gets or sets the user style.
    /// </summary>
    /// <value>The user style.</value>
    public string UserStyle { get; set; }

    /// <summary>
    /// Gets a value indicating whether the active user is a guest.
    /// </summary>
    /// <value><c>true</c> if the active user is a guest; otherwise, <c>false</c>.</value>
    public bool IsGuest => this.ActiveFlags.IsGuest;

    /// <summary>
    /// Gets or sets the date until the user is suspended.
    /// </summary>
    /// <value>The end of the suspension, or <see langword="null"/>.</value>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets a count of the query: the number of sessions of the user, or of all listed sessions.
    /// </summary>
    /// <value>The count.</value>
    public int UserCount { get; set; }

    /// <summary>
    /// Gets or sets the browser.
    /// </summary>
    /// <value>The browser.</value>
    public string Browser { get; set; }

    /// <summary>
    /// Gets or sets the last visit.
    /// </summary>
    /// <value>The last visit.</value>
    public DateTime LastVisit { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the current user can read the forum that the active user visits.
    /// </summary>
    /// <value><c>true</c> if the forum can be read; otherwise, <c>false</c>.</value>
    public bool HasForumAccess { get; set; }

    /// <summary>
    /// Gets or sets the page that the active user visits.
    /// </summary>
    /// <value>The forum page.</value>
    public string ForumPage { get; set; }

    /// <summary>
    /// Gets or sets the referer.
    /// </summary>
    /// <value>The referer.</value>
    public string Referer { get; set; }

    /// <summary>
    /// Gets or sets the path of the visited page.
    /// </summary>
    /// <value>The path.</value>
    public string Path { get; set; }

    /// <summary>
    /// Gets or sets the country.
    /// </summary>
    /// <value>The country.</value>
    public string Country { get; set; }

    /// <summary>
    /// Gets or sets the forum identifier.
    /// </summary>
    /// <value>The forum identifier.</value>
    public int? ForumID { get; set; }

    /// <summary>
    /// Gets or sets the name of the forum.
    /// </summary>
    /// <value>The name of the forum.</value>
    public string ForumName { get; set; }

    /// <summary>
    /// Gets or sets the topic identifier.
    /// </summary>
    /// <value>The topic identifier.</value>
    public int? TopicID { get; set; }

    /// <summary>
    /// Gets or sets the name of the topic.
    /// </summary>
    /// <value>The name of the topic.</value>
    public string TopicName { get; set; }

    /// <summary>
    /// Gets or sets the time the session started.
    /// </summary>
    /// <value>The start of the session.</value>
    public DateTime Login { get; set; }

    /// <summary>
    /// Gets or sets the time of the last request of the session.
    /// </summary>
    /// <value>The time of the last activity.</value>
    public DateTime LastActive { get; set; }

    /// <summary>
    /// Gets or sets how long the session is active, in minutes.
    /// </summary>
    /// <value>The minutes of activity.</value>
    public int Active { get; set; }

    /// <summary>
    /// Gets or sets the platform.
    /// </summary>
    /// <value>The platform.</value>
    public string Platform { get; set; }

    /// <summary>
    /// Gets or sets the user agent.
    /// </summary>
    /// <value>The user agent.</value>
    public string UserAgent { get; set; }

    /// <summary>
    /// Gets or sets the IP address.
    /// </summary>
    /// <value>The IP address.</value>
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets the session identifier.
    /// </summary>
    /// <value>The session identifier.</value>
    public string SessionID { get; set; }
}