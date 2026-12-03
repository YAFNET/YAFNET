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

using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.BasePages;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The bookmarks of the posts: a user saves posts for later (the My Bookmarks page lists them).
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class BookmarkController : ForumBaseController
{
    /// <summary>
    /// Bookmarks a post, or removes the bookmark of a bookmarked post.
    /// </summary>
    /// <param name="messageId">The message id.</param>
    /// <returns>The new state of the bookmark.</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BookmarkInfo))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("Toggle/{messageId:int}")]
    public async Task<ActionResult<BookmarkInfo>> Toggle([FromRoute] int messageId)
    {
        var userId = this.PageBoardContext.PageUserID;

        if (this.PageBoardContext.IsGuest)
        {
            return this.NotFound();
        }

        var repository = this.GetRepository<Bookmark>();

        // a bookmark can always be removed, a new one only for a post the user can read
        if (!await repository.ExistsAsync(b => b.UserID == userId && b.MessageID == messageId))
        {
            var message = this.GetRepository<Message>().GetMessageWithAccess(messageId, userId)?.Item2;

            if (message is null || !MessageAccessHelper.CanViewMessage(message, userId, false))
            {
                return this.NotFound();
            }
        }

        var bookmarked = await repository.ToggleAsync(userId, messageId);

        var localization = this.Get<ILocalization>();

        return this.Ok(
            new BookmarkInfo
            {
                Bookmarked = bookmarked,
                Text = localization.GetText("BOOKMARKS", bookmarked ? "REMOVE" : "ADD"),
                Message = localization.GetText("BOOKMARKS", bookmarked ? "ADDED" : "REMOVED")
            });
    }
}
