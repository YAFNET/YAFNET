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
using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
/// The permissions of a forum (the flags of the access masks, see <see cref="AccessFlags.Flags"/>).
/// </summary>
public static class ForumPermissions
{
    /// <summary>
    /// Gets the permissions in the order of the access masks.
    /// </summary>
    public static IReadOnlyList<AccessFlags.Flags> All { get; } =
    [
        AccessFlags.Flags.ReadAccess, AccessFlags.Flags.PostAccess, AccessFlags.Flags.ReplyAccess,
        AccessFlags.Flags.PriorityAccess, AccessFlags.Flags.PollAccess, AccessFlags.Flags.VoteAccess,
        AccessFlags.Flags.ModeratorAccess, AccessFlags.Flags.EditAccess, AccessFlags.Flags.DeleteAccess
    ];
}

/// <summary>
/// An access mask that applies to a user (or a role) in a forum: the mask of one of the roles in the forum, or the
/// mask of the user in the forum.
/// </summary>
/// <param name="GroupId">The role, <see langword="null"/> for the mask of the user.</param>
/// <param name="GroupName">The name of the role.</param>
/// <param name="AccessMaskId">The access mask.</param>
/// <param name="AccessMaskName">The name of the access mask.</param>
/// <param name="Flags">The permissions of the access mask.</param>
public record AccessSource(int? GroupId, string GroupName, int AccessMaskId, string AccessMaskName, int Flags)
{
    /// <summary>
    /// Gets whether the mask gives the permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>Whether the mask gives it.</returns>
    public bool Gives(AccessFlags.Flags permission) => (this.Flags & (int)permission) == (int)permission;
}

/// <summary>
/// The access of a user (or a role) to a forum and where it comes from.
/// </summary>
public class ForumAccessExplanation
{
    /// <summary>
    /// Gets or sets the forum.
    /// </summary>
    public Forum Forum { get; set; }

    /// <summary>
    /// Gets or sets the category of the forum.
    /// </summary>
    public Category Category { get; set; }

    /// <summary>
    /// Gets or sets the depth of the forum (0: forum of the category, 1: sub forum).
    /// </summary>
    public int Depth { get; set; }

    /// <summary>
    /// Gets or sets the access masks that apply (the access is all permissions of them together).
    /// </summary>
    public List<AccessSource> Sources { get; set; } = [];

    /// <summary>
    /// Gets the permissions (all permissions of the masks together).
    /// </summary>
    public int Flags => this.Sources.Aggregate(0, (flags, source) => flags | source.Flags);

    /// <summary>
    /// Gets whether the access has the permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>Whether the permission is given.</returns>
    public bool Has(AccessFlags.Flags permission) => (this.Flags & (int)permission) == (int)permission;

    /// <summary>
    /// Gets the masks that give the permission.
    /// </summary>
    /// <param name="permission">The permission.</param>
    /// <returns>The masks.</returns>
    public List<AccessSource> GrantedBy(AccessFlags.Flags permission) =>
        [.. this.Sources.Where(source => source.Gives(permission))];

    /// <summary>
    /// Gets whether the forum is locked for the user: new topics and replies need the moderator access.
    /// </summary>
    public bool LockedForUser => this.Forum.ForumFlags.IsLocked && !this.Has(AccessFlags.Flags.ModeratorAccess);
}

/// <summary>
/// The access of a user or of a role to all forums of a board.
/// </summary>
public class AccessExplanation
{
    /// <summary>
    /// Gets or sets the user (<see langword="null"/> for a role).
    /// </summary>
    public User User { get; set; }

    /// <summary>
    /// Gets or sets the roles: the roles of the user, or the checked role.
    /// </summary>
    public List<Group> Groups { get; set; } = [];

    /// <summary>
    /// Gets or sets the forums.
    /// </summary>
    public List<ForumAccessExplanation> Forums { get; set; } = [];

    /// <summary>
    /// Gets whether one of the roles is an administrator role.
    /// </summary>
    public bool IsAdmin => this.Groups.Exists(g => new GroupFlags(g.Flags).IsAdmin);

    /// <summary>
    /// Gets whether one of the roles allows uploads.
    /// </summary>
    public bool UploadAccess => this.Groups.Exists(g => new GroupFlags(g.Flags).AllowUpload);

    /// <summary>
    /// Gets whether one of the roles allows downloads.
    /// </summary>
    public bool DownloadAccess => this.Groups.Exists(g => new GroupFlags(g.Flags).AllowDownload);

