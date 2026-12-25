/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Core.Services;

using YAF.Types.Objects;

/// <summary>
/// Checks the view permissions of the board settings (everyone, registered users, admins) for the current user.
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="linkBuilder">The link builder.</param>
/// <param name="boardConfiguration">The board configuration.</param>
/// <param name="httpContextAccessor">The http context accessor.</param>
public class Permissions(
    BoardContext boardContext,
    ILinkBuilder linkBuilder,
    BoardConfiguration boardConfiguration,
    IHttpContextAccessor httpContextAccessor) : IPermissions
{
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
                ViewPermissions.RegisteredUsers => !boardContext.IsGuest,
                _ => boardContext.IsAdmin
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
            return linkBuilder.AccessDenied();
        }

        if (!boardConfiguration.AllowLoginAndLogoff)
        {
            // fall-through with no access...
            return linkBuilder.AccessDenied();
        }

        // the login page of the host application returns to the requested page
        if (boardConfiguration.HostManagesAccounts && httpContextAccessor.HttpContext is { } context)
        {
            return linkBuilder.Redirect(
                ForumPages.Account_Login,
                new { ReturnUrl = $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}" });
        }

        return linkBuilder.Redirect(ForumPages.Account_Login);
    }
}