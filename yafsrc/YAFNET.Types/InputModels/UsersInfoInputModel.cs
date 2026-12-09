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
/// The input of the user info tab of Admin &gt; Edit User.
/// </summary>
public class UsersInfoInputModel
{
    /// <summary>
    /// Gets or sets the id of the rank of the user.
    /// </summary>
    public int RankID { get; set; }

    /// <summary>
    /// Gets or sets the user name (shown only).
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user (shown only).
    /// </summary>
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the email address of the user (shown only).
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is a host admin (full access to all admin and host pages).
    /// </summary>
    public bool IsHostAdminX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the account is approved and the user can log in.
    /// </summary>
    public bool IsApproved { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is the guest user.
    /// </summary>
    public bool IsGuestX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is not shown in the active users lists.
    /// </summary>
    public bool IsExcludedFromActiveUsers { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether all posts of the user must be approved by a moderator.
    /// </summary>
    public bool Moderated { get; set; }

    /// <summary>
    /// Gets or sets when the user registered (invariant culture date string).
    /// </summary>
    public string Joined { get; set; }

    /// <summary>
    /// Gets or sets the last visit of the user (invariant culture date string).
    /// </summary>
    public string LastVisit { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is enabled. Not used by the page.
    /// </summary>
    public bool UnDisableUser { get; set; } = true;
}