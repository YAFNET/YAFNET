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

namespace YAF.Types.Interfaces.Identity;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using YAF.Types.Exceptions;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects.Model;

/// <summary>
/// Manages the ASP.NET Identity users and their forum users (find, create, approve, delete, sign in).
/// </summary>
public interface IAspNetUsersHelper
{
    /// <summary>
    /// Gets the identity users as a query.
    /// </summary>
    IQueryable<AspNetUsers> Users { get; }

    /// <summary>Gets the password hasher that hashes and verifies the passwords.</summary>
    IPasswordHasher<AspNetUsers> PasswordHasher { get; }

    /// <summary>
    /// Enables the two-factor authentication of the user and saves the key; the other logins of the user end.
    /// </summary>
    /// <param name="aspNetUser">The ASP net user.</param>
    /// <param name="twoFactorKey">The two factor key.</param>
    /// <returns>A task that completes when the user is saved.</returns>
    Task SetTwoFactorEnabledAsync(AspNetUsers aspNetUser, string twoFactorKey);

    /// <summary>
    /// Disables the two-factor authentication of the user and removes the key; the other logins of the user end.
    /// </summary>
    /// <param name="aspNetUser">The ASP net user.</param>
    /// <param name="twoFactorKey">Not used.</param>
    /// <returns>A task that completes when the user is saved.</returns>
    Task SetTwoFactorDisabledAsync(AspNetUsers aspNetUser, string twoFactorKey);

    /// <summary>
    /// Gets the guest user of the board (cached).
    /// </summary>
    /// <param name="boardId">
    ///     The board Id.
    /// </param>
    /// <exception cref="NoValidGuestUserForBoardException">
    /// The board has no guest user.
    /// </exception>
    /// <returns>
    /// The guest user.
    /// </returns>
    User GuestUser(int boardId);

    /// <summary>
    /// Gets the guest user of the board (cached).
    /// </summary>
    /// <param name="boardId">
    ///     The board Id.
    /// </param>
    /// <exception cref="NoValidGuestUserForBoardException">
    /// The board has no guest user.
    /// </exception>
    /// <returns>
    /// The guest user.
    /// </returns>
    Task<User> GuestUserAsync(int boardId);

    /// <summary>
    /// For the admin function: approve all users. Approves all
    /// users of the board waiting for approval (not the deleted ones)
    /// </summary>
    /// <param name="boardId">The board.</param>
    Task ApproveAllAsync(int boardId);

    /// <summary>
    /// Approves the user (the identity user and the forum user) and deletes the pending email verification.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>
    /// <c>true</c> if the user was approved, <c>false</c> if the user or the identity user does not exist.
    /// </returns>
    Task<bool> ApproveUserAsync(int userId);

    /// <summary>
    /// Deletes the unapproved users of the board that were created before the cutoff (not the guest and the host admins).
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="createdCutoff">
    ///     The users created before this time are deleted.
    /// </param>
    Task DeleteAllUnapprovedAsync(int boardId, DateTime createdCutoff);

    /// <summary>
    /// Locks the accounts of the approved users of the board who have not visited the forum since the cutoff: they are
    /// unapproved and marked as deleted, their logins end. Admins and the current user are not locked.
    /// </summary>
    /// <param name="createdCutoff">
    ///     The users whose last visit is before this time are locked.
    /// </param>
    /// <returns>
    ///     The number of locked accounts.
    /// </returns>
    Task<int> LockInactiveAccountsAsync(DateTime createdCutoff);

    /// <summary>
    /// Deletes the user (the forum user, the identity user, the albums and the uploaded avatar).
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="isBotAutoDelete">If set to <c>true</c> the log entry says that the spam check deleted the user.</param>
    /// <returns>
    /// <c>true</c> if the user was deleted, <c>false</c> if the user does not exist.
    /// </returns>
    Task<bool> DeleteUserAsync(int userId, bool isBotAutoDelete = false);

