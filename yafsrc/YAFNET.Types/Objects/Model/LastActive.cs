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

namespace YAF.Types.Objects.Model;

/// <summary>
/// A user with the number of posts since a date (the most active users).
/// </summary>
public class LastActive
{
    /// <summary>
    /// Gets or sets the identifier.
    /// </summary>
    /// <value>The identifier.</value>
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    /// <value>The user name.</value>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    /// <value>The display name.</value>
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the date until the user is suspended.
    /// </summary>
    /// <value>The end of the suspension, or <see langword="null"/>.</value>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the user style.
    /// </summary>
    /// <value>The user style.</value>
    public string UserStyle { get; set; }

    /// <summary>
    /// Gets or sets the number of posts since the date.
    /// </summary>
    /// <value>The number of posts.</value>
    public int NumOfPosts { get; set; }
}