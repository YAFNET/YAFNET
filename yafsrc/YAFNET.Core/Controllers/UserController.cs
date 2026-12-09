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

namespace YAF.Core.Controllers;

using System;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Logging;

using YAF.Core.BasePages;
using YAF.Core.Context;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
/// The users for the user select boxes and the mentions of the editor.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class UserController : ForumBaseController
{
    /// <summary>
    /// Gets a page of 15 users of the current board, filtered by the search term. Only admins and forum moderators can call it.
    /// </summary>
    /// <param name="searchTopic">
    /// The search term and the page index.
    /// </param>
    /// <returns>
    /// The users as <see cref="SelectPagedOptions"/> (the display name or the user name), or not found for other users.
    /// </returns>
    [ValidateAntiForgeryToken]
    [HttpPost("GetUsers")]
    [OutputCache]
    public IActionResult GetUsers([FromBody] SearchTopic searchTopic)
    {
        if (!this.PageBoardContext.IsAdmin && !this.PageBoardContext.IsForumModerator)
        {
            return this.NotFound();
        }

        var users = this.Get<IAspNetUsersHelper>().GetUsersPaged(
            this.PageBoardContext.PageBoardID,
            searchTopic.Page,
            15,
            searchTopic.SearchTerm,
            null,
            null,
            false,
            null,
            null,
            false);

        var usersList = (from PagedUser user in users
            select new SelectOptions {
                text = this.PageBoardContext.BoardSettings.EnableDisplayName
                    ? user.DisplayName
                    : user.Name,
                id = user.UserID.ToString()
            }).ToList();

        var pagedUsers = new SelectPagedOptions {
            Total = !users.NullOrEmpty() ? users.FirstOrDefault()!.TotalRows : 0,
            Results = usersList
        };

        return this.Ok(pagedUsers);
    }

    /// <summary>
    /// Gets the users for the mentions of the editor: up to 20 approved members of the current board whose name starts
    /// with the search text (at least 3 characters), without the users the current user ignores.
    /// </summary>
    /// <param name="users">The search text.</param>
    /// <returns>
    /// The id, name and avatar of each user (an empty list for a search text that is too short), or not found when
    /// there is no board context or the search failed.
    /// </returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetMentionUsers")]
    [OutputCache]
    public async Task<ActionResult> GetMentionUsers(string users)
    {
        try
        {
            // Check if user has access
            if (BoardContext.Current == null)
            {
                return this.NotFound();
            }

            var searchQuery = users?.Trim();

            // the editor asks after 3 characters, a shorter search would list (almost) all users
            if (searchQuery.IsNotSet() || searchQuery.Length < 3)
            {
                return this.Ok(Array.Empty<object>());
            }

            var boardId = this.PageBoardContext.PageBoardID;

            var usersList = this.PageBoardContext.BoardSettings.EnableDisplayName
                                ? await this.GetRepository<User>().GetAsync(
                                      user => user.BoardID == boardId && user.DisplayName.StartsWith(searchQuery))
                                : await this.GetRepository<User>().GetAsync(
                                      user => user.BoardID == boardId && user.Name.StartsWith(searchQuery));

            var userIgnoredList = await this.Get<IUserIgnored>().UserIgnoredListAsync(BoardContext.Current.PageUserID);

            var userList = usersList.AsEnumerable().Where(u =>
                !userIgnoredList.Contains(u.ID) && u.BoardID == BoardContext.Current.PageBoardID &&
                !u.UserFlags.IsDeleted && u.UserFlags.IsApproved && !u.UserFlags.IsGuest).Take(20).Select(
                u => new {
                    id = u.ID,
                    name = u.DisplayOrUserName(),
                    avatar = this.Get<IAvatars>().GetAvatarUrlForUser(u)
                });

            return this.Ok(userList);
        }
        catch (Exception x)
        {
            this.Get<ILogger<UserController>>()
                .Log(BoardContext.Current != null ? this.PageBoardContext.PageUserID : null, this, x,
                    EventLogTypes.Information);

            return this.NotFound();
        }
    }
}