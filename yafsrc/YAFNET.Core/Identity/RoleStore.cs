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

namespace YAF.Core.Identity;

using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;

/// <summary>
/// The role store of ASP.NET Core Identity: reads and writes the roles in the table <c>AspNetRoles</c>.
/// </summary>
public class RoleStore : IQueryableRoleStore<AspNetRoles>,
                         IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RoleStore"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public RoleStore(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// Gets all roles (loads the whole table <c>AspNetRoles</c>).
    /// </summary>
    public virtual IQueryable<AspNetRoles> Roles => this.GetRepository<AspNetRoles>().GetAll().AsQueryable();

    /// <summary>
    /// Inserts a new role into the table <c>AspNetRoles</c>.
    /// </summary>
    /// <param name="role">
    /// The role.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// Always <see cref="IdentityResult.Success"/>.
    /// </returns>
    public async Task<IdentityResult> CreateAsync(AspNetRoles role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);

        cancellationToken.ThrowIfCancellationRequested();

        await this.GetRepository<AspNetRoles>().InsertAsync(role, false, token: cancellationToken);

        return IdentityResult.Success;
    }

    /// <summary>
    /// Updates the existing role in the table <c>AspNetRoles</c>.
    /// </summary>
    /// <param name="role">
    /// The role.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// <see cref="IdentityResult.Success"/> if a row was updated, otherwise a failed result.
    /// </returns>
    public async Task<IdentityResult> UpdateAsync(AspNetRoles role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);

        cancellationToken.ThrowIfCancellationRequested();

        return await this.GetRepository<AspNetRoles>().UpdateAsync(role, cancellationToken) > 0
                   ? IdentityResult.Success
                   : IdentityResult.Failed();
    }

    /// <summary>
    /// Deletes a role (by its id) from the table <c>AspNetRoles</c>.
    /// </summary>
    /// <param name="role">The role to delete from the store.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns><see cref="IdentityResult.Success"/> if a row was deleted, otherwise a failed result.</returns>
    public async Task<IdentityResult> DeleteAsync(AspNetRoles role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);

        cancellationToken.ThrowIfCancellationRequested();

        return await this.GetRepository<AspNetRoles>().DeleteAsync(r => r.Id == role.Id, cancellationToken) > 0
                   ? IdentityResult.Success
                   : IdentityResult.Failed();
    }

    /// <summary>
    /// Finds the role with the id.
    /// </summary>
    /// <param name="roleId">
    /// The role id.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The role, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetRoles> FindByIdAsync(string roleId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.GetRepository<AspNetRoles>().GetSingleAsync(r => r.Id == roleId, cancellationToken);
    }

    /// <summary>
    /// Finds the role whose name matches the name (case-insensitive; compared with the column <c>Name</c>,
    /// not <c>NormalizedName</c>).
    /// </summary>
    /// <param name="normalizedRoleName">
    /// The role name.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The role, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetRoles> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.GetRepository<AspNetRoles>().GetSingleAsync(r => r.Name.ToLower() == normalizedRoleName.ToLower(), cancellationToken);
    }

    /// <summary>
    /// Gets the ID for a role from the store as an asynchronous operation.
    /// </summary>
    /// <param name="role">The role whose ID should be returned.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>A <see cref="T:System.Threading.Tasks.Task`1" /> that contains the ID of the role.</returns>
    public Task<string> GetRoleIdAsync(AspNetRoles role, CancellationToken cancellationToken)
    {
        return Task.FromResult(role.Id);
    }

    /// <summary>
    /// Gets the name of a role from the store as an asynchronous operation.
    /// </summary>
    /// <param name="role">The role whose name should be returned.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>A <see cref="T:System.Threading.Tasks.Task`1" /> that contains the name of the role.</returns>
    public Task<string> GetRoleNameAsync(AspNetRoles role, CancellationToken cancellationToken)
    {
        return Task.FromResult(role.Name);
    }

    /// <summary>
    /// Sets the name of the role object (it is saved with <see cref="UpdateAsync"/>).
    /// </summary>
    /// <param name="role">The role whose name should be set.</param>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>The <see cref="T:System.Threading.Tasks.Task" /> that represents the asynchronous operation.</returns>
    public Task SetRoleNameAsync(AspNetRoles role, string roleName, CancellationToken cancellationToken)
    {
        role.Name = roleName;
        return Task.FromResult(0);
    }

    /// <summary>
    /// Gets a role's normalized name; this store returns the <c>Name</c> of the role.
    /// </summary>
    /// <param name="role">The role whose normalized name should be retrieved.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>A <see cref="T:System.Threading.Tasks.Task`1" /> that contains the name of the role.</returns>
    public Task<string> GetNormalizedRoleNameAsync(AspNetRoles role, CancellationToken cancellationToken)
    {
        return Task.FromResult(role.Name);
    }

    /// <summary>
    /// Set a role's normalized name as an asynchronous operation.
    /// </summary>
    /// <param name="role">The role whose normalized name should be set.</param>
    /// <param name="normalizedName">The normalized name to set</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>The <see cref="T:System.Threading.Tasks.Task" /> that represents the asynchronous operation.</returns>
    public Task SetNormalizedRoleNameAsync(AspNetRoles role, string normalizedName, CancellationToken cancellationToken)
    {
        role.NormalizedName = normalizedName;
        return Task.FromResult(0);
    }

    /// <summary>
    /// Disposes the store (it holds no resources).
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases unmanaged and - optionally - managed resources.
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        // ...
    }
}