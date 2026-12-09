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

using System.Threading.Tasks;

namespace YAF.Core.Controllers;

using Microsoft.AspNetCore.Authorization;

using System;
using System.Collections.Generic;

using YAF.Core.BasePages;
using YAF.Types.Constants;
using YAF.Types.Objects.Model;

/// <summary>
/// The ignore buttons of the posts: adds the author of a post to the ignore list of the current user or removes them from it.
/// </summary>
[EnableRateLimiting("fixed")]
[Authorize]
[Route("[controller]")]
public class IgnoredUserController : ForumBaseController
{
    /// <summary>
    /// Removes the author of a post from the ignore list of the current user. The post must be one of the posts
    /// of the page the user is on (the page data of the session).
    /// </summary>
    /// <param name="m">The message id.</param>
    /// <returns>A redirect to the post.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("RemoveIgnoredUser/{m:int}")]
    public async Task<IActionResult> RemoveIgnoredUser(int m)
    {
        try
        {
            if (this.PageBoardContext.IsGuest)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            var messages = this.Get<ISessionService>().GetPageData<List<PagedMessage>>();

            var source = messages.Find(message => message.MessageID == m);

            if (source == null)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            await this.Get<IUserIgnored>().RemoveIgnoredAsync(source.UserID);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = source.Topic });
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
        }
    }

    /// <summary>
    /// Adds the author of a post to the ignore list of the current user. The post must be one of the posts
    /// of the page the user is on (the page data of the session).
    /// </summary>
    /// <param name="m">The message id.</param>
    /// <returns>A redirect to the post.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("AddIgnoredUser/{m:int}")]
    public async Task<IActionResult> AddIgnoredUser(int m)
    {
        try
        {
            if (this.PageBoardContext.IsGuest)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            var messages = this.Get<ISessionService>().GetPageData<List<PagedMessage>>();

            var source = messages.Find(message => message.MessageID == m);

            if (source == null)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            await this.Get<IUserIgnored>().AddIgnoredAsync(source.UserID);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = source.Topic });
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
        }
    }
}