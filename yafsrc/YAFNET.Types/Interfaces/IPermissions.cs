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

namespace YAF.Types.Interfaces;

using Microsoft.AspNetCore.Mvc;

using YAF.Types.Constants;

/// <summary>
/// Checks the view permissions of pages and features (everyone, registered users, admins).
/// </summary>
public interface IPermissions
{
    /// <summary>
    /// Checks if the current user has the view permission.
    /// </summary>
    /// <param name="permission">
    /// The permission.
    /// </param>
    /// <returns>
    /// <c>true</c> if the current user has the permission.
    /// </returns>
    bool Check(ViewPermissions permission);

    /// <summary>
    /// Checks the view permission for the current request.
    /// </summary>
    /// <param name="permission">
    ///     The permission.
    /// </param>
    /// <returns>
    /// <c>null</c> if the user has the permission, otherwise the result that sends the user to the login
    /// (guests on a page for registered users) or to the access denied page.
    /// </returns>
    IActionResult HandleRequest(ViewPermissions permission);
}