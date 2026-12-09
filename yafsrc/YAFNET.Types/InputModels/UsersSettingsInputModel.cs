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
/// The input of the settings tab of Admin &gt; Edit User.
/// </summary>
public class UsersSettingsInputModel
{
    /// <summary>
    /// Gets or sets the id of the edited user.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the activity stream (notifications for mentions, quotes and reactions) is enabled.
    /// </summary>
    public bool Activity { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the "achievement unlocked" dialog is shown.
    /// </summary>
    /// <value><c>true</c> if the dialog is shown; otherwise, <c>false</c>.</value>
    public bool AchievementPopup { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is hidden from the active users.
    /// </summary>
    public bool HideMe { get; set; }

    /// <summary>
    /// Gets or sets the id of the time zone of the user.
    /// </summary>
    public string TimeZone { get; set; }

    /// <summary>
    /// Gets or sets the theme of the user.
    /// </summary>
    public string Theme { get; set; }

    /// <summary>
    /// Gets or sets the language (culture) of the user.
    /// </summary>
    public string Language { get; set; }

    /// <summary>
    /// Gets or sets the email address of the user.
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Gets or sets the page size of the lists of the user.
    /// </summary>
    public int Size { get; set; }
}