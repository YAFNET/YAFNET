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

using Microsoft.Extensions.Logging;
using YAF.Types.Extensions;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace YAF.Pages.Admin.EditUser;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.EventProxies;
using YAF.Types.Interfaces.Events;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// Class UsersGroupsModel.
/// Implements the <see cref="YAF.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="YAF.Core.BasePages.AdminPage" />
public class UsersGroupsModel : AdminPage
{
    /// <summary>
    /// Gets or sets the user groups.
    /// </summary>
    /// <value>The user groups.</value>
    [BindProperty]
    public List<GroupMember> UserGroups { get; set; }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersGroupsInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersGroupsModel"/> class.
    /// </summary>
    public UsersGroupsModel()
        : base("ADMIN_EDITUSER", ForumPages.Admin_EditUser)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet(int userId)
    {
        this.Input = new UsersGroupsInputModel();

        return this.BindData(userId);
    }

    /// <summary>
    /// On post save as an asynchronous operation.
    /// </summary>
    /// <returns>A Task&lt;IActionResult&gt; representing the asynchronous operation.</returns>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        var addedRoles = new List<string>();
        var removedRoles = new List<string>();

        if (this.Get<IDataCache>()[string.Format(Constants.Cache.EditUser, $"{this.Input.UserId}-{this.PageBoardContext.PageUserID}")] is not
            Tuple<User, AspNetUsers, Rank, VAccess> user)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = this.Input.UserId
                });
        }

        // a user keeps at least one role (without a role the user could not read any forum; the bulk
        // action of the users list keeps the last role too)
        if (!this.UserGroups.Exists(item => item.Selected))
        {
            this.PageBoardContext.SessionNotify(this.GetText("ADMIN_USERS", "BULK_LAST_ROLE"), MessageTypes.warning);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View2" });
        }

        // go through all roles displayed on page
        foreach (var item in this.UserGroups)
        {
            // get role ID from it
            var roleId = item.GroupID;

            // get role name (only groups of the board, the ids are sent by the client)
            var role = await this.GetRepository<Group>().GetByIdAsync(roleId);

            if (role is null || role.BoardID != this.PageBoardContext.PageBoardID)
            {
                continue;
            }

            var roleName = role.Name;

            // is user supposed to be in that role?
            var isChecked = item.Selected;

            // save user in role
            this.GetRepository<UserGroup>().AddOrRemove(this.Input.UserId, roleId, isChecked);

            // update roles if this user isn't the guest
            if (this.Get<IAspNetUsersHelper>().IsGuestUser(this.Input.UserId))
            {
                continue;
            }

            switch (isChecked)
            {
                // add/remove user from roles in membership provider
                case true when !await this.Get<IAspNetUsersHelper>().IsUserInRoleAsync(user.Item2, roleName):
                    this.Get<IAspNetRolesHelper>().AddUserToRole(user.Item2, roleName);

                    addedRoles.Add(roleName);

                    this.Get<ILogger<UsersGroupsModel>>().Log(
                        this.PageBoardContext.PageUserID,
                        this,
                        $"User {user.Item1.DisplayOrUserName()} was added to the role {roleName} by {this.PageBoardContext.PageUser.DisplayOrUserName()}",
                        EventLogTypes.RoleAssigned);
                    break;
                case false when await this.Get<IAspNetUsersHelper>().IsUserInRoleAsync(user.Item2, roleName):
                    await this.Get<IAspNetUsersHelper>().RemoveUserFromRoleAsync(user.Item2, roleName);

                    removedRoles.Add(roleName);

                    this.Get<ILogger<UsersGroupsModel>>().Log(
                        this.PageBoardContext.PageUserID,
                        this,
                        $"User {user.Item1.DisplayOrUserName()} was removed from the role {roleName} by {this.PageBoardContext.PageUser.DisplayOrUserName()}",
                        EventLogTypes.RoleRemoved);
                    break;
            }
        }

        await this.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStyleEvent(this.Input.UserId));

        if (this.Input.SendEmail)
        {
            // send notification to user
            if (addedRoles.Count != 0)
            {
                await this.Get<ISendNotification>().SendRoleAssignmentNotificationAsync(user.Item1, addedRoles);
            }

            if (removedRoles.Count != 0)
            {
                await this.Get<ISendNotification>().SendRoleUnAssignmentNotificationAsync(user.Item1, removedRoles);
            }
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.Input.UserId));

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View2" });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private PageResult BindData(int userId)
    {
        this.Input = new UsersGroupsInputModel {
            UserId = userId
        };

        // get user roles
        var roles = this.GetRepository<Group>().Member(this.PageBoardContext.PageBoardID, userId);

        foreach (var role in roles.Where(role => role.IsMember))
        {
            role.Selected = true;
        }

        this.UserGroups = roles;

        return this.Page();
    }
}