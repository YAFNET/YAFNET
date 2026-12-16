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

namespace YAF.Pages;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Models;

/// <summary>
/// The moderation log: what the moderators did with posts, topics and accounts, and the appeals of the members.
/// Every member sees the actions about the own posts and account and can appeal against them.
/// </summary>
public class ModerationLogModel : ForumPage
{
    /// <summary>
    /// The entries of a page.
    /// </summary>
    public const int PageSize = 25;

    /// <summary>
    /// Initializes a new instance of the <see cref="ModerationLogModel"/> class.
    /// </summary>
    public ModerationLogModel()
        : base("MODERATION_LOG", ForumPages.ModerationLog)
    {
    }

    /// <summary>
    /// Gets or sets the entries of the page.
    /// </summary>
    public List<ModerationAction> Actions { get; set; } = [];

    /// <summary>
    /// Gets or sets the number of all entries.
    /// </summary>
    public long Count { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only the entries about the user are shown.
    /// </summary>
    public bool Mine { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only the entries with an open appeal are shown (moderators).
    /// </summary>
    public bool OpenAppeals { get; set; }

    /// <summary>
    /// Gets or sets the members and moderators of the entries.
    /// </summary>
    public Dictionary<int, User> Users { get; set; } = [];

    /// <summary>
    /// Gets or sets the topics of the entries as they are now (a deleted or erased topic is missing).
    /// </summary>
    public Dictionary<int, Topic> Topics { get; set; } = [];

    /// <summary>
    /// Gets or sets the entries with an open appeal the user can decide.
    /// </summary>
    public HashSet<int> Decidable { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether the user is a moderator (or administrator): sees the names of the
    /// moderators, the appeals and the answers.
    /// </summary>
    public bool IsModerator => this.PageBoardContext.IsAdmin || this.PageBoardContext.IsModeratorInAnyForum;

    /// <summary>
    /// Gets a value indicating whether the user sees the log of the forums (not only the own entries).
    /// </summary>
    public bool CanSeeLog =>
        this.IsModerator || this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.ShowModerationLogTo);

    /// <summary>
    /// Creates the page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.GetText("MODERATION_LOG", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Checks whether the user sees the name of the moderator of an entry.
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <returns><c>true</c> if the name is shown.</returns>
    public bool ShowModerator(ModerationAction action)
    {
        return this.IsModerator || this.PageBoardContext.BoardSettings.ShowModeratorNamesInLog
                                || action.ModeratorID == this.PageBoardContext.PageUserID;
    }

    /// <summary>
    /// Checks whether the user sees the appeal and the answer of an entry (the member and the moderators).
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <returns><c>true</c> if the texts are shown.</returns>
    public bool ShowAppeal(ModerationAction action)
    {
        return this.IsModerator || action.UserID == this.PageBoardContext.PageUserID;
    }

    /// <summary>
    /// Checks whether the user can appeal against an entry.
    /// </summary>
    /// <param name="action">The entry.</param>
    /// <returns><c>true</c> if the user can appeal.</returns>
    public bool CanAppeal(ModerationAction action)
    {
        return !this.PageBoardContext.IsGuest && this.Get<IModerationLog>().CanAppeal(action, this.PageBoardContext.PageUserID);
    }

    /// <summary>
    /// Shows the log.
    /// </summary>
    /// <param name="mine">Only the entries about the user.</param>
    /// <param name="open">Only the entries with an open appeal.</param>
    /// <returns>The page.</returns>
    public async Task<IActionResult> OnGetAsync(bool mine = false, bool open = false)
    {
        if (!this.CanSeeLog)
        {
            // every member sees the entries about the own posts and account
            if (this.PageBoardContext.IsGuest)
            {
                return this.Get<IPermissions>().HandleRequest(
                    (ViewPermissions)this.PageBoardContext.BoardSettings.ShowModerationLogTo);
            }

            mine = true;
        }

        this.Mine = mine && !this.PageBoardContext.IsGuest;
        this.OpenAppeals = open && this.IsModerator && !this.Mine;

        // the user has seen the actions and decided appeals
        if (this.Mine)
        {
            this.GetRepository<Activity>().UpdateModerationNotification(this.PageBoardContext.PageUserID);
        }

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Saves the appeal of the user against an entry.
    /// </summary>
    /// <param name="id">The entry.</param>
    /// <param name="appealText">Why the decision was wrong.</param>
    /// <returns>The entries of the user.</returns>
    public async Task<IActionResult> OnPostAppealAsync(int id, string appealText)
    {
        var action = await this.GetRepository<ModerationAction>().GetByIdAsync(id);

        if (action is null || action.BoardID != this.PageBoardContext.PageBoardID || this.PageBoardContext.IsGuest
            || action.UserID != this.PageBoardContext.PageUserID)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (appealText.IsNotSet() || appealText.Trim().Length == 0)
        {
            this.PageBoardContext.SessionNotify(this.GetText("MODERATION_LOG", "APPEAL_EMPTY"), MessageTypes.warning);
        }
        else if (await this.Get<IModerationLog>().AppealAsync(action, this.PageBoardContext.PageUserID, appealText))
        {
            this.PageBoardContext.SessionNotify(this.GetText("MODERATION_LOG", "APPEAL_SENT"), MessageTypes.success);
        }
        else
        {
            this.PageBoardContext.SessionNotify(this.GetText("MODERATION_LOG", "APPEAL_CLOSED"), MessageTypes.warning);
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.ModerationLog, new { mine = true });
    }

    /// <summary>
    /// Loads the entries of the page with their members, moderators and topics.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private async Task BindDataAsync()
    {
        var (actions, total) = await this.Get<IModerationLog>().GetLogAsync(
                                   this.PageBoardContext.PageBoardID,
                                   this.PageBoardContext.PageUserID,
                                   this.PageBoardContext.IsAdmin,
                                   this.Mine,
                                   this.OpenAppeals,
                                   this.PageBoardContext.PageIndex,
                                   PageSize);

        this.Actions = actions;
        this.Count = total;

        var userIds = actions.Select(a => a.ModeratorID)
            .Concat(actions.Where(a => a.UserID.HasValue).Select(a => a.UserID.Value))
            .Concat(actions.Where(a => a.DecidedBy.HasValue).Select(a => a.DecidedBy.Value)).Distinct().ToList();

        if (userIds.Count > 0)
        {
            this.Users = this.GetRepository<User>().GetByIds(userIds).ToDictionary(u => u.ID);
        }

        var topicIds = actions.Where(a => a.TopicID.HasValue).Select(a => a.TopicID.Value).Distinct().ToList();

        if (topicIds.Count > 0)
        {
            this.Topics = this.GetRepository<Topic>().GetByIds(topicIds).ToDictionary(t => t.ID);
        }

        if (this.IsModerator)
        {
            foreach (var action in actions.Where(a => a.AppealStatus == (int)AppealStatus.Open))
            {
                if (await this.Get<IModerationLog>().CanDecideAsync(
                        action,
                        this.PageBoardContext.PageUserID,
                        this.PageBoardContext.IsAdmin))
                {
                    this.Decidable.Add(action.ID);
                }
            }
        }
    }
}
