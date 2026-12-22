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

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using YAF.Core.Membership;

/// <summary>
/// The user manager of ASP.NET Core Identity for the members of the forum (table <c>AspNetUsers</c>),
/// stored through the <see cref="UserStore"/>; passwords are hashed with the <see cref="SQLPasswordHasher"/>.
/// </summary>
public class AspNetUsersManager : UserManager<AspNetUsers>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsersManager"/> class.
    /// </summary>
    /// <param name="store">
    /// The store.
    /// </param>
    /// <param name="optionsAccessor">
    /// The options Accessor.
    /// </param>
    /// <param name="passwordHasher">
    /// The password Hasher (not used, the manager always uses a <see cref="SQLPasswordHasher"/>).
    /// </param>
    /// <param name="userValidators">
    /// The user Validators.
    /// </param>
    /// <param name="passwordValidators">
    /// The password Validators.
    /// </param>
    /// <param name="keyNormalizer">
    /// The key Normalizer.
    /// </param>
    /// <param name="errors">
    /// The errors.
    /// </param>
    /// <param name="services">
    /// The services.
    /// </param>
    /// <param name="logger">
    /// The logger of ASP.NET Core Identity (its category, its entries are no entries of the forum event log).
    /// </param>
    public AspNetUsersManager(
        IUserStore<AspNetUsers> store,
        IOptions<IdentityOptions> optionsAccessor,
        IPasswordHasher<AspNetUsers> passwordHasher,
        IEnumerable<IUserValidator<AspNetUsers>> userValidators,
        IEnumerable<IPasswordValidator<AspNetUsers>> passwordValidators,
        ILookupNormalizer keyNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
            // the category of ASP.NET Core Identity: its entries (e.g. an invalid password) are no entries of the forum
            // event log, which writes the entries of the YAF namespace
#pragma warning disable S6672
            ILogger<UserManager<AspNetUsers>> logger)
#pragma warning restore S6672
        : base(
            store,
            optionsAccessor,
            passwordHasher,
            userValidators,
            passwordValidators,
            keyNormalizer,
            errors,
            services,
            logger)
    {
        this.PasswordHasher = new SQLPasswordHasher();
    }

    /// <summary>
    /// Gets all users of the store.
    /// </summary>
    public virtual IQueryable<AspNetUsers> AspNetUsers => base.Users;

    /// <summary>
    /// Removes a user from a role.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="role">
    /// The role name.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> RemoveUserFromRoleAsync(AspNetUsers user, string role)
    {
        return this.RemoveFromRoleAsync(user, role);
    }

    /// <summary>
    /// Deletes a user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> DeleteUserAsync(AspNetUsers user)
    {
        return this.DeleteAsync(user);
    }

    /// <summary>
    /// Finds a user by id.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <returns>
    /// The user, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetUsers> FindUserByIdAsync(string userId)
    {
        return this.FindByIdAsync(userId);
    }

    /// <summary>
    /// Gets the names of the roles the user is in.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The role names.
    /// </returns>
    public Task<IList<string>> GetUserRolesAsync(AspNetUsers user)
    {
        return this.GetRolesAsync(user);
    }

    /// <summary>
    /// Checks whether the user is in the role.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="role">
    /// The role name.
    /// </param>
    /// <returns>
    /// <c>true</c> if the user is in the role.
    /// </returns>
    public Task<bool> IsUserInRoleAsync(AspNetUsers user, string role)
    {
        return this.IsInRoleAsync(user, role);
    }

    /// <summary>
    /// Adds a user to a role (blocks until it is done).
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="roleName">
    /// The role Name.
    /// </param>
    public void AddToRole(AspNetUsers user, string roleName)
    {
        // ASP.NET Core has no synchronization context, blocking here does not dead lock
        this.AddToRoleAsync(user, roleName).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Creates a user with the given password.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="password">
    /// The password.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> CreateUserAsync(AspNetUsers user, string password)
    {
        return this.CreateAsync(user, password);
    }

    /// <summary>
    /// Updates a user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> UpdateUsrAsync(AspNetUsers user)
    {
        return this.UpdateAsync(user);
    }

    /// <summary>
    /// Confirms the user's email with the confirmation token.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="token">
    /// The email confirmation token.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> ConfirmUserEmailAsync(AspNetUsers user, string token)
    {
        return this.ConfirmEmailAsync(user, token);
    }

    /// <summary>
    /// Finds a user by user name (case insensitive).
    /// </summary>
    /// <param name="userName">
    /// The user name.
    /// </param>
    /// <returns>
    /// The user, or <c>null</c> if it was not found.
    /// </returns>
    public async Task<AspNetUsers> FindUserByNameAsync(string userName)
    {
        // the name of a sign-in (every request) is the stored name: it is found with the index of the user names,
        // the case insensitive search of the store reads all users
        if (userName != null && this.Store is UserStore store
                             && await store.FindByExactNameAsync(userName, this.CancellationToken) is { } user)
        {
            return user;
        }

        return await this.FindByNameAsync(userName);
    }

    /// <summary>
    /// Finds a user by email address.
    /// </summary>
    /// <param name="email">
    /// The email.
    /// </param>
    /// <returns>
    /// The user, or <c>null</c> if it was not found.
    /// </returns>
    public Task<AspNetUsers> FindUserByEmailAsync(string email)
    {
        return this.FindByEmailAsync(email);
    }

    /// <summary>
    /// Generates a password reset token for the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The password reset token.
    /// </returns>
    public Task<string> GeneratePasswordResTokenAsync(AspNetUsers user)
    {
        return this.GeneratePasswordResetTokenAsync(user);
    }

    /// <summary>
    /// Resets a user's password using a password reset token.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="token">
    /// The password reset token.
    /// </param>
    /// <param name="newPassword">
    /// The new Password.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> ResetUserPasswordAsync(AspNetUsers user, string token, string newPassword)
    {
        return this.ResetPasswordAsync(user, token, newPassword);
    }

    /// <summary>
    /// Generates an email confirmation token for the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The email confirmation token.
    /// </returns>
    public Task<string> GenerateEmailConfirmationResTokenAsync(AspNetUsers user)
    {
        return this.GenerateEmailConfirmationTokenAsync(user);
    }

    /// <summary>
    /// Changes the password of a user after checking the current password.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="currentPassword">
    /// The current Password.
    /// </param>
    /// <param name="newPassword">
    /// The new Password.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> ChangeUserPasswordAsync(AspNetUsers user, string currentPassword, string newPassword)
    {
        return this.ChangePasswordAsync(user, currentPassword, newPassword);
    }

    /// <summary>
    /// Adds an external login (e.g. Google, Facebook) to the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="login">
    /// The external login.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> AddUserLoginAsync(AspNetUsers user, UserLoginInfo login)
    {
        return this.AddLoginAsync(user, login);
    }
}