    /// <summary>
    /// Gets the forums the user can read.
    /// </summary>
    public int ReadableForums => this.Forums.Count(f => f.Has(AccessFlags.Flags.ReadAccess));
}

/// <summary>
/// Explains the access of a user or a role: for every forum the access masks of the roles and of the user, the
/// permissions are all permissions of these masks together (like the access of the forum pages).
/// </summary>
public static class AccessExplainer
{
    /// <summary>
    /// Explains the access of a user.
    /// </summary>
    /// <param name="context">The board context (repositories).</param>
    /// <param name="boardId">The board.</param>
    /// <param name="user">The user.</param>
    /// <returns>The access to all forums of the board.</returns>
    public static AccessExplanation ForUser(BoardContext context, int boardId, User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var groupIds = context.GetRepository<UserGroup>().Get(ug => ug.UserID == user.ID).Select(ug => ug.GroupID)
            .ToList();

        var groups = context.GetRepository<Group>().Get(g => g.BoardID == boardId).Where(g => groupIds.Contains(g.ID))
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Name).ToList();

        var userMasks = context.GetRepository<UserForum>().Get(uf => uf.UserID == user.ID);

        return Build(context, boardId, groups, userMasks, user);
    }

    /// <summary>
    /// Explains the access of the members of a role (only the role, without other roles or user masks).
    /// </summary>
    /// <param name="context">The board context (repositories).</param>
    /// <param name="boardId">The board.</param>
    /// <param name="group">The role.</param>
    /// <returns>The access to all forums of the board.</returns>
    public static AccessExplanation ForGroup(BoardContext context, int boardId, Group group)
    {
        ArgumentNullException.ThrowIfNull(group);

        return Build(context, boardId, [group], [], null);
    }

    /// <summary>
    /// Builds the explanation from the roles and the user masks.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="boardId">The board.</param>
    /// <param name="groups">The roles.</param>
    /// <param name="userMasks">The masks of the user in the forums.</param>
    /// <param name="user">The user, <see langword="null"/> for a role.</param>
    /// <returns>The explanation.</returns>
    private static AccessExplanation Build(
        BoardContext context,
        int boardId,
        List<Group> groups,
        List<UserForum> userMasks,
        User user)
    {
        var masks = context.GetRepository<AccessMask>().Get(m => m.BoardID == boardId).ToDictionary(m => m.ID);

        var groupIds = groups.Select(g => g.ID).ToList();

        var forumAccess = groupIds.Count == 0
                              ? []
                              : context.GetRepository<ForumAccess>().Get(fa => Sql.In(fa.GroupID, groupIds));

        var categories = context.GetRepository<Category>().Get(c => c.BoardID == boardId)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToList();

        var categoryIds = categories.Select(c => c.ID).ToList();

        var forums = categoryIds.Count == 0
                         ? []
                         : context.GetRepository<Forum>().Get(f => Sql.In(f.CategoryID, categoryIds));

        var result = new AccessExplanation { User = user, Groups = groups };

        foreach (var category in categories)
        {
            AddForums(category, null, 0);
        }

        return result;

        void AddForums(Category category, int? parentId, int depth)
        {
            foreach (var forum in forums.Where(f => f.CategoryID == category.ID && f.ParentID == parentId)
                         .OrderBy(f => f.SortOrder).ThenBy(f => f.Name))
            {
                var explanation = new ForumAccessExplanation { Forum = forum, Category = category, Depth = depth };

                foreach (var access in forumAccess.Where(fa => fa.ForumID == forum.ID))
                {
                    if (masks.TryGetValue(access.AccessMaskID, out var mask))
                    {
                        var group = groups.Find(g => g.ID == access.GroupID);

                        explanation.Sources.Add(new AccessSource(group.ID, group.Name, mask.ID, mask.Name, mask.Flags));
                    }
                }

                foreach (var access in userMasks.Where(uf => uf.ForumID == forum.ID))
                {
                    if (masks.TryGetValue(access.AccessMaskID, out var mask))
                    {
                        explanation.Sources.Add(new AccessSource(null, null, mask.ID, mask.Name, mask.Flags));
                    }
                }

                result.Forums.Add(explanation);

                // the sub forums (a sub forum can't have a parent of its own sub forums: depth is limited)
                if (depth < 5)
                {
                    AddForums(category, forum.ID, depth + 1);
                }
            }
        }
    }
}
