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

namespace YAF.Types.Constants;

/// <summary>
/// The messages the info page shows.
/// </summary>
public enum InfoMessage
{
    /// <summary>
    /// The post was saved in a moderated forum and waits for approval.
    /// </summary>
    Moderated = 1,

    /// <summary>
    /// The user is suspended.
    /// </summary>
    Suspended = 2,

    /// <summary>
    /// The email to verify the registration was sent.
    /// </summary>
    RegistrationEmail = 3,

    /// <summary>
    /// The access was denied.
    /// </summary>
    AccessDenied = 4,

    /// <summary>
    /// The feature was disabled by the administrator.
    /// </summary>
    Disabled = 5,

    /// <summary>
    /// The input or the request was invalid.
    /// </summary>
    Invalid = 6,

    /// <summary>
    /// A system error occurred.
    /// </summary>
    Failure = 7,

    /// <summary>
    /// The page requires cookies.
    /// </summary>
    RequiresCookies = 8,

    /// <summary>
    /// The page requires host admin permissions.
    /// </summary>
    HostAdminPermissionsAreRequired = 11
}