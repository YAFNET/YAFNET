/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using System.Threading.Tasks;

namespace YAF.Pages.Admin;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Models;

/// <summary>
/// Admin Page for Editing or Creating an Forum Access Mask
/// </summary>
public class EditAccessMaskModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditAccessMaskInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EditAccessMaskModel"/> class.
    /// </summary>
    public EditAccessMaskModel()
        : base("ADMIN_EDITACCESSMASKS", ForumPages.Admin_EditAccessMask)
    {
    }

    /// <summary>
    /// Creates navigation page links on top of forum (breadcrumbs).
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_ACCESSMASKS", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_AccessMasks));

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITACCESSMASKS", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public Task<IActionResult> OnGetAsync(int? i)
    {
        this.Input = new EditAccessMaskInputModel();

        return this.BindDataAsync(i);
    }

    /// <summary>
    /// Saves The Access Mask
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // the browser accepts spaces for a required field
        if (this.Input.Name.IsNotSet())
        {
            return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITACCESSMASKS", "MSG_MASK_NAME"), MessageTypes.warning);
        }

        var flags = new AccessFlags
                    {
                        ReadAccess = this.Input.ReadAccess,
                        PostAccess = this.Input.PostAccess,
                        ReplyAccess = this.Input.ReplyAccess,
                        PriorityAccess = this.Input.PriorityAccess,
                        PollAccess = this.Input.PollAccess,
                        VoteAccess = this.Input.VoteAccess,
                        ModeratorAccess = this.Input.ModeratorAccess,
                        EditAccess = this.Input.EditAccess,
                        DeleteAccess = this.Input.DeleteAccess
                    };

        int? id = this.Input.Id == 0 ? null : this.Input.Id;

        // save it
        await this.GetRepository<AccessMask>().SaveAsync(id, this.Input.Name, flags, this.Input.SortOrder);

        // get back to access masks administration
        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_AccessMasks);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int? i)
    {
        if (i is null or 0)
        {
            this.Input.SortOrder =
                (await this.GetRepository<AccessMask>().CountAsync(x => x.BoardID == this.PageBoardContext.PageBoardID) + 1)
                .ToType<short>();
        }
        else
        {
            var accessMask = await this.GetRepository<AccessMask>()
                .GetByIdAsync(i.Value);

            if (accessMask != null)
            {
                this.Input.Id = accessMask.ID;

                // get access mask properties
                this.Input.Name = accessMask.Name;
                this.Input.SortOrder = accessMask.SortOrder;

                // get flags
                this.Input.ReadAccess = accessMask.AccessFlags.ReadAccess;
                this.Input.PostAccess = accessMask.AccessFlags.PostAccess;
                this.Input.ReplyAccess = accessMask.AccessFlags.ReplyAccess;
                this.Input.PriorityAccess = accessMask.AccessFlags.PriorityAccess;
                this.Input.PollAccess = accessMask.AccessFlags.PollAccess;
                this.Input.VoteAccess = accessMask.AccessFlags.VoteAccess;
                this.Input.ModeratorAccess = accessMask.AccessFlags.ModeratorAccess;
                this.Input.EditAccess = accessMask.AccessFlags.EditAccess;
                this.Input.DeleteAccess = accessMask.AccessFlags.DeleteAccess;
            }
            else
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            }
        }

        return this.Page();
    }

    /// <summary>
    /// Only access masks of the current board can be edited (all handlers, the id is sent by the client).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        var id = context.HandlerArguments.TryGetValue("i", out var argument) && argument is int argumentId ? argumentId : this.Input?.Id;

        // a negative id is no new item either (it was not checked and the page failed)
        if (id is not (null or 0) && !this.GetRepository<AccessMask>().Exists(x => x.ID == id && x.BoardID == this.PageBoardContext.PageBoardID))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }
}