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
/// A class which represents the ProfileDefinition table: a custom profile field.
/// </summary>
[Serializable]
[UniqueConstraint(nameof(ID))]
public class ProfileDefinition : IEntity, IHaveID, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [Alias("ProfileDefinitionID")]
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the name of the field.
    /// </summary>
    [Required]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the data type of the field (a <see cref="YAF.Types.Constants.DataType"/> name).
    /// </summary>
    [Required]
    public string DataType { get; set; }

    /// <summary>
    /// Gets or sets the value a new user gets.
    /// </summary>
    [Required]
    public string DefaultValue { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user must fill the field.
    /// </summary>
    [Required]
    public bool Required { get; set; }

    /// <summary>
    /// Gets or sets the maximum length of the value (<c>0</c>: no limit).
    /// </summary>
    [Required]
    public int Length { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field is shown in the user info of the posts.
    /// </summary>
    [Required]
    [Default(0)]
    public bool ShowInUserInfo { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the field is shown on the register page.
    /// </summary>
    [Required]
    [Default(0)]
    public bool ShowOnRegisterPage { get; set; }

    /// <summary>
    /// Gets or sets who sees the value of the field in the profile and in the user info of the posts (a
    /// <see cref="YAF.Types.Constants.ViewPermissions"/> value, default: everyone). The member and the admins always see it.
    /// </summary>
    [Required]
    [Default(2)]
    public int ViewPermission { get; set; } = 2;

    /// <summary>
    /// Gets or sets the value of the field of a user (not stored in this table).
    /// </summary>
    /// <value>The value of the field.</value>
    [Ignore]
    public string Value { get; set; }
}