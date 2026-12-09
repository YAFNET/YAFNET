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
///     A class which represents the AdminPageUserAccess table: the admin pages an administrator who is no host admin can open.
/// </summary>
[Serializable]
[CompositePrimaryKey(nameof(UserID), nameof(PageName))]
public class AdminPageUserAccess : IEntity
{
    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [Required]
    [References(typeof(User))]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the name of the admin page (a <see cref="YAF.Types.Constants.ForumPages"/> name).
    /// </summary>
    [Required]
    [StringLength(128)]
    public string PageName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user can open the page (not stored, used by the page access editor).
    /// </summary>
    [Ignore]
    public bool ReadAccess { get; set; }
}