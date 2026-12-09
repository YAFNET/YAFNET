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

using Microsoft.AspNetCore.Mvc;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

using YAF.Types.Models;

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the profile tab of Admin &gt; Edit User.
/// </summary>
public class UsersProfileInputModel
{
    /// <summary>
    /// Gets or sets the id of the edited user.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user.
    /// </summary>
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the real name of the user.
    /// </summary>
    public string RealName { get; set; }

    /// <summary>
    /// Gets or sets the birthday of the user.
    /// </summary>
    [DataType(DataType.Date)]
    public string Birthday { get; set; }

    /// <summary>
    /// Gets or sets the occupation.
    /// </summary>
    /// <value>The occupation.</value>
    [BindProperty, MaxLength(400)]
    public string Occupation { get; set; }

    /// <summary>
    /// Gets or sets the interests of the user.
    /// </summary>
    [BindProperty, MaxLength(400)]
    public string Interests { get; set; }

    /// <summary>
    /// Gets or sets the gender of the user (the value of the gender list).
    /// </summary>
    public string Gender { get; set; }

    /// <summary>
    /// Gets or sets the location of the user (free text).
    /// </summary>
    public string Location { get; set; }

    /// <summary>
    /// Gets or sets the country code of the user.
    /// </summary>
    public string Country { get; set; }

    /// <summary>
    /// Gets or sets the region of the user (a value of the regions of <see cref="Country"/>).
    /// </summary>
    public string Region { get; set; }

    /// <summary>
    /// Gets or sets the city.
    /// </summary>
    /// <value>The city.</value>
    public string City { get; set; }

    /// <summary>
    /// Gets or sets the URL of the home page of the user.
    /// </summary>
    [DataType(DataType.Url)]
    public string HomePage { get; set; }

    /// <summary>
    /// Gets or sets the URL of the blog of the user.
    /// </summary>
    [DataType(DataType.Url)]
    public string Blog { get; set; }

    /// <summary>
    /// Gets or sets the custom profile fields of the board with the values of the user.
    /// </summary>
    public List<ProfileDefinition> CustomProfile { get; set; }
}