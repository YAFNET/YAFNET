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

namespace YAF.Core.Services;

using YAF.Types.Objects;

/// <summary>
/// Checks the view permissions of the board settings (everyone, registered users, admins) for the current user.
/// </summary>
public class Permissions : IPermissions, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Permissions"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public Permissions(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Checks if the current user has a view permission.
    /// </summary>
    /// <param name="permission">
    /// The permission.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the permission is everyone, registered users and the user is no guest, or the user is an admin.
    /// </returns>
    public bool Check(ViewPermissions permission)
    {
        return permission switch
            {
                ViewPermissions.Everyone => true,
                ViewPermissions.RegisteredUsers => !BoardContext.Current.IsGuest,
                _ => BoardContext.Current.IsAdmin
            };
    }

    /// <summary>
    /// Checks if the current user has a view permission and returns where to send the user if not: a guest who
    /// needs to be registered to the login (if the board allows logins), otherwise to the access denied page.
    /// </summary>
    /// <param name="permission">
    ///     The permission.
    /// </param>
    /// <returns>
    ///     <see langword="null"/> if the user has the permission; otherwise the redirect.
    /// </returns>
    public IActionResult HandleRequest(ViewPermissions permission)
    {
        if (this.Check(permission))
        {
            return null;
        }

        if (permission != ViewPermissions.RegisteredUsers)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!this.Get<BoardConfiguration>().AllowLoginAndLogoff)
        {
            // fall-through with no access...
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // the login page of the host application returns to the requested page
        if (this.Get<BoardConfiguration>().HostManagesAccounts && this.Get<IHttpContextAccessor>().HttpContext is { } context)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Account_Login,
                new { ReturnUrl = $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}" });
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Account_Login);
    }
}