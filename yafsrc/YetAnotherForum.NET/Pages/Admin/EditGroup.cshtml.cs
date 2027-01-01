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

namespace YAF.Pages.Admin;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;

/// <summary>
/// Interface for creating or editing user roles/groups.
/// </summary>
public class EditGroupModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditGroupInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the access masks list.
    /// </summary>
    [BindProperty]
    public List<(int ForumID, string ForumName, int? ParentID, int AccessMaskID)> AccessMasksList { get; set; }

    public Group Group { get; set; }

    public SelectList NewAccessMasks { get; set; }

    /// <summary>
    /// Gets or sets the access masks of the forums as the forum tree of each category.
    /// </summary>
    public List<(string Category, List<(int ForumID, string ForumName, int Depth, int AccessMaskID)> Forums)> ForumAccessTree
    {
        get;
        set;
    } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="EditGroupModel"/> class.
    /// </summary>
    public EditGroupModel()
        : base("ADMIN_EDITGROUP", ForumPages.Admin_EditGroup)
    {
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        // admin index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_GROUPS", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Groups));

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITGROUP", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int? i)
    {
        this.Input = new EditGroupInputModel();

        // bind data
        this.BindData(i);

        // is this editing of existing role or creation of new one?
        if (i is null or 0)
        {
            return this.Page();
        }

        this.Input.Id = i.Value;

        // get data about edited role
        this.Group = this.GetRepository<Group>().GetById(i.Value);

        if (this.Group is null)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        // get role flags
        var flags = this.Group.GroupFlags;

        // set controls to role values
        this.Input.Name = this.Group.Name;

        this.Input.IsAdminX = flags.IsAdmin;

        this.Input.IsStartX = flags.IsStart;

        this.Input.IsModeratorX = flags.IsModerator;

        this.Input.UploadAccess = flags.AllowUpload;

        this.Input.DownloadAccess = flags.AllowDownload;

        this.Input.Style = this.Group.Style;

        this.Input.Priority = this.Group.SortOrder;

        this.Input.UsrAlbums = this.Group.UsrAlbums;

        this.Input.UsrAlbumImages = this.Group.UsrAlbumImages;

        this.Input.UsrSigChars = this.Group.UsrSigChars;

        this.Input.UsrSigBBCodes = this.Group.UsrSigBBCodes;

        this.Input.Description = this.Group.Description;

        this.Input.IsGuestX = flags.IsGuest;

        return this.Page();
    }

    /// <summary>
    /// Saves the click.
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // Role
        int? roleId = null;

        // get role ID from page's parameter
        if (this.Input.Id > 0)
        {
            roleId = this.Input.Id;
        }

        // the browser accepts spaces for a required field
        if (this.Input.Name.IsNotSet())
        {
            this.BindData(roleId);

            return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITGROUP", "MSG_NAME"), MessageTypes.warning);
        }

        // get new and old name
        var roleName = this.Input.Name;
        var oldRoleName = string.Empty;

        // the guest flag is not changed (without it the board has no guest group), it was saved from the form
        var isGuest = false;

        // if we are editing existing role, get it's original name
        if (roleId.HasValue)
        {
            // get the current role name in the DB
            var group = await this.GetRepository<Group>().GetByIdAsync(roleId.Value);

            oldRoleName = group.Name;
            isGuest = group.GroupFlags.IsGuest;
        }

        this.Input.IsGuestX = isGuest;

        // the admin flag of the last admin group is kept (without it the board has no admins, the group can't be
        // deleted for the same reason)
        if (roleId.HasValue && !this.Input.IsAdminX
            && await this.GetRepository<Group>().ExistsAsync(g => g.ID == roleId.Value && (g.Flags & 1) == 1)
            && !await this.GetRepository<Group>().ExistsAsync(
                g => g.BoardID == this.PageBoardContext.PageBoardID && g.ID != roleId.Value && (g.Flags & 1) == 1))
        {
            this.Input.IsAdminX = true;
            this.BindData(roleId);

            return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITGROUP", "MSG_LAST_ADMIN"), MessageTypes.warning);
        }

        // the name must be unique in the board (also when a group is renamed), the database refuses a second one
        if (await this.GetRepository<Group>().ExistsAsync(
                g => g.BoardID == this.PageBoardContext.PageBoardID && g.Name == roleName && g.ID != (roleId ?? 0)))
        {
            // the page is shown again with the entered values
            this.BindData(roleId);

            return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITGROUP", "MSG_GROUP_EXISTS"), MessageTypes.warning);
        }

        // a new role gets a mask of the board (the id is sent by the client)
        if (!roleId.HasValue && !await this.GetRepository<AccessMask>().ExistsAsync(
                m => m.ID == this.Input.NewAccessMaskID && m.BoardID == this.PageBoardContext.PageBoardID))
        {
            this.Input.NewAccessMaskID = this.GetRepository<AccessMask>()
                .GetDefaultForumAccessMaskId(this.PageBoardContext.BoardSettings.ForumDefaultAccessMask);
        }

        var groupFlags = new GroupFlags {
                                                IsGuest = this.Input.IsGuestX,
                                                IsAdmin = this.Input.IsAdminX,
                                                IsModerator = this.Input.IsModeratorX,
                                                IsStart = this.Input.IsStartX,
                                                AllowUpload = this.Input.UploadAccess,
                                                AllowDownload = this.Input.DownloadAccess
                                            };

        // save role and get its ID if it's new (if it's old role, we get it anyway)
        await this.GetRepository<Group>().SaveAsync(
            roleId,
            this.PageBoardContext.PageBoardID,
            roleName,
            groupFlags,
            this.Input.NewAccessMaskID,
            this.Input.Style,
            this.Input.Priority,
            this.Input.Description,
            this.Input.UsrSigChars,
            this.Input.UsrSigBBCodes,
            this.Input.UsrAlbums,
            this.Input.UsrAlbumImages);

        // the access masks of the forums are sent with the form (they were saved with requests of a script,
        // which were often not done yet when the next page was loaded)
        if (roleId.HasValue && !this.Input.IsGuestX)
        {
            await this.SaveAccessMasksAsync(roleId.Value);
        }

        // see if need to rename an existing role...
        if (oldRoleName.IsSet() && roleName != oldRoleName &&
            await this.Get<IAspNetRolesHelper>().RoleNameExistsAsync(oldRoleName) &&
            !await this.Get<IAspNetRolesHelper>().RoleNameExistsAsync(roleName) && !this.Input.IsGuestX)
        {
            // rename the role, the users stay in it
            var role = await this.Get<IAspNetRoleManager>().FindByRoleNameAsync(oldRoleName);

            await this.Get<IAspNetRoleManager>().RenameRoleAsync(role, roleName);
        }
        else if (!await this.Get<IAspNetRolesHelper>().RoleNameExistsAsync(roleName) && !this.Input.IsGuestX)
        {
            // if role doesn't exist in provider's data source, create it

            // simply create it
            await this.Get<IAspNetRolesHelper>().CreateRoleAsync(roleName);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Groups);
    }

    /// <summary>
    /// Bind data for this control.
    /// </summary>
    /// <param name="i"></param>
    /// <summary>
    /// Saves the changed access masks of the forums.
    /// </summary>
    /// <param name="groupId">The group id.</param>
    private async Task SaveAccessMasksAsync(int groupId)
    {
        // the list is posted as AccessMasks[i].ForumID / .AccessMaskID (a list of tuples can't be bound)
        var form = this.Request.Form;

        // only forums and access masks of the board, the ids are sent by the client
        var boardForums = this.GetRepository<Forum>().ListAll(this.PageBoardContext.PageBoardID)
            .Where(x => x.Item2 != null).Select(x => x.Item2.ID).ToHashSet();
        var boardMasks = (await this.GetRepository<AccessMask>().GetByBoardIdAsync()).Select(x => x.ID).ToHashSet();

        var currentMasks = this.GetRepository<ForumAccess>().ListByGroups(groupId)
            .DistinctBy(x => x.ForumID).ToDictionary(x => x.ForumID, x => x.AccessMaskID);

        for (var index = 0; form.ContainsKey($"AccessMasks[{index}].ForumID"); index++)
        {
            if (!int.TryParse(form[$"AccessMasks[{index}].ForumID"].ToString(), out var forumId)
                || !int.TryParse(form[$"AccessMasks[{index}].AccessMaskID"].ToString(), out var accessMaskId))
            {
                continue;
            }

            if (!boardForums.Contains(forumId) || !boardMasks.Contains(accessMaskId)
                || !currentMasks.TryGetValue(forumId, out var currentMask) || currentMask == accessMaskId)
            {
                continue;
            }

            await this.GetRepository<ForumAccess>().SaveAsync(forumId, groupId, accessMaskId);
        }
    }

    private void BindData(int? i)
    {
        // set data source of access list (list of forums and role's access masks) if we are editing existing mask
        if (i.HasValue)
        {
            this.AccessMasksList = this.GetRepository<ForumAccess>()
                .ListByGroups(i.Value);

            this.BindForumAccessTree();
        }

        this.NewAccessMasks = new SelectList(
            this.GetRepository<AccessMask>().GetByBoardId(),
            nameof(AccessMask.ID),
            nameof(AccessMask.Name));
    }

    /// <summary>
    /// Only groups of the current board can be edited (all handlers, the id is sent by the client).
    /// </summary>
    /// <param name="context">The context.</param>
    /// <summary>
    /// The access masks of the forums as the forum tree of each category (the sub forums below their parent).
    /// </summary>
    private void BindForumAccessTree()
    {
        var masks = this.AccessMasksList.DistinctBy(x => x.ForumID).ToDictionary(x => x.ForumID, x => x.AccessMaskID);

        // the categories and forums of the board in their order (the access masks only of the active categories)
        var forums = this.GetRepository<Forum>().ListAll(this.PageBoardContext.PageBoardID)
            .Where(x => x.Item2 is { ID: > 0 } && masks.ContainsKey(x.Item2.ID)).ToList();

        this.ForumAccessTree = [];

        foreach (var category in forums.GroupBy(x => x.Item1.ID))
        {
            var categoryForums = category.Select(x => x.Item2).ToList();
            var ids = categoryForums.Select(f => f.ID).ToHashSet();
            var rows = new List<(int ForumID, string ForumName, int Depth, int AccessMaskID)>();

            void AddForums(IEnumerable<Forum> children, int depth)
            {
                foreach (var forum in children)
                {
                    rows.Add((forum.ID, forum.Name, depth, masks[forum.ID]));

                    // a forum can't be its own parent (no endless loop with broken data)
                    if (depth < 20)
                    {
                        AddForums(categoryForums.Where(f => f.ParentID == forum.ID && f.ID != forum.ID), depth + 1);
                    }
                }
            }

            // the forums without a parent in the category are the roots
            AddForums(categoryForums.Where(f => f.ParentID is null || !ids.Contains(f.ParentID.Value)), 0);

            this.ForumAccessTree.Add((category.First().Item1.Name, rows));
        }
    }

    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        var id = context.HandlerArguments.TryGetValue("i", out var argument) && argument is int argumentId ? argumentId : this.Input?.Id;

        // a negative id is no new item either (it was not checked and the page failed)
        if (id is not (null or 0) && !this.GetRepository<Group>().Exists(x => x.ID == id && x.BoardID == this.PageBoardContext.PageBoardID))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }
}