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

namespace YAF.Core.Identity;

using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;

/// <summary>
/// The user store of ASP.NET Core Identity: reads and writes the members in the table <c>AspNetUsers</c>,
/// their roles (<c>AspNetUserRoles</c>), external logins (<c>AspNetUserLogins</c>), claims (<c>AspNetUserClaims</c>)
/// and passkeys (<c>AspNetUserPasskeys</c>).
/// </summary>
public partial class UserStore : IUserEmailStore<AspNetUsers>,
                         IUserPhoneNumberStore<AspNetUsers>,
                         IUserTwoFactorStore<AspNetUsers>,
                         IUserPasswordStore<AspNetUsers>,
                         IUserSecurityStampStore<AspNetUsers>,
                         IUserRoleStore<AspNetUsers>,
                         IUserLoginStore<AspNetUsers>,
                         IUserPasskeyStore<AspNetUsers>,
                         IQueryableUserStore<AspNetUsers>,
                         IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserStore"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public UserStore(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// Gets all users (loads the whole table <c>AspNetUsers</c>).
    /// </summary>
    public virtual IQueryable<AspNetUsers> Users => this.GetRepository<AspNetUsers>().GetAll().AsQueryable();

    /// <summary>
    /// Adds an external login of the user to the table <c>AspNetUserLogins</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="login">
    /// The external login.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public virtual Task AddLoginAsync(AspNetUsers user, UserLoginInfo login)
    {
        var userLogin = new AspNetUserLogins
                            {
                                UserId = user.Id, ProviderKey = login.ProviderKey, LoginProvider = login.LoginProvider
                            };

        return this.GetRepository<AspNetUserLogins>().InsertAsync(userLogin, false);
    }

    /// <summary>
    /// Finds the user of the external login (table <c>AspNetUserLogins</c>).
    /// </summary>
    /// <param name="login">
    /// The external login.
    /// </param>
    /// <returns>
    /// The user, or <c>null</c> if no user has this login.
    /// </returns>
    public async virtual Task<AspNetUsers> FindAsync(UserLoginInfo login)
    {
        var userLogin = await this.GetRepository<AspNetUserLogins>().GetSingleAsync(
                            i => i.LoginProvider == login.LoginProvider && i.ProviderKey == login.ProviderKey);

        if (userLogin == null)
        {
            return null;
        }

        return await this.GetRepository<AspNetUsers>().GetSingleAsync(u => u.Id == userLogin.UserId);
    }

    /// <summary>
    /// Gets the external logins of the user from the table <c>AspNetUserLogins</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The logins of the user.
    /// </returns>
    public async virtual Task<IList<UserLoginInfo>> GetLoginsAsync(AspNetUsers user)
    {
        var logins = await this.GetRepository<AspNetUserLogins>().GetAsync(l => l.UserId == user.Id);

        IList<UserLoginInfo> result =
            [.. logins.Select(l => new UserLoginInfo(l.LoginProvider, l.ProviderKey, user.UserName))];
        return result;
    }

    /// <summary>
    /// Deletes the external login of the user from the table <c>AspNetUserLogins</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="login">
    /// The external login.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public virtual Task RemoveLoginAsync(AspNetUsers user, UserLoginInfo login)
    {
        return this.GetRepository<AspNetUserLogins>().DeleteAsync(
            l => l.UserId == user.Id && l.ProviderKey == login.ProviderKey
                                     && l.LoginProvider == login.LoginProvider);
    }

    /// <summary>
    /// Adds the external login to the user (for the UserManager and SignInManager of ASP.NET Core Identity,
    /// e.g. a login with an OpenID Connect provider of a host application).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="login">The login.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public Task AddLoginAsync(AspNetUsers user, UserLoginInfo login, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.AddLoginAsync(user, login);
    }

    /// <summary>
    /// Removes the external login of the provider from the user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="loginProvider">The login provider.</param>
    /// <param name="providerKey">The key of the user at the provider.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public Task RemoveLoginAsync(
        AspNetUsers user,
        string loginProvider,
        string providerKey,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.RemoveLoginAsync(user, new UserLoginInfo(loginProvider, providerKey, null));
    }

    /// <summary>
    /// Gets the external logins of the user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The logins of the user.</returns>
    public Task<IList<UserLoginInfo>> GetLoginsAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.GetLoginsAsync(user);
    }

    /// <summary>
    /// Finds the user of the external login.
    /// </summary>
    /// <param name="loginProvider">The login provider.</param>
    /// <param name="providerKey">The key of the user at the provider.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The user, or null if no user has this login.</returns>
    public Task<AspNetUsers> FindByLoginAsync(
        string loginProvider,
        string providerKey,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.FindAsync(new UserLoginInfo(loginProvider, providerKey, null));
    }

    /// <summary>
    /// Inserts the user into the table <c>AspNetUsers</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// Always <see cref="IdentityResult.Success"/>.
    /// </returns>
    public async Task<IdentityResult> CreateAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await this.GetRepository<AspNetUsers>().InsertAsync(user, false, token: cancellationToken);

        return IdentityResult.Success;
    }

    /// <summary>
    /// Deletes the user and the passkeys of the user (tables <c>AspNetUsers</c> and <c>AspNetUserPasskeys</c>).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// Always <see cref="IdentityResult.Success"/>.
    /// </returns>
    public async Task<IdentityResult> DeleteAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // the passkeys (the foreign key does not delete them on every database)
        await this.GetRepository<AspNetUserPasskeys>().DeleteAsync(p => p.UserId == user.Id, token: cancellationToken);

        await this.GetRepository<AspNetUsers>().DeleteAsync(u => u.Id == user.Id, token: cancellationToken);

        return IdentityResult.Success;
    }

    /// <summary>
    /// Finds the user with the id.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The user, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetUsers> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.GetRepository<AspNetUsers>().GetSingleAsync(
            u => u.Id == userId,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Finds the user whose user name matches the name (case-insensitive; compared with the column
    /// <c>UserName</c>).
    /// </summary>
    /// <param name="normalizedUserName">
    /// The user name.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The user, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetUsers> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.GetRepository<AspNetUsers>().GetSingleAsync(
            u => u.UserName.ToLower() == normalizedUserName.ToLower(),
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Finds a user by the user name as it is stored (case sensitive in SQLite and PostgreSQL), with the index of the
    /// user names: <see cref="FindByNameAsync"/> compares the names in lower case and reads all users.
    /// </summary>
    /// <param name="userName">
    /// The user name.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The user, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetUsers> FindByExactNameAsync(string userName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.GetRepository<AspNetUsers>().GetSingleAsync(
            u => u.UserName == userName,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Saves the user in the table <c>AspNetUsers</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// Always <see cref="IdentityResult.Success"/>.
    /// </returns>
    public async Task<IdentityResult> UpdateAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await this.UpdateUserAsync(user, cancellationToken);

        return IdentityResult.Success;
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

    /// <summary>
    /// Saves the user and adds the claim to the table <c>AspNetUserClaims</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="claim">
    /// The claim.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public async virtual Task AddClaimAsync(AspNetUsers user, Claim claim)
    {
        var userClaim =
            new AspNetUserClaims { UserId = user.Id, ClaimType = claim.Type, ClaimValue = claim.Value };

        await this.UpdateUserAsync(user);

        await this.GetRepository<AspNetUserClaims>().InsertAsync(userClaim, false);
    }

    /// <summary>
    /// Gets the claims of the user from the table <c>AspNetUserClaims</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The claims of the user.
    /// </returns>
    public async virtual Task<IList<Claim>> GetClaimsAsync(AspNetUsers user)
    {
        var claims = await this.GetRepository<AspNetUserClaims>().GetAsync(l => l.UserId == user.Id);

        IList<Claim> result = [.. claims.Select(c => new Claim(c.ClaimType, c.ClaimValue))];
        return result;
    }

    /// <summary>
    /// Deletes the claim (same type and value) of the user from the table <c>AspNetUserClaims</c> and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="claim">
    /// The claim.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public async virtual Task RemoveClaimAsync(AspNetUsers user, Claim claim)
    {
        await this.GetRepository<AspNetUserClaims>().DeleteAsync(
            c => c.UserId == user.Id && c.ClaimValue == claim.Value && c.ClaimType == claim.Type);

        await this.UpdateUserAsync(user);
    }

    /// <summary>
    /// Adds the user to the role (table <c>AspNetUserRoles</c>) and saves the user; nothing happens if no role
    /// has the name (case-insensitive).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="roleName">
    /// The role name.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public async Task AddToRoleAsync(AspNetUsers user, string roleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var role = await this.GetRepository<AspNetRoles>().GetSingleAsync(
                       r => r.Name.ToLower() == roleName.ToLower(),
                       cancellationToken: cancellationToken);

        if (role == null)
        {
            return;
        }

        var newUserRole = new AspNetUserRoles { RoleId = role.Id, UserId = user.Id };

        await this.GetRepository<AspNetUserRoles>().InsertAsync(newUserRole, false, token: cancellationToken);

        await this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Gets the names of the roles the user is in (tables <c>AspNetUserRoles</c> and <c>AspNetRoles</c>).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The role names.
    /// </returns>
    public async Task<IList<string>> GetRolesAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var userRoles = await this.GetRepository<AspNetUserRoles>().GetAsync(
                            r => r.UserId == user.Id,
                            cancellationToken: cancellationToken);

        var rolesSelected = userRoles.Select(r => r.RoleId).AsEnumerable().ToList();

        var roles = await this.GetRepository<AspNetRoles>().GetAsync(
                        r => rolesSelected.Contains(r.Id),
                        cancellationToken: cancellationToken);

        return [.. roles.Select(r => r.Name)];
    }

    /// <summary>
    /// Checks whether the user is in the role (the role name is compared case-insensitive).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="roleName">
    /// The role name.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// <c>true</c> if the user is in the role; <c>false</c> if not or if the role does not exist.
    /// </returns>
    public async Task<bool> IsInRoleAsync(AspNetUsers user, string roleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var role = await this.GetRepository<AspNetRoles>().GetSingleAsync(
                       r => r.Name.ToLower() == roleName.ToLower(),
                       cancellationToken: cancellationToken);

        var isInRole = false;

        if (role != null)
        {
            isInRole = await this.GetRepository<AspNetUserRoles>().CountAsync(r => r.RoleId == role.Id && r.UserId == user.Id) > 0;
        }

        return isInRole;
    }

    /// <summary>
    /// Gets the users in the role (the role name is compared case-insensitive).
    /// </summary>
    /// <param name="roleName">The name of the role whose membership should be returned.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>The users in the role, an empty list if the role does not exist.</returns>
    public async Task<IList<AspNetUsers>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var role = await this.GetRepository<AspNetRoles>().GetSingleAsync(
                       r => r.Name.ToLower() == roleName.ToLower(),
                       cancellationToken: cancellationToken);

        if (role == null)
        {
            return [];
        }

        // only the users of the role are loaded (not the whole users table)
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<AspNetUsers>();

        expression.Join<AspNetUserRoles>((u, r) => r.UserId == u.Id)
            .Where<AspNetUserRoles>(r => r.RoleId == role.Id);

        return await this.GetRepository<AspNetUsers>().DbAccess.ExecuteAsync(
                   db => db.SelectAsync(expression, cancellationToken));
    }

    /// <summary>
    /// Removes the user from the role (table <c>AspNetUserRoles</c>) and saves the user; nothing happens if no
    /// role has the name (case-insensitive).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="roleName">
    /// The role name.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public async Task RemoveFromRoleAsync(AspNetUsers user, string roleName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var role = await this.GetRepository<AspNetRoles>().GetSingleAsync(
                       r => r.Name.ToLower() == roleName.ToLower(),
                       cancellationToken: cancellationToken);

        if (role == null)
        {
            return;
        }

        await this.GetRepository<AspNetUserRoles>().DeleteAsync(
            r => r.UserId == user.Id && r.RoleId == role.Id,
            token: cancellationToken);

        await this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Gets the password hash of the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The password hash.
    /// </returns>
    public Task<string> GetPasswordHashAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PasswordHash);
    }

    /// <summary>
    /// Gets a value indicating whether the user has a password hash.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// <c>true</c> if the user has a password.
    /// </returns>
    public Task<bool> HasPasswordAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PasswordHash.IsSet());
    }

    /// <summary>
    /// Sets the password hash of the user and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="passwordHash">
    /// The password hash.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public Task SetPasswordHashAsync(AspNetUsers user, string passwordHash, CancellationToken cancellationToken)
    {
        user.PasswordHash = passwordHash;

        return this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Gets the security stamp of the user (without creating one).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The security stamp.
    /// </returns>
    public virtual Task<string> GetSecurityStampAsync(AspNetUsers user)
    {
        return Task.FromResult(user.SecurityStamp);
    }

    /// <summary>
    /// Sets the security stamp of the user and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="stamp">
    /// The stamp.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public virtual Task SetSecurityStampAsync(AspNetUsers user, string stamp)
    {
        user.SecurityStamp = stamp;
        return this.UpdateUserAsync(user);
    }

    /// <summary>
    /// Gets the security stamp of the user, users without a stamp (older or migrated accounts) get one.
    /// The stamp is checked against the login cookie, a changed stamp (password, e-mail, 2FA) ends the other logins.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The security stamp.</returns>
    public async Task<string> GetSecurityStampAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        if (!user.SecurityStamp.IsNotSet())
        {
            return user.SecurityStamp;
        }

        user.SecurityStamp = NewSecurityStamp();

        await this.UpdateUserAsync(user, cancellationToken);

        return user.SecurityStamp;
    }

    /// <summary>
    /// Sets the security stamp of the user (saved by the user manager).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="stamp">The stamp.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A completed <see cref="Task"/>.</returns>
    public Task SetSecurityStampAsync(AspNetUsers user, string stamp, CancellationToken cancellationToken)
    {
        user.SecurityStamp = stamp;

        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates a new random security stamp.
    /// </summary>
    /// <returns>The security stamp.</returns>
    public static string NewSecurityStamp()
    {
        return Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(20));
    }

    /// <summary>
    /// Finds the user whose email matches the email (case-insensitive; compared with the column <c>Email</c>).
    /// </summary>
    /// <param name="normalizedEmail">
    /// The email.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The user, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetUsers> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return this.GetRepository<AspNetUsers>().GetSingleAsync(
            u => u.Email.ToLower() == normalizedEmail.ToLower(),
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Gets the email of the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The email.
    /// </returns>
    public Task<string> GetEmailAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.Email);
    }

    /// <summary>
    /// Gets a value indicating whether the email of the user is confirmed.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// <c>true</c> if the email is confirmed.
    /// </returns>
    public Task<bool> GetEmailConfirmedAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.EmailConfirmed);
    }

    /// <summary>
    /// Sets the email of the user and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="email">
    /// The email.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public Task SetEmailAsync(AspNetUsers user, string email, CancellationToken cancellationToken)
    {
        user.Email = email;

        return this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Sets whether the email of the user is confirmed and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="confirmed">
    /// <c>true</c> if the email is confirmed.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public Task SetEmailConfirmedAsync(AspNetUsers user, bool confirmed, CancellationToken cancellationToken)
    {
        user.EmailConfirmed = confirmed;

        return this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Gets the phone number of the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// The phone number.
    /// </returns>
    public Task<string> GetPhoneNumberAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PhoneNumber);
    }

    /// <summary>
    /// Gets a value indicating whether the phone number of the user is confirmed.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// <c>true</c> if the phone number is confirmed.
    /// </returns>
    public Task<bool> GetPhoneNumberConfirmedAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.PhoneNumberConfirmed);
    }

    /// <summary>
    /// Sets the phone number of the user and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="phoneNumber">
    /// The phone number.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public Task SetPhoneNumberAsync(AspNetUsers user, string phoneNumber, CancellationToken cancellationToken)
    {
        user.PhoneNumber = phoneNumber;

        return this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Sets whether the phone number of the user is confirmed and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="confirmed">
    /// <c>true</c> if the phone number is confirmed.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public Task SetPhoneNumberConfirmedAsync(AspNetUsers user, bool confirmed, CancellationToken cancellationToken)
    {
        user.PhoneNumberConfirmed = confirmed;

        return this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Gets a value indicating whether two-factor authentication is enabled for the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// <c>true</c> if two-factor authentication is enabled.
    /// </returns>
    public Task<bool> GetTwoFactorEnabledAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.TwoFactorEnabled);
    }

    /// <summary>
    /// Enables or disables two-factor authentication for the user and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="enabled">
    /// <c>true</c> to enable two-factor authentication.
    /// </param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public Task SetTwoFactorEnabledAsync(AspNetUsers user, bool enabled, CancellationToken cancellationToken)
    {
        user.TwoFactorEnabled = enabled;

        return this.UpdateUserAsync(user, cancellationToken);
    }

    /// <summary>
    /// Gets the number of failed logins of the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The number of failed logins.
    /// </returns>
    public virtual Task<int> GetAccessFailedCountAsync(AspNetUsers user)
    {
        return Task.FromResult(user.AccessFailedCount);
    }

    /// <summary>
    /// Gets a value indicating whether the user can be locked out.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// <c>true</c> if lockout is enabled for the user.
    /// </returns>
    public virtual Task<bool> GetLockoutEnabledAsync(AspNetUsers user)
    {
        return Task.FromResult(user.LockoutEnabled);
    }

    /// <summary>
    /// Gets the end of the lockout of the user (column <c>LockoutEndDateUtc</c>).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The end of the lockout (UTC), or the default <see cref="DateTimeOffset"/> if the user is not locked out.
    /// </returns>
    public virtual Task<DateTimeOffset> GetLockoutEndDateAsync(AspNetUsers user)
    {
        return Task.FromResult(
            user.LockoutEndDateUtc.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(user.LockoutEndDateUtc.Value, DateTimeKind.Utc))
                : new DateTimeOffset());
    }

    /// <summary>
    /// Increments the number of failed logins of the user and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The new number of failed logins.
    /// </returns>
    public async virtual Task<int> IncrementAccessFailedCountAsync(AspNetUsers user)
    {
        user.AccessFailedCount++;

        await this.UpdateUserAsync(user);

        return user.AccessFailedCount;
    }

    /// <summary>
    /// Resets the number of failed logins of the user to 0 and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public virtual Task ResetAccessFailedCountAsync(AspNetUsers user)
    {
        user.AccessFailedCount = 0;
        return this.UpdateUserAsync(user);
    }

    /// <summary>
    /// Sets whether the user can be locked out and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="enabled">
    /// <c>true</c> to enable lockout for the user.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public virtual Task SetLockoutEnabledAsync(AspNetUsers user, bool enabled)
    {
        user.LockoutEnabled = enabled;
        return this.UpdateUserAsync(user);
    }

    /// <summary>
    /// Sets the end of the lockout of the user (column <c>LockoutEndDateUtc</c>) and saves the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="lockoutEnd">
    /// The end of the lockout.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public virtual Task SetLockoutEndDateAsync(AspNetUsers user, DateTimeOffset lockoutEnd)
    {
        user.LockoutEndDateUtc = lockoutEnd.UtcDateTime;
        return this.UpdateUserAsync(user);
    }

    /// <summary>
    /// Gets the user identifier for the specified <paramref name="user" />.
    /// </summary>
    /// <param name="user">The user whose identifier should be retrieved.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>The <see cref="T:System.Threading.Tasks.Task" /> that represents the asynchronous operation, containing the identifier for the specified <paramref name="user" />.</returns>
    public Task<string> GetUserIdAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.Id);
    }

    /// <summary>
    /// Gets the user name for the specified <paramref name="user" />.
    /// </summary>
    /// <param name="user">The user whose name should be retrieved.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>The <see cref="T:System.Threading.Tasks.Task" /> that represents the asynchronous operation, containing the name for the specified <paramref name="user" />.</returns>
    public Task<string> GetUserNameAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.UserName);
    }

    /// <summary>
    /// Gets the normalized user name for the specified <paramref name="user" />; this store returns the
    /// lowercase user name of the column <c>LoweredUserName</c>.
    /// </summary>
    /// <param name="user">The user whose normalized name should be retrieved.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>The normalized user name.</returns>
    public Task<string> GetNormalizedUserNameAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.LoweredUserName);
    }

    /// <summary>
    /// Sets the normalized name of the user object; the value is not stored in the database.
    /// </summary>
    /// <param name="user">The user whose name should be set.</param>
    /// <param name="normalizedName">The normalized name to set.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>A completed <see cref="Task"/>.</returns>
    public Task SetNormalizedUserNameAsync(AspNetUsers user, string normalizedName, CancellationToken cancellationToken)
    {
        user.NormalizedUserName = normalizedName;
        return Task.FromResult(0);
    }

    /// <summary>
    /// Sets the given <paramref name="userName" /> on the user object (it is saved with <see cref="UpdateAsync"/>).
    /// </summary>
    /// <param name="user">The user whose name should be set.</param>
    /// <param name="userName">The user name to set.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>A completed <see cref="Task"/>.</returns>
    public Task SetUserNameAsync(AspNetUsers user, string userName, CancellationToken cancellationToken)
    {
        user.UserName = userName;
        return Task.FromResult(0);
    }

    /// <summary>
    /// Gets the normalized email for the specified <paramref name="user" />; this store returns the
    /// lowercase email of the column <c>LoweredEmail</c>.
    /// </summary>
    /// <param name="user">The user whose email address to retrieve.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>The normalized email.</returns>
    public Task<string> GetNormalizedEmailAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        return Task.FromResult(user.LoweredEmail);
    }

    /// <summary>
    /// Sets the normalized email of the user object; the value is not stored in the database.
    /// </summary>
    /// <param name="user">The user whose email address to set.</param>
    /// <param name="normalizedEmail">The normalized email to set for the specified <paramref name="user" />.</param>
    /// <param name="cancellationToken">The <see cref="T:System.Threading.CancellationToken" /> used to propagate notifications that the operation should be canceled.</param>
    /// <returns>A completed <see cref="Task"/>.</returns>
    public Task SetNormalizedEmailAsync(AspNetUsers user, string normalizedEmail, CancellationToken cancellationToken)
    {
        user.NormalizedEmail = normalizedEmail;
        return Task.FromResult(0);
    }

    /// <summary>
    /// Saves the user in the table <c>AspNetUsers</c>.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="cancellationToken">
    /// The cancellation token.
    /// </param>
    /// <returns>
    /// The number of updated rows.
    /// </returns>
    private Task<int> UpdateUserAsync(AspNetUsers user, CancellationToken cancellationToken = default)
    {
        return this.GetRepository<AspNetUsers>().UpdateAsync(user, token: cancellationToken);
    }
}