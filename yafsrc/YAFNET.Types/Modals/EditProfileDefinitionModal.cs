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

namespace YAF.Types.Modals;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// The dialog to add or edit a custom profile field (Admin > Profile Definitions).
/// </summary>
public class EditProfileDefinitionModal
{
    /// <summary>
    /// Gets or sets the id of the edited profile field (null for a new one).
    /// </summary>
    /// <value>The identifier.</value>
    public int? Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the profile field.
    /// </summary>
    /// <value>The name.</value>
    [Required]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the data type of the field (the name of a <see cref="YAF.Types.Constants.DataType"/> value).
    /// </summary>
    /// <value>The type of the data.</value>
    public string DataType { get; set; }

    /// <summary>
    /// Gets or sets the maximum length of the value.
    /// </summary>
    /// <value>The length.</value>
    [Required]
    public int Length { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user must enter a value.
    /// </summary>
    /// <value><c>true</c> if required; otherwise, <c>false</c>.</value>
    public bool Required { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the value is shown in the user info of the posts.
    /// </summary>
    /// <value><c>true</c> if the value is shown in the user info; otherwise, <c>false</c>.</value>
    public bool ShowInUserInfo { get; set; }

    /// <summary>
    /// Gets or sets who sees the value (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ViewPermission { get; set; } = 2;

    /// <summary>
    /// Gets or sets a value indicating whether the field is shown on the register page.
    /// </summary>
    /// <value><c>true</c> if the field is shown on the register page; otherwise, <c>false</c>.</value>
    public bool ShowOnRegisterPage { get; set; }

    /// <summary>
    /// Gets or sets the default value.
    /// </summary>
    /// <value>The default value.</value>
    public string DefaultValue { get; set; }
}