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
/// A class which represents the Buddy table: the friends of the users and the friend requests.
/// </summary>
[Serializable]
[UniqueConstraint(nameof(FromUserID), nameof(ToUserID))]
public class Buddy : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who sent the friend request.
    /// </summary>
    /// <value>
    /// The id of the user who sent the friend request.
    /// </value>
    [References(typeof(User))]
    [Required]
    [Index]
    public int FromUserID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who received the friend request.
    /// </summary>
    /// <value>
    /// The id of the user who received the friend request.
    /// </value>
    [Required]
    [Index]
    public int ToUserID { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the friend request was approved.
    /// </summary>
    /// <value>
    ///   <c>true</c> if approved; otherwise, <c>false</c>.
    /// </value>
    [Required]
    public bool Approved { get; set; }

    /// <summary>
    /// Gets or sets the time the friend request was sent.
    /// </summary>
    /// <value>
    /// The time the friend request was sent.
    /// </value>
    [Required]
    public DateTime Requested { get; set; }
}