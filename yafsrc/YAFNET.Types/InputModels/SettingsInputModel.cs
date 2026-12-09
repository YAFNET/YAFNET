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

namespace YAF.Types.InputModels;

/// <summary>
/// The form of Admin &gt; Board Settings.
/// </summary>
public class SettingsInputModel
{
    /// <summary>
    /// Gets or sets the name of the board.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the board (used in the meta description tag).
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the from address of the emails the forum sends.
    /// </summary>
    public string ForumEmail { get; set; }

    /// <summary>
    /// Gets or sets the file name of the board logo.
    /// </summary>
    public string BoardLogo { get; set; }

    /// <summary>
    /// Gets or sets the full public URL of the forum, used for absolute links when there is no request (e.g. in emails).
    /// </summary>
    public string ForumBaseUrlMask { get; set; }

    /// <summary>
    /// Gets or sets the theme of the board.
    /// </summary>
    public string Theme { get; set; }

    /// <summary>
    /// Gets or sets the default time filter of the topic list (the index of the "show topics from" list, <c>0</c>: all).
    /// </summary>
    public int ShowTopic { get; set; }

    /// <summary>
    /// Gets or sets the default culture of the board (e.g. <c>en-US</c>).
    /// </summary>
    public string Culture { get; set; }

    /// <summary>
    /// Gets or sets the notification setting a new user account gets (a <see cref="YAF.Types.Constants.UserNotificationSetting"/> value).
    /// </summary>
    public int DefaultNotificationSetting { get; set; }

    /// <summary>
    /// Gets or sets whether the categories on the forum index are expanded or collapsed by default (a <see cref="YAF.Types.Constants.CollapsiblePanelState"/> value).
    /// </summary>
    public int DefaultCollapsiblePanelState { get; set; }

    /// <summary>
    /// Gets or sets the page size of the lists that new users get.
    /// </summary>
    public int DefaultPageSize { get; set; }

    /// <summary>
    /// Gets or sets the email addresses (separated by <c>;</c>) that are notified when a new user registers.
    /// </summary>
    public string NotificationOnUserRegisterEmailList { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the moderators of a forum get an email when a new post needs their approval.
    /// </summary>
    public bool EmailModeratorsOnModeratedPost { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the moderators of a forum get an email when a post is reported.
    /// </summary>
    public bool EmailModeratorsOnReportedPost { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a user gets an email when a medal is awarded to the user.
    /// </summary>
    public bool EmailUserOnMedalAward { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can receive a digest email with the new and active topics.
    /// </summary>
    public bool AllowDigestEmail { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a new user account gets the digest email turned on.
    /// </summary>
    public bool DefaultSendDigestEmail { get; set; }

    /// <summary>
    /// Gets or sets the hours between two digest emails.
    /// </summary>
    public int DigestSendEveryXHours { get; set; }

    /// <summary>
    /// Gets or sets the id of the access mask a new forum gets by default.
    /// </summary>
    public int ForumDefaultAccessMask { get; set; }
}