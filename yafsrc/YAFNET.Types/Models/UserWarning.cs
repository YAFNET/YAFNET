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
/// A class which represents the UserWarning table: a warning a moderator gave a user for a post, with points that
/// count until the warning expires (enough points suspend the user).
/// </summary>
[Serializable]
public class UserWarning : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("UserWarningID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the warned user.
    /// </summary>
    [References(typeof(User))]
    [Required]
    [Index]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the post the warning is for (null when the post was erased).
    /// </summary>
    [Index]
    public int? MessageID { get; set; }

    /// <summary>
    /// Gets or sets the moderator who gave the warning.
    /// </summary>
    [Required]
    public int WarnedBy { get; set; }

    /// <summary>
    /// Gets or sets the reason of the warning.
    /// </summary>
    [Required]
    [StringLength(255)]
    public string Reason { get; set; }

    /// <summary>
    /// Gets or sets the warning points.
    /// </summary>
    [Required]
    public int Points { get; set; }

    /// <summary>
    /// Gets or sets the date of the warning.
    /// </summary>
    [Required]
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the date the points do not count anymore (null: they always count).
    /// </summary>
    public DateTime? Expires { get; set; }
}