    /// <summary>
    /// Deletes the user with the albums and all messages, and bans the user (when the board setting
    /// <c>BanBotIpOnDetection</c> is on); used for spam bots.
    /// </summary>
    /// <param name="user">The board user.</param>
    /// <param name="aspNetUser">The identity user.</param>
    /// <param name="userIpAddress">The user's IP address.</param>
    /// <returns>
    /// <c>true</c> if the user was deleted, <c>false</c> for the guest user or a missing user.
    /// </returns>
    Task<bool> DeleteAndBanUserAsync(User user, AspNetUsers aspNetUser, string userIpAddress);

    /// <summary>
    /// Finds the identity users with the email address.
    /// </summary>
    /// <param name="email">
    /// The email.
    /// </param>
    /// <returns>
    /// The users found.
    /// </returns>
    IQueryable<AspNetUsers> FindUsersByEmail(string email);

    /// <summary>
    /// Finds the identity users with the user name.
    /// </summary>
    /// <param name="username">
    /// The username.
    /// </param>
    /// <returns>
    /// The users found.
    /// </returns>
    IQueryable<AspNetUsers> FindUsersByName(string username);

    /// <summary>
    /// Gets all identity users.
    /// </summary>
    /// <returns>
    /// The users as a query.
    /// </returns>
    IQueryable<AspNetUsers> GetAllUsers();

    /// <summary>
    /// Gets the identity user of the forum user.
    /// </summary>
    /// <param name="userId">
    ///     The forum user id.
    /// </param>
    /// <returns>
    /// The identity user, or <c>null</c> when the forum user has none.
    /// </returns>
    Task<AspNetUsers> GetMembershipUserByIdAsync(int userId);

    /// <summary>
    /// Gets the identity user of the current request.
    /// </summary>
    /// <returns>
    /// The signed in user, or <c>null</c> when the request is not authenticated.
    /// </returns>
    AspNetUsers GetUser();

    /// <summary>
    /// Gets the identity user of the current request.
    /// </summary>
    /// <returns>
    /// The signed in user, or <c>null</c> when the request is not authenticated.
    /// </returns>
    Task<AspNetUsers> GetUserAsync();

    /// <summary>
    /// Gets the identity user with the id.
    /// </summary>
    /// <param name="providerKey">The id of the identity user (the <c>ProviderUserKey</c> of the forum user).</param>
    /// <returns>
    /// The user, or <c>null</c> when not found.
    /// </returns>
    Task<AspNetUsers> GetUserAsync(object providerKey);

    /// <summary>
    /// Gets the identity user with the user name.
    /// </summary>
    /// <param name="username">The username.</param>
    /// <returns>
    /// The user, or <c>null</c> when not found.
    /// </returns>
    Task<AspNetUsers> GetUserByNameAsync(string username);

    /// <summary>
    /// Gets the identity user with the email address.
    /// </summary>
    /// <param name="email">
    ///     The email.
    /// </param>
    /// <returns>
    /// The user, or <c>null</c> when not found.
    /// </returns>
    Task<AspNetUsers> GetUserByEmailAsync(string email);

    /// <summary>
    /// Gets the forum user of the identity user.
    /// </summary>
    /// <param name="providerUserKey">The provider user key (the id of the identity user).</param>
    /// <param name="currentBoard">
    ///     Get user from Current board, or all boards
    /// </param>
    /// <returns>
    /// The forum user, or <c>null</c> when not found.
    /// </returns>
    Task<User> GetUserFromProviderUserKeyAsync(string providerUserKey, bool currentBoard = true);

    /// <summary>
    /// Gets the provider user key (the id of the identity user) of the forum user.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <returns>
    /// The provider user key.
    /// </returns>
    string GetUserProviderKeyFromUserId(int userId);

    /// <summary>
    /// Checks if the user id is the id of the guest user of the current board.
    /// </summary>
    /// <param name="userId">
    /// ID of user to lookup
    /// </param>
    /// <returns>
    /// <c>true</c> if the user id is the guest user.
    /// </returns>
    bool IsGuestUser(int userId);

