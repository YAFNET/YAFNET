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
using System.Linq;
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// The open appeals of the members against moderation actions that the moderator can decide (another moderator of
/// the forum than the one who made the decision, a suspension an administrator).
/// </summary>
public class AppealsModel : ModerateForumPage
{
    /// <summary>
    /// The most open appeals shown.
    /// </summary>
    private const int MaxAppeals = 100;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppealsModel"/> class.
    /// </summary>
    public AppealsModel()
        : base("MODERATION_LOG", ForumPages.Moderate_Appeals)
    {
    }

    /// <summary>
    /// Gets or sets the open appeals the user can decide.
    /// </summary>
    public List<ModerationAction> Appeals { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of the open appeals the user can not decide (the own decisions).
    /// </summary>
    public int Others { get; set; }

    /// <summary>
    /// Gets or sets the members and moderators of the appeals.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the topics of the appeals as they are now.
    /// </summary>
    public Dictionary<int, Topic> Topics { get; set; } = [];

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MODERATE_DEFAULT", "MODERATEINDEX_TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Moderate_Moderate));

        this.PageBoardContext.PageLinks.AddLink(this.GetText("MODERATION_LOG", "APPEALS_TITLE"));
    }

    /// <summary>
    /// Shows the open appeals.
    /// </summary>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Accepts an appeal: the action is undone where it can be undone.
    /// </summary>
    /// <param name="id">The moderation action.</param>
    /// <param name="answer">The answer to the member.</param>
    /// <returns>The page.</returns>
    public Task<IActionResult> OnPostAcceptAsync(int id, string answer)
    {
        return this.DecideAsync(id, true, answer);
    }

    /// <summary>
    /// Rejects an appeal (with an answer).
    /// </summary>
    /// <param name="id">The moderation action.</param>
    /// <param name="answer">The answer to the member.</param>
    /// <returns>The page.</returns>
    public Task<IActionResult> OnPostRejectAsync(int id, string answer)
    {
        return this.DecideAsync(id, false, answer);
    }

    /// <summary>
    /// Decides an appeal.
    /// </summary>
    /// <param name="id">The moderation action.</param>
    /// <param name="accept">Accept or reject the appeal.</param>
    /// <param name="answer">The answer to the member.</param>
    /// <returns>The page.</returns>
    private async Task<IActionResult> DecideAsync(int id, bool accept, string answer)
    {
        var action = await this.GetRepository<ModerationAction>().GetByIdAsync(id);

        if (action is null || action.BoardID != this.PageBoardContext.PageBoardID
                           || !await this.Get<IModerationLog>().CanDecideAsync(
                                  action,
                                  this.PageBoardContext.PageUserID,
                                  this.PageBoardContext.IsAdmin))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        // a rejection needs a reason
        if (!accept && (answer.IsNotSet() || answer.Trim().Length == 0))
        {
            this.PageBoardContext.SessionNotify(this.GetText("MODERATION_LOG", "ANSWER_MISSING"), MessageTypes.warning);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_Appeals);
        }

        await this.Get<IModerationLog>().DecideAsync(action, this.PageBoardContext.PageUserID, accept, answer);

        this.PageBoardContext.SessionNotify(
            this.GetText("MODERATION_LOG", accept ? "ACCEPTED_DONE" : "REJECTED_DONE"),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Moderate_Appeals);
    }

    /// <summary>
    /// Loads the open appeals the user can decide.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private async Task BindDataAsync()
    {
        var (open, _) = await this.Get<IModerationLog>().GetLogAsync(
                            this.PageBoardContext.PageBoardID,
                            this.PageBoardContext.PageUserID,
                            this.PageBoardContext.IsAdmin,
                            false,
                            true,
                            0,
                            MaxAppeals);

        foreach (var action in open.OrderBy(a => a.Appealed))
        {
            if (await this.Get<IModerationLog>().CanDecideAsync(
                    action,
                    this.PageBoardContext.PageUserID,
                    this.PageBoardContext.IsAdmin))
            {
                this.Appeals.Add(action);
            }
            else
            {
                this.Others++;
            }
        }

        var userIds = this.Appeals.Select(a => a.ModeratorID)
            .Concat(this.Appeals.Where(a => a.UserID.HasValue).Select(a => a.UserID.Value)).Distinct().ToList();

        if (userIds.Count > 0)
        {
            this.Users = this.GetRepository<User>().GetByIds(userIds).ToDictionary(u => u.ID);
        }

        var topicIds = this.Appeals.Where(a => a.TopicID.HasValue).Select(a => a.TopicID.Value).Distinct().ToList();

        if (topicIds.Count > 0)
        {
            this.Topics = this.GetRepository<Topic>().GetByIds(topicIds).ToDictionary(t => t.ID);
        }
    }
}
