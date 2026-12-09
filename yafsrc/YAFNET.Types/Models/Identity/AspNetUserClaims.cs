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

namespace YAF.Types.Models.Identity;

/// <summary>
/// A class which represents the AspNetUserClaims table: the claims of the users (ASP.NET Core Identity) with a string user id.
/// </summary>
public class AspNetUserClaims : AspNetUserClaims<string>;

/// <summary>
/// A class which represents the AspNetUserClaims table: the claims of the users (ASP.NET Core Identity).
/// </summary>
/// <typeparam name="TKey">
/// The type of the user id.
/// </typeparam>
public class AspNetUserClaims<TKey> : IEntity
{
    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [StringLength(56)]
    [ForeignKey(typeof(AspNetUsers), OnDelete = "CASCADE")]
    [Required]
    public TKey UserId { get; set; }

    /// <summary>
    /// Gets or sets the value of the claim.
    /// </summary>
    public string ClaimValue { get; set; }

    /// <summary>
    /// Gets or sets the type of the claim.
    /// </summary>
    public string ClaimType { get; set; }
}