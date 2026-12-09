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

namespace YAF.Types.InputModels;

/// <summary>
/// The filter of the Admin &gt; Users page.
/// </summary>
public class UsersInputModel
{
    /// <summary>
    /// Gets or sets the years without a visit after which the accounts are locked by "lock inactive accounts".
    /// </summary>
    public int YearsOld { get; set; } = 5;

    /// <summary>
    /// Gets or sets a value indicating whether only suspended users are listed.
    /// </summary>
    public bool SuspendedOnly { get; set; }

    /// <summary>
    /// Gets or sets the "registered since" filter: <c>0</c> since the last visit, <c>9999</c> all, a positive number the last days, a negative number the last hours.
    /// </summary>
    public string Since { get; set; }

    /// <summary>
    /// Gets or sets the id of the rank the users are filtered by (<c>0</c>: all ranks).
    /// </summary>
    public int Rank { get; set; }

    /// <summary>
    /// Gets or sets the id of the group the users are filtered by (<c>0</c>: all groups).
    /// </summary>
    public int Group { get; set; }

    /// <summary>
    /// Gets or sets the text the email addresses are filtered by.
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Gets or sets the text the user names are filtered by.
    /// </summary>
    public string Name { get; set; }
}