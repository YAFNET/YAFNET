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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Core.Identity;

using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

/// <summary>
/// The role manager of ASP.NET Core Identity for the roles of the forum (table <c>AspNetRoles</c>),
/// stored through the <see cref="RoleStore"/>.
/// </summary>
public class AspNetRoleManager : RoleManager<AspNetRoles>, IAspNetRoleManager
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetRoleManager"/> class.
    /// </summary>
    /// <param name="store">The persistence store the manager will operate over.</param>
    /// <param name="roleValidators">A collection of validators for roles.</param>
    /// <param name="keyNormalizer">The normalizer to use when normalizing role names to keys.</param>
    /// <param name="errors">The <see cref="T:Microsoft.AspNetCore.Identity.IdentityErrorDescriber" /> used to provider error messages.</param>
    /// <param name="logger">The logger of ASP.NET Core Identity (its category, its entries are no entries of the forum event log).</param>
    public AspNetRoleManager(IRoleStore<AspNetRoles> store,
                             IEnumerable<IRoleValidator<AspNetRoles>> roleValidators,
                             ILookupNormalizer keyNormalizer,
                             IdentityErrorDescriber errors,
                             // the category of ASP.NET Core Identity: its entries are no entries of the forum event log
#pragma warning disable S6672
                             ILogger<RoleManager<AspNetRoles>> logger)
#pragma warning restore S6672
        : base(store, roleValidators, keyNormalizer, errors, logger)
    {
    }

    /// <summary>
    /// Gets all roles of the store.
    /// </summary>
    public virtual IQueryable<AspNetRoles> AspNetRoles => base.Roles;

    /// <summary>
    /// Gets the names of the roles the user is in (through the <see cref="AspNetUsersManager"/>).
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The role names.
    /// </returns>
    public Task<IList<string>> GetRolesAsync(AspNetUsers user)
    {
        return BoardContext.Current.Get<AspNetUsersManager>().GetRolesAsync(user);
    }

    /// <summary>
    /// Finds the role with the name.
    /// </summary>
    /// <param name="roleName">
    ///     The role name.
    /// </param>
    /// <returns>
    /// The role, or <c>null</c> if no role has the name.
    /// </returns>
    public Task<AspNetRoles> FindByRoleNameAsync(string roleName)
    {
        return this.FindByNameAsync(roleName);
    }

    /// <summary>
    /// Creates a role.
    /// </summary>
    /// <param name="role">
    ///     The role.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> CreateRoleAsync(AspNetRoles role)
    {
        return this.CreateAsync(role);
    }

    /// <summary>
    /// Deletes a role.
    /// </summary>
    /// <param name="role">
    ///     The role.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> DeleteRoleAsync(AspNetRoles role)
    {
        return this.DeleteAsync(role);
    }

    /// <summary>
    /// Renames a role and saves it.
    /// </summary>
    /// <param name="role">
    ///     The role.
    /// </param>
    /// <param name="roleName">
    ///     The new role name.
    /// </param>
    /// <returns>
    /// The result of the update.
    /// </returns>
    public async Task<IdentityResult> RenameRoleAsync(AspNetRoles role, string roleName)
    {
        await this.SetRoleNameAsync(role, roleName);

        return await this.UpdateAsync(role);
    }

    /// <summary>
    /// Checks whether a role with the name exists.
    /// </summary>
    /// <param name="roleName">
    ///     The role Name.
    /// </param>
    /// <returns>
    /// <c>true</c> if the role exists.
    /// </returns>
    public Task<bool> RoleNameExistsAsync(string roleName)
    {
        return this.RoleExistsAsync(roleName);
    }
}