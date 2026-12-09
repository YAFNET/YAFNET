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

namespace YAF.Types.Models;

/// <summary>
/// A class which represents the DeviceSubscription table: the web push subscription of a device of a user.
/// </summary>
[Serializable]
[CompositePrimaryKey(nameof(UserID), nameof(Device))]
public class DeviceSubscription : IEntity, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the device (stripped user agent).
    /// </summary>
    /// <value>
    /// The device.
    /// </value>
    [Required]
    public string Device { get; set; }

    /// <summary>
    /// Gets or sets the full user agent of the device.
    /// </summary>
    /// <value>
    /// The full user agent of the device.
    /// </value>
    [Required]
    public string UserAgent { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [References(typeof(User))]
    [Required]
    [Index]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    [Index]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the URL of the push service the notifications are sent to.
    /// </summary>
    /// <value>
    /// The URL of the push service.
    /// </value>
    [Required]
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string EndPoint { get; set; }

    /// <summary>
    /// Gets or sets the public key (P-256 Diffie-Hellman) of the subscription.
    /// </summary>
    /// <value>
    /// The public key of the subscription.
    /// </value>
    [Required]
    public string P256dh { get; set; }

    /// <summary>
    /// Gets or sets the authentication secret of the subscription.
    /// </summary>
    /// <value>
    /// The authentication secret of the subscription.
    /// </value>
    [Required]
    public string Auth { get; set; }
}