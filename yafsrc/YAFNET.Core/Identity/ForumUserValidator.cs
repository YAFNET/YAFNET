/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Core.Identity;

using System;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;

/// <summary>
/// Checks the name and the e-mail address of an account, but only new ones: an account whose name is not allowed anymore
/// (e.g. of an upgraded forum, or after the allowed characters were changed) can still be saved. ASP.NET Core Identity
/// checks both with every change, also of the password, the profile or the number of failed logins.
/// </summary>
/// <param name="errors">The errors.</param>
public class ForumUserValidator(IdentityErrorDescriber errors) : UserValidator<AspNetUsers>(errors)
{
    /// <summary>
    /// The errors of the name.
    /// </summary>
    private static readonly string[] NameErrors =
        [nameof(IdentityErrorDescriber.InvalidUserName), nameof(IdentityErrorDescriber.DuplicateUserName)];

    /// <summary>
    /// The errors of the e-mail address.
    /// </summary>
    private static readonly string[] EmailErrors =
        [nameof(IdentityErrorDescriber.InvalidEmail), nameof(IdentityErrorDescriber.DuplicateEmail)];

    /// <inheritdoc />
    public async override Task<IdentityResult> ValidateAsync(UserManager<AspNetUsers> manager, AspNetUsers user)
    {
        var result = await base.ValidateAsync(manager, user);

        if (result.Succeeded)
        {
            return result;
        }

        // the saved account (a new one has none)
        var saved = await manager.FindByIdAsync(user.Id);

        if (saved is null || ReferenceEquals(saved, user))
        {
            return result;
        }

        var refused = result.Errors.Where(error => !IsSaved(error.Code)).ToArray();

        return refused.Length == 0 ? IdentityResult.Success : IdentityResult.Failed(refused);

        bool IsSaved(string code)
        {
            return NameErrors.Contains(code) && string.Equals(saved.UserName, user.UserName, StringComparison.Ordinal)
                   || EmailErrors.Contains(code) && string.Equals(saved.Email, user.Email, StringComparison.Ordinal);
        }
    }
}
