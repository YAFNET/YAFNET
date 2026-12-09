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

using System;

using YAF.Types.Models;

namespace YAF.Core.Extensions;

/// <summary>
/// Extensions for the <see cref="IPermissions"/>.
/// </summary>
public static class IPermissionsExtensions
{
    /// <summary>
    /// Checks if the current user has a view permission.
    /// </summary>
    /// <param name="permissions">
    /// The permissions.
    /// </param>
    /// <param name="permission">
    /// The view permission as number (see <see cref="ViewPermissions"/>).
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the current user has the permission.
    /// </returns>
    public static bool Check(this IPermissions permissions, int permission)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        return permissions.Check((ViewPermissions)permission);
    }

    /// <summary>
    /// Checks if the current user sees the value of a custom profile field of a user: the user always sees the own
    /// values, the others need the view permission of the field.
    /// </summary>
    /// <param name="permissions">
    /// The permissions.
    /// </param>
    /// <param name="definition">
    /// The profile definition of the field.
    /// </param>
    /// <param name="userId">
    /// The user who has the value.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the value is shown.
    /// </returns>
    public static bool CanViewProfileField(this IPermissions permissions, ProfileDefinition definition, int userId)
    {
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(definition);

        return userId == BoardContext.Current.PageUserID || permissions.Check(definition.ViewPermission);
    }
}