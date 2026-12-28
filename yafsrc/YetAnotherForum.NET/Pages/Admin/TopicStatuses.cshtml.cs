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

using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// The Admin Topic Statuses page: the statuses the topics of the board can have.
/// </summary>
public class TopicStatusesModel : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TopicStatusesModel"/> class.
    /// </summary>
    public TopicStatusesModel()
        : base("ADMIN_TOPICSTATUSES", ForumPages.Admin_TopicStatuses)
    {
    }

    /// <summary>
    /// Gets or sets the statuses of the board.
    /// </summary>
    public List<TopicStatus> Statuses { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of the topics with a status (by the status id).
    /// </summary>
    public Dictionary<int, long> TopicCounts { get; set; } = [];

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        // administration index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_TOPICSTATUSES", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Shows the statuses.
    /// </summary>
    /// <returns>A task.</returns>
    public async Task OnGetAsync()
    {
        // not the cached list, the page shows the current state
        TopicStatusHelper.ClearCache(this.PageBoardContext);

        this.Statuses = TopicStatusHelper.List(this.PageBoardContext);

        foreach (var statusId in this.Statuses.ConvertAll(s => s.ID))
        {
            this.TopicCounts[statusId] = await this.GetRepository<Topic>().CountAsync(t => t.StatusID == statusId);
        }
    }

    /// <summary>
    /// Deletes a status, its topics have no status then.
    /// </summary>
    /// <param name="statusId">The status id.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int statusId)
    {
        // only statuses of the board
        var status = await this.GetRepository<TopicStatus>().GetSingleAsync(
                         s => s.ID == statusId && s.BoardID == this.PageBoardContext.PageBoardID);

        if (status != null)
        {
            await this.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { StatusID = null },
                t => t.StatusID == statusId);

            await this.GetRepository<TopicStatus>().DeleteAsync(s => s.ID == statusId);

            TopicStatusHelper.ClearCache(this.PageBoardContext);

            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted("MSG_DELETED", this.HtmlEncode(status.Name)),
                MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_TopicStatuses);
    }

    /// <summary>
    /// Gets the question of the delete dialog (names the number of the topics that lose the status).
    /// </summary>
    /// <param name="status">The status.</param>
    /// <returns>The question.</returns>
    public string GetDeleteText(TopicStatus status)
    {
        return this.GetTextFormatted(
            "CONFIRM_DELETE",
            this.HtmlEncode(status.Name),
            this.TopicCounts.GetValueOrDefault(status.ID));
    }
}
