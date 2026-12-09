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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
/// Gets the names of users and finds users by name (the display name when the board setting
/// <c>EnableDisplayName</c> is on, otherwise the user name).
/// </summary>
public interface IUserDisplayName
{
    /// <summary>
    /// Gets the display name (or the user name) of the user with the id <paramref name="userId"/>.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// The name, or <c>null</c> when the user does not exist.
    /// </returns>
    string GetNameById(int userId);

    /// <summary>
    /// Finds the users of the board whose name contains the text.
    /// </summary>
    /// <param name="contains">The text the name contains.</param>
    /// <returns>
    /// The users found.
    /// </returns>
    IList<User> FindUserContainsName(string contains);

    /// <summary>
    /// Finds the user of the board with the (display) name.
    /// </summary>
    /// <param name="name">
    /// The name.
    /// </param>
    /// <returns>
    /// The user, or <c>null</c> when no user has this name.
    /// </returns>
    User FindUserByName(string name);
}