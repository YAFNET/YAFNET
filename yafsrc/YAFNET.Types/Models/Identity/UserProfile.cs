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

namespace YAF.Types.Models.Identity;

/// <summary>
/// The profile fields of a user (the <c>Profile_*</c> columns of <see cref="AspNetUsers"/>).
/// </summary>
public class ProfileInfo
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ProfileInfo"/> class.
    /// </summary>
    public ProfileInfo()
    {
        this.Birthday = DateTime.MinValue.AddYears(1902);
    }

    /// <summary>
    /// Gets or sets the birthday.
    /// </summary>
    public DateTime Birthday { get; set; }

    /// <summary>
    /// Gets or sets the blog URL.
    /// </summary>
    public string Blog { get; set; }

    /// <summary>
    /// Gets or sets the gender (a <see cref="YAF.Types.Constants.Gender"/> value).
    /// </summary>
    public int Gender { get; set; }

    /// <summary>
    /// Gets or sets the homepage URL.
    /// </summary>
    public string Homepage { get; set; }

    /// <summary>
    /// Gets or sets the interests.
    /// </summary>
    public string Interests { get; set; }

    /// <summary>
    /// Gets or sets the location.
    /// </summary>
    public string Location { get; set; }

    /// <summary>
    /// Gets or sets the country code.
    /// </summary>
    public string Country { get; set; }

    /// <summary>
    /// Gets or sets the region or state.
    /// </summary>
    public string Region { get; set; }

    /// <summary>
    /// Gets or sets the city.
    /// </summary>
    public string City { get; set; }

    /// <summary>
    /// Gets or sets the occupation.
    /// </summary>
    public string Occupation { get; set; }

    /// <summary>
    /// Gets or sets the real name.
    /// </summary>
    public string RealName { get; set; }
}