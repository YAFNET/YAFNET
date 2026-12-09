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

namespace YAF.Core.Controllers.Modals;

using System.Threading.Tasks;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The dialogs of the admin page that edits a medal: awards the medal to users and groups.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_EditMedal)]
public class MedalController : ForumBaseController
{
    /// <summary>
    /// Awards the medal to a user, or changes the award when the user has the medal already. A new award sends an email
    /// to the user when the board setting is on. Only admins with access to the edit medal page can call it.
    /// </summary>
    /// <param name="model">The user, the medal and the settings of the award.</param>
    /// <returns>OK, a warning message for the dialog when no user was chosen, or bad request when the medal or the user does not belong to the board.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("EditUserMedal")]
    public async Task<IActionResult> EditUserMedalAsync([FromBody] UserMedalEditModal model)
    {
        if (model.UserID == 0)
        {
            // no username, nor userID specified
            return this.Ok(
                new MessageModalNotification(this.GetText("ADMIN_EDITMEDAL", "MSG_VALID_USER"), MessageTypes.warning));
        }

        // the ids are sent by the client, medal and user must belong to the board
        if (!this.IsBoardMedal(model.MedalId)
            || !await this.GetRepository<User>().ExistsAsync(u => u.ID == model.UserID && u.BoardID == this.PageBoardContext.PageBoardID))
        {
            return this.BadRequest();
        }

        // a medal can only be awarded once to a user, awarding it again updates the award
        var alreadyAwarded = await this.GetRepository<UserMedal>()
            .ExistsAsync(m => m.UserID == model.UserID && m.MedalID == model.MedalId);

        if (model.UserName.IsSet() || alreadyAwarded)
        {
            // Add Medal to user
            this.GetRepository<UserMedal>().Save(
                model.UserID,
                model.MedalId,
                model.UserMessage,
                model.UserHide,
                (byte)System.Math.Clamp(model.UserSortOrder, 0, 255));
        }
        else
        {
            // update user medal
            this.GetRepository<UserMedal>().SaveNew(
                model.UserID,
                model.MedalId,
                model.UserMessage,
                model.UserHide,
                (byte)System.Math.Clamp(model.UserSortOrder, 0, 255));

            if (this.PageBoardContext.BoardSettings.EmailUserOnMedalAward)
            {
                await this.Get<ISendNotification>().ToUserWithNewMedalAsync(model.UserID, model.MedalName);
            }
        }

        // clear cache...
        // remove user from cache...
        this.Get<IDataCache>().Remove(string.Format(Constants.Cache.UserMedals, model.UserID));

        return this.Ok();
    }

    /// <summary>
    /// Awards the medal to a group, or changes the award when the group has the medal already. Only admins with access
    /// to the edit medal page can call it.
    /// </summary>
    /// <param name="model">The group, the medal and the settings of the award.</param>
    /// <returns>OK, or bad request when the medal or the group does not belong to the board.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("EditGroupMedal")]
    public IActionResult EditGroupMedal([FromBody] GroupMedalEditModal model)
    {
        // the ids are sent by the client, medal and group must belong to the board
        if (!this.IsBoardMedal(model.MedalId)
            || !this.GetRepository<Group>().Exists(g => g.ID == model.GroupId && g.BoardID == this.PageBoardContext.PageBoardID))
        {
            return this.BadRequest();
        }

        // a medal can only be awarded once to a group, awarding it again updates the award
        var alreadyAwarded = this.GetRepository<GroupMedal>()
            .Exists(m => m.GroupID == model.GroupId && m.MedalID == model.MedalId);

        if (model.GroupName.IsSet() || alreadyAwarded)
        {
            this.GetRepository<GroupMedal>().Save(
                model.GroupId,
                model.MedalId,
                model.GroupMessage,
                model.GroupHide,
                (byte)System.Math.Clamp(model.GroupSortOrder, 0, 255));
        }
        else
        {
            this.GetRepository<GroupMedal>().SaveNew(
                model.GroupId,
                model.MedalId,
                model.GroupMessage,
                model.GroupHide,
                (byte)System.Math.Clamp(model.GroupSortOrder, 0, 255));
        }

        // the medals of all members of the group are cached
        this.Get<IRaiseEvent>().Raise(new ClearMedalsCacheEvent());

        return this.Ok();
    }

    /// <summary>
    /// Checks if the medal belongs to the current board.
    /// </summary>
    /// <param name="medalId">The medal identifier.</param>
    /// <returns><see langword="true"/> if the medal belongs to the current board.</returns>
    private bool IsBoardMedal(int medalId)
    {
        return this.GetRepository<Medal>().Exists(m => m.ID == medalId && m.BoardID == this.PageBoardContext.PageBoardID);
    }
}