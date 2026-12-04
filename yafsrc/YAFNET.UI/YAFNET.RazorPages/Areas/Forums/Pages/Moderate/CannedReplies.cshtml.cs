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
namespace YAF.Pages.Moderate;

using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// The canned replies of the moderators: answers they use often, inserted on the reply page.
/// </summary>
public class CannedRepliesModel : ModerateForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CannedRepliesModel"/> class.
    /// </summary>
    public CannedRepliesModel()
        : base("CANNED_REPLIES", ForumPages.Moderate_CannedReplies)
    {
    }

    /// <summary>
    /// Gets or sets the canned replies.
    /// </summary>
    public List<CannedReply> Replies { get; set; } = [];

    /// <summary>
    /// Gets or sets the title of the saved reply.
    /// </summary>
    [BindProperty]
    public string Title { get; set; }

    /// <summary>
    /// Gets or sets the text of the saved reply.
    /// </summary>
    [BindProperty]
    public string Text { get; set; }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MODERATE_DEFAULT", "MODERATEINDEX_TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Moderate_Moderate));

        this.PageBoardContext.PageLinks.AddLink(this.GetText("CANNED_REPLIES", "TITLE"));
    }

    /// <summary>
    /// Shows the canned replies.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Replies = await CannedReplyHelper.ListAsync(this.PageBoardContext.PageBoardID);

        return this.Page();
    }

    /// <summary>
    /// Adds a canned reply (no id) or changes one.
    /// </summary>
    /// <param name="id">The id of the changed reply.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostSaveAsync(int? id)
    {
        var title = this.Title?.Trim();
        var text = this.Text?.Trim();

        if (title.IsNotSet() || text.IsNotSet())
        {
            this.PageBoardContext.SessionNotify(this.GetText("CANNED_REPLIES", "MISSING"), MessageTypes.warning);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_CannedReplies);
        }

        var repository = this.GetRepository<CannedReply>();

        if (id.HasValue)
        {
            var reply = await repository.GetByIdAsync(id.Value);

            if (reply is null || reply.BoardID != this.PageBoardContext.PageBoardID)
            {
                return this.Get<ILinkBuilder>().AccessDenied();
            }

            await repository.UpdateOnlyAsync(
                () => new CannedReply { Title = title.Truncate(100), Text = text.Truncate(4000) },
                c => c.ID == reply.ID);
        }
        else
        {
            if (await repository.CountAsync(c => c.BoardID == this.PageBoardContext.PageBoardID) >= CannedReplyHelper.MaxCount)
            {
                this.PageBoardContext.SessionNotify(
                    this.GetTextFormatted("TOO_MANY", CannedReplyHelper.MaxCount),
                    MessageTypes.warning);

                return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_CannedReplies);
            }

            await repository.InsertAsync(
                new CannedReply
                {
                    BoardID = this.PageBoardContext.PageBoardID,
                    Title = title.Truncate(100),
                    Text = text.Truncate(4000)
                });
        }

        this.PageBoardContext.SessionNotify(this.GetText("CANNED_REPLIES", "SAVED"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_CannedReplies);
    }

    /// <summary>
    /// Deletes a canned reply.
    /// </summary>
    /// <param name="id">The id.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await this.GetRepository<CannedReply>()
            .DeleteAsync(c => c.ID == id && c.BoardID == this.PageBoardContext.PageBoardID);

        this.PageBoardContext.SessionNotify(this.GetText("CANNED_REPLIES", "DELETED"), MessageTypes.info);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_CannedReplies);
    }
}
