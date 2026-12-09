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
using System.Collections.Generic;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.BasePages;
using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The friend buttons of the posts and the profiles: sends friend requests and removes friends.
/// </summary>
[EnableRateLimiting("fixed")]
[Authorize]
[Route("[controller]")]
public class FriendsController : ForumBaseController
{
    /// <summary>
    /// Sends a friend request to the author of a post (when the author has sent a request to the current user already,
    /// the two are friends now). The post must be one of the posts of the page the user is on (the page data of the session).
    /// </summary>
    /// <param name="m">The message id.</param>
    /// <returns>A redirect to the post, or access denied when the request can't be sent to the author.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("AddFriend/{m:int}")]
    public IActionResult AddFriend(int m)
    {
        try
        {
            var messages = this.Get<ISessionService>().GetPageData<List<PagedMessage>>();

            var source = messages.Find(message => message.MessageID == m);

            if (source == null)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            // the same rules as for showing the button
            if (!this.CanSendFriendRequest(this.GetRepository<User>().GetById(source.UserID)))
            {
                return this.Get<ILinkBuilder>().AccessDenied();
            }

            var userName = this.PageBoardContext.BoardSettings.EnableDisplayName ? source.DisplayName : source.UserName;

            this.PageBoardContext.SessionNotify(
                this.Get<IFriends>().AddRequest(source.UserID)
                    ? this.GetTextFormatted(
                        "NOTIFICATION_BUDDYAPPROVED_MUTUAL",
                        this.HtmlEncode(userName))
                    : this.GetText("NOTIFICATION_BUDDYREQUEST"),
                MessageTypes.success);

            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Post,
                new {m, name = source.Topic});
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new {m, name = "Topic" });
        }
    }

    /// <summary>
    /// Sends a friend request to a user from the profile page (when the user has sent a request to the current user
    /// already, the two are friends now).
    /// </summary>
    /// <param name="u">The user id.</param>
    /// <returns>A redirect to the profile of the user, to the info page when the user does not exist, or access denied
    /// when the request can't be sent to the user.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("AddFriendRequest/{u:int}")]
    public IActionResult AddFriendRequest(int u)
    {
        try
        {
            var user = this.GetRepository<User>().GetById(u);

            if (user == null)
            {
                return this.Get<ILinkBuilder>().Redirect(
                    ForumPages.Info,
                    new { info = InfoMessage.Invalid.ToType<int>() });
            }

            // the same rules as for showing the button
            if (!this.CanSendFriendRequest(user))
            {
                return this.Get<ILinkBuilder>().AccessDenied();
            }

            this.PageBoardContext.SessionNotify(
                this.Get<IFriends>().AddRequest(user.ID)
                    ? this.GetTextFormatted(
                        "NOTIFICATION_BUDDYAPPROVED_MUTUAL",
                        this.HtmlEncode(user.DisplayOrUserName()))
                    : this.GetText("NOTIFICATION_BUDDYREQUEST"),
                MessageTypes.success);

            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.UserProfile,
                new { u, name = user.DisplayOrUserName() });
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Info,
                new { info = InfoMessage.Invalid.ToType<int>() });
        }
    }

    /// <summary>
    /// Removes the author of a post from the friends of the current user. The post must be one of the posts of the page the user is on (the page data of the session).
    /// </summary>
    /// <param name="m">The message id.</param>
    /// <returns>A redirect to the post.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("RemoveFriend/{m:int}")]
    public IActionResult RemoveFriend(int m)
    {
        try
        {
            var messages = this.Get<ISessionService>().GetPageData<List<PagedMessage>>();

            var source = messages.Find(message => message.MessageID == m);

            if (source == null)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            var removedName = this.Get<IFriends>().Remove(source.UserID);

            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted(
                    "REMOVEBUDDY_NOTIFICATION",
                    this.HtmlEncode(removedName)),
                MessageTypes.success);

            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Post,
                new {m, name = source.Topic});
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new {m, name = "Topic" });
        }
    }

    /// <summary>
    /// Removes a user from the friends of the current user (the button of the profile page).
    /// </summary>
    /// <param name="u">The user id.</param>
    /// <returns>A redirect to the profile of the user, or to the info page when the user does not exist.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("RemoveBuddy/{u:int}")]
    public IActionResult RemoveBuddy(int u)
    {
        try
        {
            var user = this.GetRepository<User>().GetById(u);

            if (user == null)
            {
                return this.Get<ILinkBuilder>().Redirect(
                    ForumPages.Info,
                    new { info = InfoMessage.Invalid.ToType<int>() });
            }

            var removedName = this.Get<IFriends>().Remove(user.ID);

            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted(
                    "REMOVEBUDDY_NOTIFICATION",
                    this.HtmlEncode(removedName)),
                MessageTypes.success);

            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.UserProfile,
                new { u, name = user.DisplayOrUserName() });
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Info,
                new { info = InfoMessage.Invalid.ToType<int>() });
        }
    }

    /// <summary>
    /// Checks if the current user can send a friend request to the user (the button is only shown then,
    /// the request can be sent without it).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns><see langword="true"/> if the request can be sent.</returns>
    private bool CanSendFriendRequest(User user)
    {
        return this.PageBoardContext.BoardSettings.EnableBuddyList && !this.PageBoardContext.IsGuest
                                                                   && user is not null
                                                                   && user.ID != this.PageBoardContext.PageUserID
                                                                   && user.BoardID == this.PageBoardContext.PageBoardID
                                                                   && !user.UserFlags.IsGuest
                                                                   && user.UserFlags.IsApproved
                                                                   && !user.UserFlags.IsDeleted
                                                                   && !user.Block.BlockFriendRequests;
    }
}
