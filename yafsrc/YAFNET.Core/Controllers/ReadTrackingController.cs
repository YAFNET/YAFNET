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

 * http://www.apache.org/licenses/LICENSE-2.0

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
using YAF.Types.Attributes;

/// <summary>
/// The read tracking of the topic lists: the button of a topic row marks the topic as unread.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class ReadTrackingController : ForumBaseController
{
    /// <summary>
    /// Marks all posts of a topic as unread for the current user.
    /// </summary>
    /// <param name="t">The topic (the page data of the request carries the access of its forum).</param>
    /// <returns>OK, or not found (also without the access).</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("MarkUnread/{t:int}")]
    public async Task<IActionResult> MarkUnread([FromRoute] int t)
    {
        var topic = this.PageBoardContext.PageTopic;

        if (this.PageBoardContext.IsGuest || topic is null || topic.ID != t || !this.PageBoardContext.ForumReadAccess)
        {
            // like the other requests of the forum: a topic without access is not found
            return this.NotFound();
        }

        return await this.Get<IReadTrackCurrentUser>().MarkTopicUnreadAsync(topic.ForumID, t, null)
                   ? this.Ok()
                   : this.NotFound();
    }
}
