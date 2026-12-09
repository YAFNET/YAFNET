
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

using System.Collections.Generic;
using System.Threading.Tasks;

namespace YAF.Types.Interfaces.Services;

/// <summary>
/// The users the current user ignores (their posts are hidden).
/// </summary>
public interface IUserIgnored
{
    /// <summary>
    /// Checks if the current user ignores the user.
    /// </summary>
    /// <param name="ignoredUserId">
    ///     The ignored user id.
    /// </param>
    /// <returns>
    /// <c>true</c> if the current user ignores the user.
    /// </returns>
    Task<bool> IsIgnoredAsync(int ignoredUserId);

    /// <summary>
    /// Removes the ignore list of the current user from the session.
    /// </summary>
    void ClearIgnoreCache();

    /// <summary>
    /// Adds the user to the ignore list of the current user (nobody can ignore themselves).
    /// </summary>
    /// <param name="ignoredUserId">
    ///     The ignored user id.
    /// </param>
    Task AddIgnoredAsync(int ignoredUserId);

    /// <summary>
    /// Removes the user from the ignore list of the current user.
    /// </summary>
    /// <param name="ignoredUserId">
    ///     The ignored user id.
    /// </param>
    Task RemoveIgnoredAsync(int ignoredUserId);

    /// <summary>
    ///  Gets the ids of the users the user ignores (cached in the session).
    /// </summary>
    /// <param name="userId"> The user id. </param>
    /// <returns> The ids of the ignored users. </returns>
    Task<List<int>> UserIgnoredListAsync(int userId);
}