    /// <summary>
    /// Changes the email address of the user, in the identity user and in the forum user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="newEmail">
    ///     The new email.
    /// </param>
    /// <returns>
    /// Always <c>true</c>.
    /// </returns>
    Task<bool> UpdateEmailAsync(AspNetUsers user, string newEmail);

    /// <summary>
    /// Checks if an identity user with the user name exists, or (when <paramref name="userName"/> is <c>null</c>)
    /// with the email address.
    /// </summary>
    /// <param name="userName">Name of the user.</param>
    /// <param name="email">The email.</param>
    /// <returns>
    /// <c>true</c> if the user exists.
    /// </returns>
    bool UserExists(string userName, string email);

    /// <summary>
    /// Signs the current user out.
    /// </summary>
    Task SignOutAsync();

    /// <summary>
    /// Signs the user in, resets the failed logins and the lockout of the user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="isPersistent">
    ///     If set to <c>true</c> the login cookie is kept for a month.
    /// </param>
    /// <returns>
    /// The redirect to the forum start page.
    /// </returns>
    Task<IActionResult> SignInAsync(AspNetUsers user, bool isPersistent = true);

    /// <summary>
    /// Signs the user in after a login with an external provider, resets the failed logins and the lockout of the user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The redirect to the forum start page, or to the login page when there is no external login info.
    /// </returns>
    Task<IActionResult> SignInExternalAsync(AspNetUsers user);

    /// <summary>
    /// Gets the roles of the user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The role names.
    /// </returns>
    Task<IList<string>> GetUserRolesAsync(AspNetUsers user);

    /// <summary>
    /// Checks if the user is in the role.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="role">
    ///     The role.
    /// </param>
    /// <returns>
    /// <c>true</c> if the user is in the role.
    /// </returns>
    Task<bool> IsUserInRoleAsync(AspNetUsers user, string role);

    /// <summary>
    /// Adds the user to the role.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="roleName">
    /// The role Name.
    /// </param>
    void AddToRole(AspNetUsers user, string roleName);

    /// <summary>
    /// Removes the user from the role.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="role">
    ///     The role.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    Task<IdentityResult> RemoveUserFromRoleAsync(AspNetUsers user, string role);

    /// <summary>
    /// Creates the identity user with the password.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="password">
    ///     The password.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    Task<IdentityResult> CreateUserAsync(AspNetUsers user, string password);

    /// <summary>
    /// Saves the identity user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    Task<IdentityResult> UpdateUserAsync(AspNetUsers user);

    /// <summary>
    /// Confirms the email of the user with the confirmation token.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="token">
    ///     The token.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    Task<IdentityResult> ConfirmUserEmailAsync(AspNetUsers user, string token);

    /// <summary>
    /// Generates a password reset token for the user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The token.
    /// </returns>
    Task<string> GeneratePasswordResetTokenAsync(AspNetUsers user);

    /// <summary>
    /// Resets the password of the user with a password reset token.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="token">
    ///     The token.
    /// </param>
    /// <param name="newPassword">
    ///     The new Password.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    Task<IdentityResult> ResetPasswordAsync(AspNetUsers user, string token, string newPassword);

    /// <summary>
    /// Generates an email confirmation token for the user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The token.
    /// </returns>
    Task<string> GenerateEmailConfirmationResetTokenAsync(AspNetUsers user);

    /// <summary>
    /// Changes the password of the user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="currentPassword">
    ///     The current Password.
    /// </param>
    /// <param name="newPassword">
    ///     The new Password.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    Task<IdentityResult> ChangePasswordAsync(AspNetUsers user, string currentPassword, string newPassword);

    /// <summary>
    /// Finds the identity user of a login name: the email address, the user name or (when the board setting
    /// <c>EnableDisplayName</c> is on) the display name.
    /// </summary>
    /// <param name="userName">
    ///     The user Name.
    /// </param>
    /// <returns>
    /// The user, or <c>null</c> when not found.
    /// </returns>
    Task<AspNetUsers> ValidateUserAsync(string userName);

