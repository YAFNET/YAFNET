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

namespace YAF.Pages.Admin;

using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Filters;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// The Admin Edit Topic Status page.
/// </summary>
public class EditTopicStatusModel : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EditTopicStatusModel"/> class.
    /// </summary>
    public EditTopicStatusModel()
        : base("ADMIN_EDITTOPICSTATUS", ForumPages.Admin_EditTopicStatus)
    {
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditTopicStatusInputModel Input { get; set; }

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_TOPICSTATUSES", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_TopicStatuses));

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITTOPICSTATUS", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Only the statuses of the board can be edited.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        var id = context.HandlerArguments.TryGetValue("statusId", out var argument) && argument is int argumentId
                     ? argumentId
                     : this.Input?.Id;

        if (id is not (null or 0) && !this.GetRepository<TopicStatus>()
                .Exists(x => x.ID == id && x.BoardID == this.PageBoardContext.PageBoardID))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Shows a new or an existing status.
    /// </summary>
    /// <param name="statusId">The status id (none for a new status).</param>
    public void OnGet(int? statusId = null)
    {
        this.Input = new EditTopicStatusInputModel();

        var statuses = this.GetRepository<TopicStatus>().Get(s => s.BoardID == this.PageBoardContext.PageBoardID);

        if (statuses.Find(s => s.ID == statusId) is not { } status)
        {
            // a new status is the last one
            this.Input.SortOrder = statuses.Select(s => s.SortOrder).DefaultIfEmpty(0).Max() + 1;
            return;
        }

        this.Input.Id = status.ID;
        this.Input.Name = status.Name;
        this.Input.Color = status.Color;
        this.Input.Icon = status.Icon;
        this.Input.SortOrder = status.SortOrder;
        this.Input.ModeratorsOnly = status.ModeratorsOnly;
    }

    /// <summary>
    /// Saves the status.
    /// </summary>
    /// <returns>The list of the statuses, or the page with a message.</returns>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        var name = this.Input.Name?.Trim();

        // the values come from the client
        if (name.IsNotSet())
        {
            return this.Invalid("MSG_NAME");
        }

        if (!TopicStatusIcons.IsValid(this.Input.Icon))
        {
            return this.Invalid("MSG_ICON");
        }

        var status = new TopicStatus
        {
            ID = this.Input.Id,
            BoardID = this.PageBoardContext.PageBoardID,
            Name = name.Truncate(50),
            Color = TopicStatusHelper.IsValidColor(this.Input.Color)
                        ? this.Input.Color.ToLowerInvariant()
                        : new EditTopicStatusInputModel().Color,
            Icon = this.Input.Icon,
            SortOrder = this.Input.SortOrder,
            ModeratorsOnly = this.Input.ModeratorsOnly
        };

        if (status.ID > 0)
        {
            await this.GetRepository<TopicStatus>().UpdateAsync(status);
        }
        else
        {
            await this.GetRepository<TopicStatus>().InsertAsync(status);
        }

        TopicStatusHelper.ClearCache(this.PageBoardContext);

        this.PageBoardContext.SessionNotify(
            this.GetTextFormatted("MSG_SAVED", this.HtmlEncode(status.Name)),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_TopicStatuses);
    }

    /// <summary>
    /// Shows the page again with a message.
    /// </summary>
    /// <param name="tag">The tag of the message.</param>
    /// <returns>The page.</returns>
    private IActionResult Invalid(string tag)
    {
        this.PageBoardContext.Notify(this.GetText("ADMIN_EDITTOPICSTATUS", tag), MessageTypes.warning);

        return this.Page();
    }
}
