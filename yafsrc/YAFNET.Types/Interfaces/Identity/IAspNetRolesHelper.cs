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
using System.Threading.Tasks;

using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// Manages the ASP.NET Identity roles (the forum groups are roles too) and creates the forum users of identity users.
/// </summary>
public interface IAspNetRolesHelper
{
    /// <summary>
    /// Adds the user to the role.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="role">
    /// The role.
    /// </param>
    void AddUserToRole(AspNetUsers user, string role);

    /// <summary>
    /// Creates the forum user of the ASP.NET Identity user (the display name is the user name), with the notification
    ///   defaults of the board, and adds the user to the groups of the roles of the user.
    /// </summary>
    /// <param name="user">
    ///     The identity user.
    /// </param>
    /// <param name="pageBoardId">
    ///     Current BoardID
    /// </param>
    /// <returns>
    /// Returns the UserID of the user if everything was successful. Otherwise, null.
    /// </returns>
    Task<int?> CreateForumUserAsync(AspNetUsers user, int pageBoardId);

    /// <summary>
    /// Creates the forum user of the ASP.NET Identity user, with the notification defaults of the board, and adds the
    ///   user to the groups of the roles of the user.
    /// </summary>
    /// <param name="user">
    ///     The identity user.
    /// </param>
    /// <param name="displayName">
    ///     The display Name.
    /// </param>
    /// <param name="pageBoardId">
    ///     Current BoardID
    /// </param>
    /// <returns>
    /// Returns the UserID of the user if everything was successful. Otherwise, null.
    /// </returns>
    Task<int?> CreateForumUserAsync(AspNetUsers user, string displayName, int pageBoardId);

    /// <summary>
    /// Creates a role.
    /// </summary>
    /// <param name="roleName">
    ///     The role name.
    /// </param>
    Task CreateRoleAsync(string roleName);

    /// <summary>
    /// Deletes the role, if it exists.
    /// </summary>
    /// <param name="roleName">
    ///     The role name.
    /// </param>
    Task DeleteRoleAsync(string roleName);

    /// <summary>
    /// Creates the forum user of the identity user (see <see cref="CreateForumUserAsync(AspNetUsers, int)"/>), synchronously.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="pageBoardId">The page board ID.</param>
    /// <returns>
    /// <c>true</c> if the forum user was created.
    /// </returns>
    bool DidCreateForumUser(AspNetUsers user, int pageBoardId);

    /// <summary>
    /// Gets the names of all roles.
    /// </summary>
    /// <returns>
    /// The role names.
    /// </returns>
    List<string> GetAllRoles();

    /// <summary>
    /// Gets the roles for the user.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <returns>
    /// The names of the roles of the user.
    /// </returns>
    Task<IList<string>> GetRolesForUserAsync(AspNetUsers user);

    /// <summary>
    /// Gets the users in the role.
    /// </summary>
    /// <param name="roleName">
    ///     The role name.
    /// </param>
    /// <returns>
    /// The users.
    /// </returns>
    Task<List<AspNetUsers>> GetUsersInRoleAsync(string roleName);

    /// <summary>
    /// Checks if the list contains the group as a group the user is a member of.
    /// </summary>
    /// <param name="groupName">
    /// The group name.
    /// </param>
    /// <param name="groups">
    /// The groups with the membership of a user.
    /// </param>
    /// <returns>
    /// <c>true</c> if the user is a member of the group.
    /// </returns>
    bool IsMemberOfGroup(string groupName, List<GroupMember> groups);

    /// <summary>
    /// Checks if the role exists.
    /// </summary>
    /// <param name="roleName">The role name.</param>
    /// <returns>
    /// <c>true</c> if the role exists.
    /// </returns>
    Task<bool> RoleNameExistsAsync(string roleName);

    /// <summary>
    /// Adds the user to the roles of the start groups of the board (the groups new users join, guest groups excluded).
    /// </summary>
    /// <param name="pageBoardId">
    ///     Current BoardID
    /// </param>
    /// <param name="user">
    ///     The user.
    /// </param>
    Task SetupUserRolesAsync(int pageBoardId, AspNetUsers user);

    /// <summary>
    /// Creates the missing roles of the groups of the board (guest groups excluded); roles are not deleted (not
    /// bi-directional).
    /// </summary>
    /// <param name="pageBoardId">The page board ID.</param>
    Task SyncRolesAsync(int pageBoardId);
}