    /// <summary>
    /// Gets the forum user with the identity user, the rank and the access.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="boardId">The board identifier, or <c>null</c> for the current board.</param>
    /// <param name="includeNonApproved">If set to <c>true</c> an unapproved user is found too.</param>
    /// <returns>The user, the identity user (an empty one when the user has none), the rank and the access, or
    /// <c>null</c> when not found.</returns>
    public Task<Tuple<User, AspNetUsers, Rank, VAccess>> GetBoardUserAsync(int userId,
        int? boardId = null,
        bool includeNonApproved = false);

    /// <summary>
    /// Gets one page of the users of the board (Admin &gt; Users), filtered.
    /// </summary>
    /// <param name="boardId">The board identifier.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="name">The name.</param>
    /// <param name="email">The email.</param>
    /// <param name="joinedDate">The joined date.</param>
    /// <param name="onlySuspended">If set to <c>true</c> only the suspended users are returned.</param>
    /// <param name="groupId">The group identifier.</param>
    /// <param name="rankId">The rank identifier.</param>
    /// <param name="includeGuests">Include the guest users.</param>
    /// <param name="includeNonApproved">Include the users that are not approved (Admin > Users).</param>
    /// <returns>
    /// The users of the page.
    /// </returns>
    public List<PagedUser> GetUsersPaged(
        int? boardId,
        int pageIndex,
        int pageSize,
        string name,
        string email,
        DateTime? joinedDate,
        bool onlySuspended,
        int? groupId,
        int? rankId,
        bool includeGuests = true,
        bool includeNonApproved = false);

    /// <summary>
    /// Gets one page of the members list (approved users, without guests and deleted users), filtered and sorted.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="groupId">
    /// The group id.
    /// </param>
    /// <param name="rankId">
    /// The rank id.
    /// </param>
    /// <param name="startLetter">
    /// The first letter of the name; <c>#</c> for the names that start with none of the letters of the character set
    /// of the language (e.g. a digit); or <see cref="char.MinValue"/> for no letter filter (all members).
    /// </param>
    /// <param name="name">
    /// The text the user name or display name contains (only used without <paramref name="startLetter"/>).
    /// </param>
    /// <param name="pageIndex">
    /// The page index.
    /// </param>
    /// <param name="pageSize">
    /// The page size.
    /// </param>
    /// <param name="sortName">
    /// Sort by name: <c>1</c> ascending, <c>2</c> descending, <c>null</c> or <c>0</c> not.
    /// </param>
    /// <param name="sortRank">
    /// Sort by rank: <c>1</c> ascending, <c>2</c> descending, <c>null</c> or <c>0</c> not.
    /// </param>
    /// <param name="sortJoined">
    /// Sort by the join date: <c>1</c> ascending, <c>2</c> descending, <c>null</c> or <c>0</c> not.
    /// </param>
    /// <param name="sortPosts">
    /// Sort by the number of posts: <c>1</c> ascending, <c>2</c> descending, <c>null</c> or <c>0</c> not.
    /// </param>
    /// <param name="sortLastVisit">
    /// Sort by the last visit: <c>1</c> ascending, <c>2</c> descending, <c>null</c> or <c>0</c> not.
    /// </param>
    /// <param name="numPosts">
    /// The number of posts to filter by, or <c>null</c> for no filter.
    /// </param>
    /// <param name="numPostCompare">
    /// How the number of posts is compared: <c>1</c> equal, <c>2</c> less or equal, <c>3</c> greater or equal.
    /// </param>
    /// <returns>
    /// The users of the page.
    /// </returns>
    public List<PagedUser> ListMembersPaged(
        int? boardId,
        int? groupId,
        int? rankId,
        char startLetter,
        string name,
        int pageIndex,
        int pageSize,
        int? sortName,
        int? sortRank,
        int? sortJoined,
        int? sortPosts,
        int? sortLastVisit,
        int? numPosts,
        int numPostCompare);

    /// <summary>
    /// Creates the missing forum users of all identity users (with an email address).
    /// </summary>
    Task ImportAllMembershipUsersAsync();
}