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

namespace YAF.Pages.Admin;

using System.Collections.Generic;
using System.Linq;

using Microsoft.AspNetCore.Mvc.Rendering;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Models;

/// <summary>
/// The access check: what a user (or the members of a role) can do in every forum, and why: the access masks of the
/// roles and of the user in each forum, the locked forums and what limits the user (suspension, approval, new member
/// limits).
/// </summary>
public class AccessCheckModel : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AccessCheckModel"/> class.
    /// </summary>
    public AccessCheckModel()
        : base("ADMIN_ACCESSCHECK", ForumPages.Admin_AccessCheck)
    {
    }

    /// <summary>
    /// Gets or sets the name (or display name) of the user to check.
    /// </summary>
    [BindProperty]
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the role to check.
    /// </summary>
    [BindProperty]
    public int? GroupId { get; set; }

    /// <summary>
    /// Gets or sets the roles of the board.
    /// </summary>
    public List<SelectListItem> GroupList { get; set; } = [];

    /// <summary>
    /// Gets or sets the access of the checked user or role, <see langword="null"/> before a check.
    /// </summary>
    public AccessExplanation Explanation { get; set; }

    /// <summary>
    /// Gets or sets the forum that is explained in detail.
    /// </summary>
    public ForumAccessExplanation Selected { get; set; }

    /// <summary>
    /// Gets or sets whether the checked user is a new member (the limits of new members apply).
    /// </summary>
    public bool IsNewMember { get; set; }

    /// <summary>
    /// Gets or sets the route values of the checked user or role (for the links to the forums).
    /// </summary>
    public Dictionary<string, string> RouteValues { get; set; } = [];

    /// <summary>
    /// Gets the name of a permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The localized name.</returns>
    public string PermissionName(AccessFlags.Flags permission) =>
        this.GetText("ADMIN_EDITACCESSMASKS", $"{ShortTag(permission)}_ACCESS");

    /// <summary>
    /// Gets the short name of a permission (the column of the access masks list).
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The localized short name.</returns>
    public string PermissionShortName(AccessFlags.Flags permission) =>
        this.GetText("ADMIN_ACCESSMASKS", ShortTag(permission));

    /// <summary>
    /// Gets the tag of a permission (READ for <see cref="AccessFlags.Flags.ReadAccess"/>).
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The tag.</returns>
    private static string ShortTag(AccessFlags.Flags permission) =>
        permission.ToString().Replace("Access", string.Empty).ToUpperInvariant();

    /// <summary>
    /// Shows the access of a user (u) or a role (g), with the details of a forum (f).
    /// </summary>
    /// <param name="u">The user.</param>
    /// <param name="g">The role.</param>
    /// <param name="f">The forum explained in detail.</param>
    /// <returns>The page.</returns>
    public IActionResult OnGet(int? u = null, int? g = null, int? f = null)
    {
        this.BindGroups();

        if (u.HasValue)
        {
            var user = this.GetRepository<User>().GetById(u.Value);

            if (user is null || user.BoardID != this.PageBoardContext.PageBoardID)
            {
                return this.PageBoardContext.Notify(this.GetText("ADMIN_ACCESSCHECK", "USER_NOT_FOUND"), MessageTypes.warning);
            }

            this.UserName = this.PageBoardContext.BoardSettings.EnableDisplayName ? user.DisplayName : user.Name;
            this.Explanation = AccessExplainer.ForUser(this.PageBoardContext, this.PageBoardContext.PageBoardID, user);
            this.IsNewMember = this.Explanation.Groups.Count > 0 && !this.Explanation.IsAdmin
                               && NewMemberHelper.IsNewMember(user, this.PageBoardContext.BoardSettings);
            this.RouteValues = new Dictionary<string, string> { ["u"] = u.Value.ToString() };
        }
        else if (g.HasValue)
        {
            var group = this.GetRepository<Group>().GetById(g.Value);

            if (group is null || group.BoardID != this.PageBoardContext.PageBoardID)
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            }

            this.GroupId = group.ID;
            this.Explanation = AccessExplainer.ForGroup(this.PageBoardContext, this.PageBoardContext.PageBoardID, group);
            this.RouteValues = new Dictionary<string, string> { ["g"] = g.Value.ToString() };
        }

        if (this.Explanation is not null && f.HasValue)
        {
            this.Selected = this.Explanation.Forums.Find(x => x.Forum.ID == f.Value);
        }

        return this.Page();
    }

    /// <summary>
    /// Checks the user with the entered name (or display name).
    /// </summary>
    /// <returns>The page of the user.</returns>
    public IActionResult OnPostCheckUser()
    {
        var name = this.UserName?.Trim();

        if (name.IsNotSet())
        {
            this.BindGroups();

            return this.PageBoardContext.Notify(this.GetText("ADMIN_ACCESSCHECK", "USER_NOT_FOUND"), MessageTypes.warning);
        }

        var boardId = this.PageBoardContext.PageBoardID;

        var user = this.GetRepository<User>().GetSingle(x => x.BoardID == boardId && x.Name == name)
                   ?? this.GetRepository<User>().GetSingle(x => x.BoardID == boardId && x.DisplayName == name);

        if (user is null)
        {
            this.BindGroups();

            return this.PageBoardContext.Notify(this.GetText("ADMIN_ACCESSCHECK", "USER_NOT_FOUND"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_AccessCheck, new { u = user.ID });
    }

    /// <summary>
    /// Checks the chosen role.
    /// </summary>
    /// <returns>The page of the role.</returns>
    public IActionResult OnPostCheckGroup()
    {
        if (this.GroupId is not { } groupId)
        {
            this.BindGroups();

            return this.Page();
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_AccessCheck, new { g = groupId });
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex().AddLink(this.GetText("ADMIN_ACCESSCHECK", "TITLE"));
    }

    /// <summary>
    /// Fills the list of the roles.
    /// </summary>
    private void BindGroups()
    {
        this.GroupList = [.. this.GetRepository<Group>().Get(x => x.BoardID == this.PageBoardContext.PageBoardID)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
            .Select(x => new SelectListItem(x.Name, x.ID.ToString(), x.ID == this.GroupId))];
    }
}
