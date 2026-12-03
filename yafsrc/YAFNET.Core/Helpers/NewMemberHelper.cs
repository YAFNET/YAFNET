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
namespace YAF.Core.Helpers;

using System;
using System.Text.RegularExpressions;

using YAF.Configuration;
using YAF.Types.Models;

/// <summary>
/// The limits of new members (host settings "New members"): a member is new until the posts or the days the forum
/// asks for; admins and moderators never are.
/// </summary>
public static class NewMemberHelper
{
    /// <summary>
    /// A link without a protocol, or a link or an image in BB code.
    /// </summary>
    private readonly static Regex OtherLinks = new(
        @"\bwww\.[\w\-]+\.[\w\-]|\[(url|img|media)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Gets a value indicating whether the current user is a new member.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>Whether the user is new.</returns>
    public static bool IsNewMember(BoardContext context)
    {
        if (context.IsGuest || context.IsAdmin || context.IsModeratorInAnyForum)
        {
            return false;
        }

        return IsNewMember(context.PageUser, context.BoardSettings);
    }

    /// <summary>
    /// Gets a value indicating whether a user is new by the posts and the days (the moderation queue shows it).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="settings">The board settings.</param>
    /// <returns>Whether the user is new.</returns>
    public static bool IsNewMember(User user, BoardSettings settings)
    {
        if (user is null || user.UserFlags.IsGuest)
        {
            return false;
        }

        return settings.NewMemberPosts > 0 && user.NumPosts < settings.NewMemberPosts
               || settings.NewMemberDays > 0 && user.Joined > DateTime.UtcNow.AddDays(-settings.NewMemberDays);
    }

    /// <summary>
    /// Gets a value indicating whether the current user can not upload because of being new.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>Whether uploads are blocked.</returns>
    public static bool UploadsBlocked(BoardContext context)
    {
        return context.BoardSettings.NewMemberNoUploads && IsNewMember(context);
    }

    /// <summary>
    /// Gets a value indicating whether the current user can not send private messages because of being new.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>Whether private messages are blocked.</returns>
    public static bool PrivateMessagesBlocked(BoardContext context)
    {
        return context.BoardSettings.NewMemberNoPrivateMessages && IsNewMember(context);
    }

    /// <summary>
    /// Checks a post (or a signature) of the current user against the limits of new members.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="text">The text.</param>
    /// <param name="newPost">Whether it is a new post (counts for the posts a day).</param>
    /// <returns>The message why it is refused, or null.</returns>
    public static string CheckPost(BoardContext context, string text, bool newPost)
    {
        if (!IsNewMember(context))
        {
            return null;
        }

        var settings = context.BoardSettings;

        if (settings.NewMemberNoLinks && ContainsLink(text ?? string.Empty))
        {
            return context.Get<ILocalization>().GetText("NEW_MEMBER", "NO_LINKS");
        }

        if (!newPost || settings.NewMemberPostsPerDay <= 0)
        {
            return null;
        }

        var userId = context.PageUserID;
        var since = DateTime.UtcNow.AddDays(-1);

        var posts = context.GetRepository<Message>().Count(m => m.UserID == userId && m.Posted > since);

        return posts >= settings.NewMemberPostsPerDay
                   ? string.Format(context.Get<ILocalization>().GetText("NEW_MEMBER", "POSTS_PER_DAY"), settings.NewMemberPostsPerDay)
                   : null;
    }

    /// <summary>
    /// Gets a value indicating whether the text contains a link (an address, www. or a link or image BB code).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>Whether there is a link.</returns>
    public static bool ContainsLink(string text)
    {
        return UrlHelper.CountUrls(text) > 0 || OtherLinks.IsMatch(text);
    }
}
