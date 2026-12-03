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

using YAF.Types.Flags;

/// <summary>
/// The rules of wiki posts: the members who can reply in the forum can edit a wiki post.
/// </summary>
public static class WikiPostHelper
{
    /// <summary>
    /// Gets whether the current user can edit the post as a wiki post (not the own post): a registered member with
    /// the reply and edit access of the forum, the post, topic and forum are not locked and the post not deleted
    /// (the time limit for editing own posts does not apply).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="messageFlags">The flags of the post.</param>
    /// <param name="topicFlags">The flags of the topic.</param>
    /// <param name="forumFlags">The flags of the forum.</param>
    /// <returns>Whether the post can be edited as a wiki post.</returns>
    public static bool CanEditAsWiki(
        BoardContext context,
        MessageFlags messageFlags,
        TopicFlags topicFlags,
        ForumFlags forumFlags)
    {
        return messageFlags.IsWiki && !messageFlags.IsLocked && !messageFlags.IsDeleted && !topicFlags.IsLocked
               && !forumFlags.IsLocked && !context.IsGuest && context.MembershipUser != null
               && context.ForumReplyAccess && context.ForumEditAccess;
    }

    /// <summary>
    /// Gets whether the current user can make the post a wiki post or a normal post again: the author (not a guest)
    /// or a moderator of the forum, not a deleted post.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="authorId">The author of the post.</param>
    /// <param name="messageFlags">The flags of the post.</param>
    /// <returns>Whether the wiki state can be changed.</returns>
    public static bool CanChangeWiki(BoardContext context, int authorId, MessageFlags messageFlags)
    {
        return !messageFlags.IsDeleted && !context.IsGuest && context.MembershipUser != null
               && (context.ForumModeratorAccess || authorId == context.PageUserID && context.ForumEditAccess);
    }
}
