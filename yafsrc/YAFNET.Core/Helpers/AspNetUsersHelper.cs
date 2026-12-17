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

using Microsoft.AspNetCore.Authentication;

namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq.Expressions;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

using YAF.Core.Identity;
using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// Manages the ASP.NET Identity users of the forum and keeps them in sync with the forum users: sign in, approve,
/// delete, lock, password and email operations, and the paged user lists.
/// </summary>
public class AspNetUsersHelper : IAspNetUsersHelper, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsersHelper"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public AspNetUsersHelper(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; protected set; }

    /// <summary>
    /// Gets the identity users.
    /// </summary>
    public IQueryable<AspNetUsers> Users => this.Get<AspNetUsersManager>().AspNetUsers;

    /// <summary>Gets the password hasher, used to hash/verify passwords.</summary>
    public IPasswordHasher<AspNetUsers> PasswordHasher => this.Get<AspNetUsersManager>().PasswordHasher;

    /// <summary>
    /// Enables 2FA for the ASP net user with the key of the authenticator app. The other logins of the user end.
    /// </summary>
    /// <param name="aspNetUser">The ASP net user.</param>
    /// <param name="twoFactorKey">The two factor key.</param>
    /// <returns>A task.</returns>
    public Task SetTwoFactorEnabledAsync(AspNetUsers aspNetUser, string twoFactorKey)
    {
        aspNetUser.TwoFactorEnabled = true;

        aspNetUser.MobilePIN = twoFactorKey;

        // the other logins of the user end
        aspNetUser.SecurityStamp = UserStore.NewSecurityStamp();

        return this.Get<AspNetUsersManager>().UpdateUsrAsync(aspNetUser);
    }

    /// <summary>
    /// Disables 2FA for the ASP net user and removes the key. The other logins of the user end.
    /// </summary>
    /// <param name="aspNetUser">The ASP net user.</param>
    /// <param name="twoFactorKey">Not used.</param>
    /// <returns>A task.</returns>
    public Task SetTwoFactorDisabledAsync(AspNetUsers aspNetUser, string twoFactorKey)
    {
        aspNetUser.TwoFactorEnabled = false;

        aspNetUser.MobilePIN = string.Empty;

        // the other logins of the user end
        aspNetUser.SecurityStamp = UserStore.NewSecurityStamp();

        return this.Get<AspNetUsersManager>().UpdateUsrAsync(aspNetUser);
    }

    /// <summary>
    /// Gets the guest user for the current board.
    /// </summary>
    /// <param name="boardId">
    ///     The board Id.
    /// </param>
    /// <exception cref="NoValidGuestUserForBoardException">
    /// No Valid Guest User Exception
    /// </exception>
    /// <returns>
    /// The guest user (cached).
    /// </returns>
    public User GuestUser(int boardId)
    {
        var guestUser = this.Get<IDataCache>().GetOrSet(
            Constants.Cache.GuestUser, () =>
            {
                var guest = this.GetRepository<User>().Get(u => u.BoardID == boardId && (u.Flags & 4) == 4);

                var guestUser = guest.FirstOrDefault() ?? throw new NoValidGuestUserForBoardException(
                    $"""
                     Could not locate the guest user for the board id {BoardContext.Current.PageBoardID}.
                                                               You might have deleted the guest group or removed the guest user.
                     """);
                if (guest.Count > 1)
                {
                    throw new ArgumentException(
                        $"Found {guest.Count} possible guest users. There should be one and only one user marked as guest.");
                }

                return guestUser;
            });

        return guestUser;
    }

    /// <summary>
    /// Gets the guest user for the current board.
    /// </summary>
    /// <param name="boardId">
    ///     The board Id.
    /// </param>
    /// <exception cref="NoValidGuestUserForBoardException">
    /// No Valid Guest User Exception
    /// </exception>
    /// <returns>
    /// The guest user (cached).
    /// </returns>
    public async Task<User> GuestUserAsync(int boardId)
    {
        var guestUser = await this.Get<IDataCache>().GetOrSetAsync(
            Constants.Cache.GuestUser, async () =>
                {
                    var guest = await this.GetRepository<User>().GetAsync(u => u.BoardID == boardId && (u.Flags & 4) == 4);

                    var guestUser = guest.FirstOrDefault() ?? throw new NoValidGuestUserForBoardException(
                                        $"""
                                         Could not locate the guest user for the board id {BoardContext.Current.PageBoardID}.
                                                                                   You might have deleted the guest group or removed the guest user.
                                         """);
                    if (guest.Count > 1)
                    {
                        throw new ArgumentException(
                            $"Found {guest.Count} possible guest users. There should be one and only one user marked as guest.");
                    }

                    return guestUser;
                });

        return guestUser;
    }

    /// <summary>
    /// For the admin function: approve all users. Approves all
    /// users of the board waiting for approval (not deleted ones).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <returns>A task.</returns>
    public async Task ApproveAllAsync(int boardId)
    {
        // the users listed as not approved on the admin page: of this board and not deleted
        // (disabled accounts stay disabled)
        var users = await this.GetRepository<User>().GetUnApprovedUsersAsync(boardId);

        foreach (var user in users)
        {
            await this.ApproveUserAsync(user.ID);
        }
    }

    /// <summary>
    /// Approves the user: the identity user and the forum user, and removes the pending email check.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>
    /// <see langword="true"/> if the user was approved, <see langword="false"/> if the user or its identity
    /// does not exist.
    /// </returns>
    public async Task<bool> ApproveUserAsync(int userId)
    {
        var yafUser = await this.GetRepository<User>().GetByIdAsync(userId);

        if (yafUser?.ProviderUserKey == null)
        {
            return false;
        }

        var user = await this.Get<IAspNetUsersHelper>().GetUserAsync(yafUser.ProviderUserKey);

        if (user is null)
        {
            // a forum user without identity can't log in
            return false;
        }

        if (!user.IsApproved)
        {
            user.IsApproved = true;
        }

        await this.Get<AspNetUsersManager>().UpdateUsrAsync(user);

        await this.GetRepository<User>().ApproveAsync(yafUser);

        var checkEmail = await this.GetRepository<CheckEmail>().GetSingleAsync(m => m.UserID == userId);

        if (checkEmail != null)
        {
            await this.GetRepository<CheckEmail>().DeleteByIdAsync(checkEmail.ID);
        }

        return true;
    }

    /// <summary>
    /// Deletes all Unapproved Users of the board that registered before the cut off date (not the guest and the
    /// host admins).
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="createdCutoff">
    ///     The created cutoff.
    /// </param>
    /// <returns>A task.</returns>
    public async Task DeleteAllUnapprovedAsync(int boardId, DateTime createdCutoff)
    {
        // the users listed as not approved on the admin page: of this board and not deleted
        var users = await this.GetRepository<User>().GetUnApprovedUsersAsync(boardId);

        foreach (var user in users.Where(u => !u.UserFlags.IsGuest && !u.UserFlags.IsHostAdmin))
        {
            var identity = user.ProviderUserKey.IsSet() ? await this.GetUserAsync(user.ProviderUserKey) : null;

            if ((identity?.CreateDate ?? user.Joined) >= createdCutoff)
            {
                continue;
            }

            await this.DeleteUserAsync(user.ID);
        }
    }

    /// <summary>
    /// Deactivates the approved accounts of the board whose last visit is before the cut off date: they are
    /// unapproved and marked as deleted, their logins end. Admins, the guest and the current user are never
    /// locked.
    /// </summary>
    /// <param name="createdCutoff">
    ///     The last visit cut off date.
    /// </param>
    /// <returns>
    ///     The number of locked accounts.
    /// </returns>
    public async Task<int> LockInactiveAccountsAsync(DateTime createdCutoff)
    {
        var allUsers = await this.GetRepository<User>().GetByBoardIdAsync();

        // admins (host admins and members of admin groups) and the current user are never locked
        var adminGroups = (await this.GetRepository<Group>().GetByBoardIdAsync())
            .Where(g => g.GroupFlags.IsAdmin).Select(g => g.ID).ToList();

        var admins = (await this.GetRepository<UserGroup>().GetAsync(ug => adminGroups.Contains(ug.GroupID)))
            .Select(ug => ug.UserID).ToHashSet();

        admins.Add(BoardContext.Current.PageUserID);

        var inactiveUsers = allUsers.Where(user => (user.Flags & 4) != 4 && (user.Flags & 2) == 2 && (user.Flags & 32) != 32 && (user.Flags & 1) != 1
                                                   && !admins.Contains(user.ID) && user.LastVisit < createdCutoff).ToList();

        // iterate through each one...
        foreach (var user in inactiveUsers)
        {
            var aspNetUser = user.ProviderUserKey.IsSet()
                                 ? await this.Get<AspNetUsersManager>().FindUserByIdAsync(user.ProviderUserKey)
                                 : null;

            if (aspNetUser is not null)
            {
                // the login checks the identity, a new security stamp ends the existing logins
                aspNetUser.IsApproved = false;
                aspNetUser.SecurityStamp = UserStore.NewSecurityStamp();

                await this.Get<AspNetUsersManager>().UpdateUsrAsync(aspNetUser);
            }

            var flags = user.UserFlags;

            // Set user to un-approve...
            flags.IsApproved = false;
            flags.IsDeleted = true;

            await this.GetRepository<User>().UpdateOnlyAsync(
                () => new User
                          {
                              Flags = flags.BitValue
                          },
                u => u.ID == user.ID);
        }

        return inactiveUsers.Count;
    }

    /// <summary>
    /// Deletes the user: the albums, the uploaded avatar, the identity user and the forum user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="isBotAutoDelete">If set to <c>true</c> the spam check deleted the user (for the log entry).</param>
    /// <returns>
    /// <see langword="true"/> if the user was deleted, <see langword="false"/> if the user does not exist.
    /// </returns>
    public async Task<bool> DeleteUserAsync(int userId, bool isBotAutoDelete = false)
    {
        var user = await this.GetRepository<User>().GetByIdAsync(userId);

        if (user == null)
        {
            return false;
        }

        var webRootPath = this.Get<IWebHostEnvironment>().WebRootPath;

        // Delete the images/albums both from database and physically.
        var uploadFolderPath = Path.Combine(webRootPath, this.Get<BoardFolders>().Uploads);

        var dt = this.GetRepository<UserAlbum>().ListByUser(userId);

        foreach (var album in dt)
        {
            await this.Get<IAlbum>().AlbumDeleteAsync(uploadFolderPath, album.ID, userId);
        }

        // Check if there are any avatar images in the uploads folder
        if (!this.Get<BoardSettings>().UseFileTable && this.Get<BoardSettings>().AvatarUpload)
        {
            var imageExtensions = StaticDataHelper.ImageFormats;

            imageExtensions.ForEach(
                extension =>
                    {
                        if (File.Exists(Path.Combine(uploadFolderPath, $"{userId}.{extension}")))
                        {
                            File.Delete(Path.Combine(uploadFolderPath, $"{userId}.{extension}"));
                        }
                    });
        }

        var aspNetUser = await this.Get<IAspNetUsersHelper>().GetUserAsync(user.ProviderUserKey);

        if (aspNetUser != null)
        {
            await this.Get<AspNetUsersManager>().DeleteUserAsync(aspNetUser);
        }

        await this.GetRepository<User>().DeleteAsync(user);

        if (this.Get<BoardSettings>().LogUserDeleted)
        {
            this.Get<ILogger<AspNetUsersHelper>>().UserDeleted(
                BoardContext.Current.PageUser.ID,
                $"User {user.DisplayOrUserName()} was deleted by {(isBotAutoDelete ? "the automatic spam check system" : BoardContext.Current.PageUser.DisplayOrUserName())}.");
        }

        return true;
    }

    /// <summary>
    /// Deletes a spam bot: bans the user (when the board setting <c>BanBotIpOnDetection</c> is on), deletes the
    /// albums, the posts, the identity user and the forum user, and signs out the current user if it is the deleted
    /// one.
    /// </summary>
    /// <param name="user">The board user.</param>
    /// <param name="aspNetUser">The MemberShip User.</param>
    /// <param name="userIpAddress">The user's IP address.</param>
    /// <returns>
    /// <see langword="true"/> if the user was deleted, <see langword="false"/> for the guest or a missing user.
    /// </returns>
    public async Task<bool> DeleteAndBanUserAsync(User user, AspNetUsers aspNetUser, string userIpAddress)
    {
        // never delete the guest account (that would delete the posts of all guests)
        if (user is null || aspNetUser is null || user.UserFlags.IsGuest
            || user.ID == BoardContext.Current.GuestUserID)
        {
            return false;
        }

        // Update Anti SPAM Stats
        this.GetRepository<Registry>().IncrementBannedUsers();

        // Ban IP ?
        if (this.Get<BoardSettings>().BanBotIpOnDetection)
        {
            this.Get<IRaiseEvent>().Raise(new BanUserEvent(user.ID, aspNetUser.UserName, user.Email, userIpAddress));
        }

        var webRootPath = this.Get<IWebHostEnvironment>().WebRootPath;

        // Delete the images/albums both from database and physically.
        var uploadDir = Path.Combine(webRootPath, this.Get<BoardFolders>().Uploads);

        var dt = this.GetRepository<UserAlbum>().ListByUser(user.ID);

        foreach (var album in dt)
        {
            await this.Get<IAlbum>().AlbumDeleteAsync(uploadDir, album.ID, user.ID);
        }

        // delete posts...
        var messages = this.GetRepository<Message>().GetAllUserMessages(user.ID).Distinct()
            .ToList();

        foreach (var x in messages)
        {
            await this.GetRepository<Message>().DeleteAsync(
                x.Topic.ForumID,
                x.TopicID,
                x,
                true,
                string.Empty,
                true,
                true);
        }

        await this.Get<AspNetUsersManager>().DeleteUserAsync(aspNetUser);
        await this.GetRepository<User>().DeleteAsync(user);

        // the spam check deleted the current user (e.g. after a post), the login ends now
        if (BoardContext.Current?.PageUserID == user.ID)
        {
            await this.SignOutAsync();
        }

        if (this.Get<BoardSettings>().LogUserDeleted)
        {
            this.Get<ILogger<AspNetUsersHelper>>().UserDeleted(
                BoardContext.Current.PageUser.ID,
                $"User {aspNetUser.UserName} was deleted by the automatic spam check system.");
        }

        return true;
    }

    /// <summary>
    /// The find users by email.
    /// </summary>
    /// <param name="email">
    /// The email.
    /// </param>
    /// <returns>
    /// Returns the Collection of founded Users
    /// </returns>
    public IQueryable<AspNetUsers> FindUsersByEmail(string email)
    {
        return this.Get<AspNetUsersManager>().AspNetUsers.Where(u => u.Email == email);
    }

    /// <summary>
    /// The find users by name.
    /// </summary>
    /// <param name="username">
    /// The username.
    /// </param>
    /// <returns>
    /// Returns the Collection of founded Users
    /// </returns>
    public IQueryable<AspNetUsers> FindUsersByName(string username)
    {
        return this.Get<AspNetUsersManager>().AspNetUsers.Where(u => u.UserName == username);
    }

    /// <summary>
    /// Gets all identity users.
    /// </summary>
    /// <returns>
    /// The query of all identity users.
    /// </returns>
    public IQueryable<AspNetUsers> GetAllUsers()
    {
        return this.Get<AspNetUsersManager>().AspNetUsers;
    }

    /// <summary>
    /// Gets the identity user of a forum user.
    /// </summary>
    /// <param name="userId">
    ///     The user identifier.
    /// </param>
    /// <returns>
    /// The identity user, or null if the forum user has none.
    /// </returns>
    public async Task<AspNetUsers> GetMembershipUserByIdAsync(int userId)
    {
        var providerUserKey = this.Get<IAspNetUsersHelper>().GetUserProviderKeyFromUserId(userId);

        return providerUserKey != null
                   ? await this.Get<IAspNetUsersHelper>().GetUserAsync(providerUserKey)
                   : null;
    }

    /// <summary>
    /// Gets the identity user of the current request.
    /// </summary>
    /// <returns>
    /// The identity user, or null if the request is not authenticated.
    /// </returns>
    public AspNetUsers GetUser()
    {
        var httpContext = this.Get<IHttpContextAccessor>().HttpContext;

        if (httpContext?.User.Identity == null)
        {
            return null;
        }

        // ASP.NET Core has no synchronization context, blocking here does not dead lock
        return httpContext.User.Identity.IsAuthenticated
            ? this.Get<AspNetUsersManager>().FindUserByNameAsync(httpContext.User.Identity.Name).GetAwaiter().GetResult()
            : null;
    }

    /// <summary>
    /// Gets the identity user of the current request.
    /// </summary>
    /// <returns>
    /// The identity user, or null if the request is not authenticated.
    /// </returns>
    public async Task<AspNetUsers> GetUserAsync()
    {
        var httpContext = this.Get<IHttpContextAccessor>().HttpContext;

        if (httpContext?.User.Identity == null)
        {
            return null;
        }

        return httpContext.User.Identity.IsAuthenticated
                   ? await this.Get<IAspNetUsersHelper>().GetUserByNameAsync(httpContext.User.Identity.Name)
                   : null;
    }

    /// <summary>
    /// Gets the identity user by its id (the provider user key of the forum user).
    /// </summary>
    /// <param name="providerKey">The provider key.</param>
    /// <returns>
    /// The identity user, or null if there is none.
    /// </returns>
    public Task<AspNetUsers> GetUserAsync(object providerKey)
    {
        return this.Get<AspNetUsersManager>().FindUserByIdAsync(providerKey.ToString());
    }

    /// <summary>
    /// Gets the identity user by the user name.
    /// </summary>
    /// <param name="username">The username.</param>
    /// <returns>
    /// The identity user, or null if there is none.
    /// </returns>
    public Task<AspNetUsers> GetUserByNameAsync(string username)
    {
        return this.Get<AspNetUsersManager>().FindUserByNameAsync(username);
    }

    /// <summary>
    /// Gets the identity user by the email address.
    /// </summary>
    /// <param name="email">
    ///     The email.
    /// </param>
    /// <returns>
    /// The identity user, or null if there is none.
    /// </returns>
    public Task<AspNetUsers> GetUserByEmailAsync(string email)
    {
        return this.Get<AspNetUsersManager>().FindUserByEmailAsync(email);
    }

    /// <summary>
    /// Gets the forum user of an identity user (by the ProviderUserKey).
    /// </summary>
    /// <param name="providerUserKey">The provider user key.</param>
    /// <param name="currentBoard">
    ///     Get user from Current board, or all boards
    /// </param>
    /// <returns>
    /// The forum user, or null if there is none.
    /// </returns>
    public Task<User> GetUserFromProviderUserKeyAsync(string providerUserKey, bool currentBoard = true)
    {
        return this.GetRepository<User>().GetUserByProviderKeyAsync(currentBoard ? BoardContext.Current.PageBoardID : null, providerUserKey);
    }

    /// <summary>
    /// Gets the provider user key (the id of the identity user) of a forum user.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <returns>
    /// The provider user key.
    /// </returns>
    public string GetUserProviderKeyFromUserId(int userId)
    {
        return this.GetRepository<User>().GetById(userId).ProviderUserKey;
    }

    /// <summary>
    /// Simply tells you if the user ID passed is the Guest user
    /// for the current board
    /// </summary>
    /// <param name="userId">
    /// ID of user to lookup
    /// </param>
    /// <returns>
    /// true if the user id is a guest user
    /// </returns>
    public bool IsGuestUser(int userId)
    {
        return BoardContext.Current.GuestUserID == userId;
    }

    /// <summary>
    /// Helper function to update a user's email address.
    /// Syncs with both the YAF DB and Membership Provider.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="newEmail">
    ///     The new email.
    /// </param>
    /// <returns>
    /// Always <see langword="true"/>.
    /// </returns>
    public async Task<bool> UpdateEmailAsync(AspNetUsers user, string newEmail)
    {
        user.Email = newEmail;
        user.LoweredEmail = newEmail.ToLower();

        await this.Get<AspNetUsersManager>().UpdateUsrAsync(user);

        await this.GetRepository<User>().AspNetAsync(
            BoardContext.Current.PageBoardID,
            user.UserName,
            null,
            newEmail,
            user.Id,
            this.Get<BoardSettings>().PageSizeDefault,
            user.IsApproved);

        return true;
    }

    /// <summary>
    /// Checks Membership Provider to see if a user with the username exists, or (when no username is given)
    /// a user with the email.
    /// </summary>
    /// <param name="userName">Name of the user.</param>
    /// <param name="email">The email.</param>
    /// <returns>
    /// true if they exist
    /// </returns>
    public bool UserExists(string userName, string email)
    {
        var exists = false;

        if (userName != null)
        {
            if (this.Get<IAspNetUsersHelper>().FindUsersByName(userName).Any())
            {
                exists = true;
            }
        }
        else if (email != null && this.Get<IAspNetUsersHelper>().FindUsersByEmail(email).Any())
        {
            exists = true;
        }

        return exists;
    }

    /// <summary>
    /// Signs out the current user.
    /// </summary>
    /// <returns>A task.</returns>
    public Task SignOutAsync()
    {
        return this.Get<SignInManager<AspNetUsers>>().SignOutAsync();
    }

    /// <summary>
    /// Signs in the user (a persistent login lasts one month) and resets the failed login attempts.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="isPersistent">
    ///     Whether the login cookie is kept after the browser is closed.
    /// </param>
    /// <returns>
    /// The redirect to the forum index.
    /// </returns>
    public async Task<IActionResult> SignInAsync(AspNetUsers user, bool isPersistent = true)
    {
        await this.Get<SignInManager<AspNetUsers>>().SignOutAsync();

        var authenticationProperties = new AuthenticationProperties() { IsPersistent = isPersistent };

        if (isPersistent)
        {
            authenticationProperties.ExpiresUtc = DateTimeOffset.UtcNow.AddMonths(1);
        }

        await this.Get<SignInManager<AspNetUsers>>().SignInAsync(user, authenticationProperties);

        user.AccessFailedCount = 0;
        user.LockoutEndDateUtc = null;

        await this.Get<IAspNetUsersHelper>().UpdateUserAsync(user);

        this.Get<IRaiseEvent>().Raise(new SuccessfulUserLoginEvent(BoardContext.Current.PageUserID));

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }

    /// <summary>
    /// Signs in the user after a login with an external login provider and resets the failed login attempts.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The redirect to the forum index, or to the login page if there is no external login.
    /// </returns>
    public async Task<IActionResult> SignInExternalAsync(AspNetUsers user)
    {
        var info = await this.Get<SignInManager<AspNetUsers>>().GetExternalLoginInfoAsync();

        if (info == null)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Account_Login);
        }

        await this.Get<SignInManager<AspNetUsers>>().SignOutAsync();

        // Sign in the user with this external login provider if the user already has a login.
        await this.Get<SignInManager<AspNetUsers>>().SignInAsync(user, true);

        user.AccessFailedCount = 0;
        user.LockoutEndDateUtc = null;

        await this.Get<IAspNetUsersHelper>().UpdateUserAsync(user);

        this.Get<IRaiseEvent>().Raise(new SuccessfulUserLoginEvent(BoardContext.Current.PageUserID));

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }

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
    public Task<IdentityResult> RemoveUserFromRoleAsync(AspNetUsers user, string role)
    {
        return this.Get<AspNetUsersManager>().RemoveUserFromRoleAsync(user, role);
    }

    /// <summary>
    /// Returns the roles for the user
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// Returns the roles for the user
    /// </returns>
    public Task<IList<string>> GetUserRolesAsync(AspNetUsers user)
    {
        return this.Get<AspNetUsersManager>().GetUserRolesAsync(user);
    }

    /// <summary>
    /// Returns true if the user is in the specified role
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="role">
    ///     The role.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the user is in the role.
    /// </returns>
    public Task<bool> IsUserInRoleAsync(AspNetUsers user, string role)
    {
        return this.Get<AspNetUsersManager>().IsUserInRoleAsync(user, role);
    }

    /// <summary>
    /// Add a user to a role
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="roleName">
    /// The role Name.
    /// </param>
    public void AddToRole(AspNetUsers user, string roleName)
    {
        this.Get<AspNetUsersManager>().AddToRole(user, roleName);
    }

    /// <summary>
    /// Create a user with the given password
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
    public Task<IdentityResult> CreateUserAsync(AspNetUsers user, string password)
    {
        return this.Get<AspNetUsersManager>().CreateUserAsync(user, password);
    }

    /// <summary>
    /// Update a user
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The result of the operation.
    /// </returns>
    public Task<IdentityResult> UpdateUserAsync(AspNetUsers user)
    {
        return this.Get<AspNetUsersManager>().UpdateUsrAsync(user);
    }

    /// <summary>
    /// Confirm the user's email with confirmation token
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
    public Task<IdentityResult> ConfirmUserEmailAsync(AspNetUsers user, string token)
    {
        return this.Get<AspNetUsersManager>().ConfirmUserEmailAsync(user, token);
    }

    /// <summary>
    /// Generate a password reset token for the user using the UserTokenProvider
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The token.
    /// </returns>
    public Task<string> GeneratePasswordResetTokenAsync(AspNetUsers user)
    {
        return this.Get<AspNetUsersManager>().GeneratePasswordResTokenAsync(user);
    }

    /// <summary>
    /// Reset a user's password using a reset password token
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
    public Task<IdentityResult> ResetPasswordAsync(AspNetUsers user, string token, string newPassword)
    {
        return this.Get<AspNetUsersManager>().ResetUserPasswordAsync(user, token, newPassword);
    }

    /// <summary>
    /// Get the email confirmation token for the user
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The token.
    /// </returns>
    public Task<string> GenerateEmailConfirmationResetTokenAsync(AspNetUsers user)
    {
        return this.Get<AspNetUsersManager>().GenerateEmailConfirmationResTokenAsync(user);
    }

    /// <summary>
    /// Change a user password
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
    public Task<IdentityResult> ChangePasswordAsync(AspNetUsers user, string currentPassword, string newPassword)
    {
        return this.Get<AspNetUsersManager>().ChangeUserPasswordAsync(user, currentPassword, newPassword);
    }

    /// <summary>
    /// Finds the user of a login name: by the email address (if the name contains <c>@</c>), by the user name, or
    /// (if display names are enabled) by the display name. The password is not checked.
    /// </summary>
    /// <param name="userName">
    ///     The user Name.
    /// </param>
    /// <returns>
    /// The identity user, or null if there is none.
    /// </returns>
    public async Task<AspNetUsers> ValidateUserAsync(string userName)
    {
        if (userName.Contains('@'))
        {
            // attempt Email Login
            var realUser = await this.Get<IAspNetUsersHelper>().GetUserByEmailAsync(userName);

            if (realUser != null)
            {
                return realUser;
            }
        }

        var user = await this.Get<IAspNetUsersHelper>().GetUserByNameAsync(userName);

        // Standard user name login
        if (user != null)
        {
            return user;
        }

        // display name login...
        if (!this.Get<BoardSettings>().EnableDisplayName)
        {
            return null;
        }

        // Display name login
        var realUsername = await this.GetRepository<User>().GetSingleAsync(u => u.DisplayName == userName && (u.Flags & 4) != 4);

        if (realUsername == null)
        {
            return null;
        }

        // get the username associated with this id...
        user = await this.Get<IAspNetUsersHelper>().GetUserByNameAsync(realUsername.Name);

        // validate again...
        return user;

        // no valid login -- return null
    }

    /// <summary>
    /// Gets the board user by Id.
    /// </summary>
    /// <param name="userId">
    ///     The user id.
    /// </param>
    /// <param name="boardId">
    ///     The board id.
    /// </param>
    /// <param name="includeNonApproved">
    ///     Whether a user that is not approved is found too.
    /// </param>
    /// <returns>
    /// The forum user, the identity user (an empty one if the user has none), the rank and an access row of the
    /// user; null if the user is not found.
    /// </returns>
    public async Task<Tuple<User, AspNetUsers, Rank, VAccess>> GetBoardUserAsync(int userId,
        int? boardId = null,
        bool includeNonApproved = false)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

        expression.Join<Rank>((u, r) => r.ID == u.RankID);

        if (includeNonApproved)
        {
            expression.Where(u => u.ID == userId && u.BoardID == (boardId ?? this.GetRepository<User>().BoardID));
        }
        else
        {
            expression.Where(
                u => u.ID == userId && u.BoardID == (boardId ?? this.GetRepository<User>().BoardID) &&
                     (u.Flags & 2) == 2);
        }

        var users = await this.GetRepository<User>().DbAccess
            .ExecuteAsync(db => db.SelectMultiAsync<User, Rank>(expression));

        var boardUser = users.FirstOrDefault();

        if (boardUser is null)
        {
            return null;
        }

        // the identity comes from the user store, a forum user without identity (e.g. the guest) gets an empty one
        var aspNetUser = boardUser.Item1.ProviderUserKey.IsSet()
                             ? await this.Get<AspNetUsersManager>().FindUserByIdAsync(boardUser.Item1.ProviderUserKey)
                             : null;

        // an access row of the user (the admin flag of the groups is the same in all rows); joined with the view of
        // all users the database computed the rights of all users for it
        var access = (await this.GetRepository<VAccess>().GetUserAccessAsync(boardUser.Item1.ID)).FirstOrDefault()
                     ?? new VAccess { UserID = boardUser.Item1.ID };

        return Tuple.Create(boardUser.Item1, aspNetUser ?? new AspNetUsers(), boardUser.Item2, access);
    }

    /// <summary>
    /// Gets the users paged.
    /// </summary>
    /// <param name="boardId">The board identifier.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="name">A part of the user name or display name, or null.</param>
    /// <param name="email">A part of the email address, or null.</param>
    /// <param name="joinedDate">Only users who joined after this date, or null.</param>
    /// <param name="onlySuspended">if set to <c>true</c> only suspended users.</param>
    /// <param name="groupId">Only members of the group, or null.</param>
    /// <param name="rankId">Only users with the rank, or null.</param>
    /// <param name="includeGuests">Whether the guest user is included.</param>
    /// <param name="includeNonApproved">Include the users that are not approved (Admin > Users).</param>
    /// <returns>
    /// Returns the board users.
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
        bool includeNonApproved = false)
    {
        return this.GetRepository<User>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

                    var userBoardId = boardId ?? this.GetRepository<User>().BoardID;

                    Expression<Func<User, bool>> whereCriteria = u => u.BoardID == userBoardId;

                    // -- count total
                    var countTotalExpression = db.Connection.From<User>();

                    expression.Join<Rank>((u, r) => r.ID == u.RankID);

                    countTotalExpression.Where(whereCriteria);

                    expression.Where(whereCriteria);

                    // the users that are not approved yet (only for the admin)
                    if (!includeNonApproved)
                    {
                        countTotalExpression.And<User>(u => (u.Flags & 2) == 2);

                        expression.And<User>(u => (u.Flags & 2) == 2);
                    }

                    if (!includeGuests)
                    {
                        countTotalExpression.And<User>(u => (u.Flags & 4) != 4);

                        expression.And<User>(u => (u.Flags & 4) != 4);
                    }

                    // filter by name
                    if (name.IsSet())
                    {
                        countTotalExpression.And<User>(u => u.Name.Contains(name) || u.DisplayName.Contains(name));

                        expression.And<User>(u => u.Name.Contains(name) || u.DisplayName.Contains(name));
                    }

                    // filter by email
                    if (email.IsSet())
                    {
                        countTotalExpression.And<User>(u => u.Email.Contains(email));

                        expression.And<User>(u => u.Email.Contains(email));
                    }

                    // filter by date of registration
                    if (joinedDate.HasValue)
                    {
                        countTotalExpression.And<User>(u => u.Joined > joinedDate.Value);

                        expression.And<User>(u => u.Joined > joinedDate.Value);
                    }

                    // show only suspended ?
                    if (onlySuspended)
                    {
                        countTotalExpression.And<User>(u => u.Suspended != null);

                        expression.And<User>(u => u.Suspended != null);
                    }

                    // filter by rank
                    if (rankId.HasValue)
                    {
                        countTotalExpression.And<User>(u => u.RankID == rankId.Value);

                        expression.And<User>(u => u.RankID == rankId.Value);
                    }

                    // filter by group
                    if (groupId.HasValue)
                    {
                        countTotalExpression.UnsafeAnd(
                            $"""
                             exists(select 1 from {countTotalExpression.Table<UserGroup>()} x
                                                                            where x.{countTotalExpression.Column<UserGroup>(x => x.UserID)} = {countTotalExpression.Column<User>(x => x.ID, true)}
                                                                            and x.{countTotalExpression.Column<UserGroup>(x => x.GroupID)} = {groupId.Value})
                             """);

                        expression.UnsafeAnd(
                            $"""
                             exists(select 1 from {expression.Table<UserGroup>()} x
                                                                            where x.{expression.Column<UserGroup>(x => x.UserID)} = {expression.Column<User>(x => x.ID, true)}
                                                                            and x.{expression.Column<UserGroup>(x => x.GroupID)} = {groupId.Value})
                             """);
                    }

                    var countTotalSql = countTotalExpression
                        .Select(Sql.Count($"{countTotalExpression.Column<User>(x => x.ID)}")).ToSelectStatement();

                    expression.Select<User, Rank>(
                        (u, r) => new {
                                                 UserID = u.ID,
                                                 u.Name,
                                                 u.DisplayName,
                                                 u.Flags,
                                                 u.Suspended,
                                                 u.UserStyle,
                                                 u.Avatar,
                                                 u.AvatarImage,
                                                 u.Email,
                                                 u.Joined,
                                                 u.LastVisit,
                                                 u.NumPosts,
                                                 IsGuest = Sql.Custom<bool>($"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                                                 RankName = r.Name,
                                                 TotalRows = Sql.Custom($"({countTotalSql})")
                                             });

                    expression.OrderBy(u => u.Name);

                    // Set Paging
                    expression.Page(pageIndex + 1, pageSize);

                    return db.Connection.Select<PagedUser>(expression);
                });
    }

    /// <summary>
    /// Lists the members of the board for the members page, paged: approved users with an identity, without the
    /// guest and the deleted users.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="groupId">
    /// Only members of the group, or null.
    /// </param>
    /// <param name="rankId">
    /// Only users with the rank, or null.
    /// </param>
    /// <param name="startLetter">
    /// Only names that start with the letter; <c>#</c> for the names that start with none of the letters of the
    /// character set of the language (<c>LANGUAGE.CHARSET</c>); <see cref="char.MinValue"/> for no letter filter.
    /// </param>
    /// <param name="name">
    /// A part of the user name or display name (used when there is no start letter), or null.
    /// </param>
    /// <param name="pageIndex">
    /// The page index.
    /// </param>
    /// <param name="pageSize">
    /// The page size.
    /// </param>
    /// <param name="sortName">
    /// Sorts by name: 1 ascending, 2 descending, null or 0 not.
    /// </param>
    /// <param name="sortRank">
    /// Sorts by rank: 1 ascending, 2 descending, null or 0 not.
    /// </param>
    /// <param name="sortJoined">
    /// Sorts by the joined date: 1 ascending, 2 descending, null or 0 not.
    /// </param>
    /// <param name="sortPosts">
    /// Sorts by the number of posts: 1 ascending, 2 descending, null or 0 not.
    /// </param>
    /// <param name="sortLastVisit">
    /// Sorts by the last visit: 1 ascending, 2 descending, null or 0 not.
    /// </param>
    /// <param name="numPosts">
    /// The number of posts to compare with, or null.
    /// </param>
    /// <param name="numPostCompare">
    /// How the number of posts is compared: 1 equal, 2 less or equal, 3 greater or equal.
    /// </param>
    /// <returns>
    /// Returns paged members list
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
        int numPostCompare)
    {
        return this.GetRepository<User>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

                    Expression<Func<User, bool>> whereCriteria = u => u.BoardID == (boardId ?? this.GetRepository<User>().BoardID) && (u.Flags & 2) == 2;

                    expression.Join<Rank>((u, r) => r.ID == u.RankID);

                    expression.Where(whereCriteria);

                    // only users with an identity
                    expression.And<User>(u => u.ProviderUserKey != null);

                    if (startLetter == char.MinValue)
                    {
                        // filter by name
                        if (name.IsSet())
                        {
                            expression.And<User>(u => u.Name.Contains(name) || u.DisplayName.Contains(name));
                        }
                    }
                    else if (startLetter == '#')
                    {
                        // the names that are listed under none of the letters
                        var noLetter = StartsWithNoneOf(this.Get<ILocalization>().GetText("LANGUAGE", "CHARSET"));

                        if (noLetter is not null)
                        {
                            expression.And(noLetter);
                        }
                    }
                    else
                    {
                        // both cases, "like" is case-sensitive on PostgreSQL (and on SQLite for letters that aren't ASCII)
                        var upper = char.ToUpperInvariant(startLetter).ToString();
                        var lower = char.ToLowerInvariant(startLetter).ToString();

                        expression.And<User>(u => u.Name.StartsWith(upper) || u.Name.StartsWith(lower) ||
                                                  u.DisplayName.StartsWith(upper) ||
                                                  u.DisplayName.StartsWith(lower));
                    }

                    // Remove Guests amd deleted
                    expression.And<User>(u => (u.Flags & 4) != 4 && (u.Flags & 32) != 32);

                    // filter by posts
                    if (numPosts.HasValue)
                    {
                        switch (numPostCompare)
                        {
                            case 1:
                                expression.And<User>(u => u.NumPosts == numPosts.Value);
                                break;
                            case 2:
                                expression.And<User>(u => u.NumPosts <= numPosts.Value);
                                break;
                            case 3:
                                expression.And<User>(u => u.NumPosts >= numPosts.Value);
                                break;
                        }
                    }

                    // filter by rank
                    if (rankId.HasValue)
                    {
                        expression.And<User>(u => u.RankID == rankId.Value);
                    }

                    // filter by group
                    if (groupId.HasValue)
                    {
                        expression.UnsafeAnd(
                            $"""
                             exists(select 1 from {expression.Table<UserGroup>()} x
                                                                            where x.{expression.Column<UserGroup>(x => x.UserID)} = {expression.Column<User>(x => x.ID, true)}
                                                                            and x.{expression.Column<UserGroup>(x => x.GroupID)} = {groupId.Value})
                             """);
                    }

                    // -- count total
                    var countTotalExpression2 = expression;

                    var countTotalSql = countTotalExpression2
                        .Select(Sql.Count($"{countTotalExpression2.Column<User>(x => x.ID)}")).ToSelectStatement();

                    expression.Select<User, Rank>(
                        (u, r) => new {
                                                 UserID = u.ID,
                                                 u.Name,
                                                 u.DisplayName,
                                                 u.Flags,
                                                 u.Suspended,
                                                 u.UserStyle,
                                                 u.Avatar,
                                                 u.AvatarImage,
                                                 u.Email,
                                                 u.Joined,
                                                 u.LastVisit,
                                                 u.NumPosts,
                                                 IsGuest = Sql.Custom<bool>($"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                                                 RankName = r.Name,
                                                 TotalRows = Sql.Custom($"({countTotalSql})")
                                             });

                    // Set Sorting
                    if (sortName is > 0)
                    {
                        if (sortName.Value == 1)
                        {
                            expression.OrderBy(u => u.Name);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.Name);
                        }
                    }

                    if (sortRank is > 0)
                    {
                        if (sortRank.Value == 1)
                        {
                            expression.OrderBy<Rank>(r => r.Name);
                        }
                        else
                        {
                            expression.OrderByDescending<Rank>(r => r.Name);
                        }
                    }

                    if (sortJoined is > 0)
                    {
                        if (sortJoined.Value == 1)
                        {
                            expression.OrderBy(u => u.Joined);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.Joined);
                        }
                    }

                    if (sortLastVisit is > 0)
                    {
                        if (sortLastVisit.Value == 1)
                        {
                            expression.OrderBy(u => u.LastVisit);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.LastVisit);
                        }
                    }

                    if (sortPosts is > 0)
                    {
                        if (sortPosts.Value == 1)
                        {
                            expression.OrderBy(u => u.NumPosts);
                        }
                        else
                        {
                            expression.OrderByDescending(u => u.NumPosts);
                        }
                    }

                    // Set Paging
                    expression.Page(pageIndex + 1, pageSize);

                    return db.Connection.Select<PagedUser>(expression);
                });
    }

    /// <summary>
    /// The filter of the letter <c>#</c> of the members list: the user name or the display name starts with none of
    /// the letters of the letter filter (the character set of the language, e.g. a digit, a symbol or a letter of
    /// another alphabet). The letters are compared in both cases, so a name in lower case is no "#" name on a
    /// database with a case-sensitive <c>like</c> (PostgreSQL).
    /// </summary>
    /// <param name="charSet">
    /// The character set of the language (<c>LANGUAGE.CHARSET</c>, <c>#</c> and <c>/</c> are no letters).
    /// </param>
    /// <returns>
    /// The filter, or <see langword="null"/> if the character set has no letters (all names are listed).
    /// </returns>
    private static Expression<Func<User, bool>> StartsWithNoneOf(string charSet)
    {
        var user = Expression.Parameter(typeof(User), "u");
        var startsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;

        // both cases, "like" is case-sensitive on PostgreSQL
        var letters = charSet.Where(c => c is not '#' and not '/')
            .SelectMany(c => new[] { char.ToUpperInvariant(c), char.ToLowerInvariant(c) }).Distinct()
            .Select(c => c.ToString()).ToList();

        if (letters.Count == 0)
        {
            return null;
        }

        Expression NoneOf(Expression column) =>
            letters.Select(Expression (l) => Expression.Not(Expression.Call(column, startsWith, Expression.Constant(l))))
                .Aggregate(Expression.AndAlso);

        var body = Expression.OrElse(
            NoneOf(Expression.Property(user, nameof(User.Name))),
            NoneOf(Expression.Property(user, nameof(User.DisplayName))));

        return Expression.Lambda<Func<User, bool>>(body, user);
    }

    /// <summary>
    /// Imports all AspNetUsers users in to the YAF DB, if they do not already exist.
    /// </summary>
    /// <returns>A task.</returns>
    public async Task ImportAllMembershipUsersAsync()
    {
        // get all users in membership...
        var users = this.Get<AspNetUsersManager>().AspNetUsers.Where(x => x.Email != null && x.Id != null).ToList();

        // create the missing forum users one after the other (they use the services of the current request)
        foreach (var user in users)
        {
            await this.ImportForumUser(user);
        }
    }

    /// <summary>
    /// Imports the AspNetUsers user in to the YAF DB, if it has no forum user yet: adds it to the roles of the start
    /// groups and creates the forum user.
    /// </summary>
    /// <param name="user">Current AspNetUsers user</param>
    /// <returns>
    /// A task.
    /// </returns>
    private async Task ImportForumUser([NotNull] AspNetUsers user)
    {
        var yafUser = await this.Get<IAspNetUsersHelper>().GetUserFromProviderUserKeyAsync(user.Id);

        if (yafUser is not null)
        {
            return;
        }

        // inject user in to YAF
        var newAspNetUser = new AspNetUsers
        {
            Id = user.Id,
            ApplicationId = BoardContext.Current.BoardSettings.ApplicationId,
            UserName = user.UserName,
            LoweredUserName = user.UserName.ToLower(),
            Email = user.Email,
            LoweredEmail = user.Email.ToLower(),
            IsApproved = true,
            EmailConfirmed = true,
            Profile_Birthday = null
        };

        // setup initial roles (if any) for this user
        await this.Get<IAspNetRolesHelper>().SetupUserRolesAsync(BoardContext.Current.BoardSettings.BoardId, newAspNetUser);

        // create the user in the YAF DB as well as sync roles...
        await this.Get<IAspNetRolesHelper>().CreateForumUserAsync(newAspNetUser, BoardContext.Current.BoardSettings.BoardId);
    }
}