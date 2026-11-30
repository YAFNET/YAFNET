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
/// The values of the install wizard from the configuration (the section <c>BoardConfiguration:Install</c>):
/// with them the forum is installed when it is opened the first time, without the wizard.
/// </summary>
/// <remarks>
/// The values can be in the appsettings.json, in the user secrets (development) or in environment variables,
/// e.g. <c>BoardConfiguration__Install__AdminPassword</c>. They are only used while no forum is installed,
/// remove the password after the first start.
/// </remarks>
public class InstallConfiguration
{
    /// <summary>
    /// The name of the configuration section.
    /// </summary>
    public const string SectionName = "BoardConfiguration:Install";

    /// <summary>
    /// Gets or sets the name of the forum.
    /// </summary>
    public string ForumName { get; set; }

    /// <summary>
    /// Gets or sets the description of the forum (optional).
    /// </summary>
    public string ForumDescription { get; set; }

    /// <summary>
    /// Gets or sets the culture of the forum, e.g. en-US (optional, default en-US).
    /// </summary>
    public string Culture { get; set; }

    /// <summary>
    /// Gets or sets the email address of the forum (the sender of the mails).
    /// </summary>
    public string ForumEmail { get; set; }

    /// <summary>
    /// Gets or sets the address of the forum, e.g. https://forum.example.com/ (optional, default the address of the
    /// first request).
    /// </summary>
    public string ForumBaseUrlMask { get; set; }

    /// <summary>
    /// Gets or sets the name of the admin (host admin).
    /// </summary>
    public string AdminUserName { get; set; }

    /// <summary>
    /// Gets or sets the email address of the admin.
    /// </summary>
    public string AdminEmail { get; set; }

    /// <summary>
    /// Gets or sets the password of the admin.
    /// </summary>
    public string AdminPassword { get; set; }

    /// <summary>
    /// Gets a value indicating whether the forum should be installed from the configuration (an admin name is set).
    /// </summary>
    public bool IsSet => !string.IsNullOrWhiteSpace(this.AdminUserName);
}
