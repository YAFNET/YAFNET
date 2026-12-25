/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System;
using System.Collections.Generic;

namespace YAF.Core.Services;

using System.IO;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;

using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// Gets the urls of the avatars of the users: the uploaded image (if the board allows uploads), a local avatar path,
/// or the generated text avatar.
/// </summary>
public class Avatars : IAvatars, IHaveServiceLocator
{
    /// <summary>
    /// The board settings.
    /// </summary>
    private readonly BoardSettings boardSettings;

    /// <summary>
    /// Initializes a new instance of the <see cref="Avatars"/> class.
    /// </summary>
    /// <param name="boardSettings">
    /// The board settings.
    /// </param>
    /// <param name="serviceLocator">
    /// The service Locator.
    /// </param>
    public Avatars(BoardSettings boardSettings, IServiceLocator serviceLocator)
    {
        this.boardSettings = boardSettings;
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets the avatar url of the current user.
    /// </summary>
    /// <returns>
    /// The avatar url.
    /// </returns>
    public string GetAvatarUrlForCurrentUser()
    {
        return this.GetAvatarUrlForUser(BoardContext.Current.PageUser);
    }

    /// <summary>
    /// Gets the avatar url of a user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The avatar url.
    /// </returns>
    public string GetAvatarUrlForUser(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return this.GetAvatarUrlForUser(user.ID, user.Avatar, user.AvatarImage != null);
    }

    /// <summary>
    /// Gets the avatar url of a user: the uploaded image (if the board allows uploads), the avatar path if it is a
    /// local path, otherwise the generated text avatar.
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="avatarString">
    /// The avatar path of the user.
    /// </param>
    /// <param name="hasAvatarImage">
    /// Whether the user has an uploaded avatar image.
    /// </param>
    /// <returns>
    /// The avatar url.
    /// </returns>
    public string GetAvatarUrlForUser(int userId, string avatarString, bool hasAvatarImage)
    {
        var avatarUrl = string.Empty;

        if (this.boardSettings.AvatarUpload && hasAvatarImage)
        {
            avatarUrl = this.Get<IUrlHelper>().Action(
                "GetResponseLocalAvatar",
                "Avatar",
                new { userId });
        }
        // only local paths, "//host/..." would load the avatar from another site
        else if (avatarString.IsSet() && avatarString.StartsWith('/') && !avatarString.StartsWith("//"))
        {
            avatarUrl = avatarString;
        }

        // Return NoAvatar Image is no Avatar available for that user.
        if (avatarUrl.IsNotSet())
        {
            avatarUrl = this.Get<IUrlHelper>().Action(
                "GetTextAvatar",
                "Avatar",
                new { userId });
        }

        return avatarUrl;
    }

    /// <summary>
    /// Gets the avatar urls of many users with one query (e.g. the last posters of a list).
    /// </summary>
    /// <param name="userIds">
    /// The user ids.
    /// </param>
    /// <returns>
    /// The avatar url of each user id (users that do not exist are left out).
    /// </returns>
    public IReadOnlyDictionary<int, string> GetAvatarUrlsForUsers(IEnumerable<int> userIds)
    {
        var ids = userIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        // only the columns of the avatar, not the uploaded images
        var avatars = this.GetRepository<User>().DbAccess.Execute(
            db =>
            {
                var expression = db.From<User>();

                // the conditional becomes a CASE, a bare comparison is no column for every database (like the message list)
#pragma warning disable S1125
                expression.Where(u => Sql.In(u.ID, ids)).Select(
                    u => new { u.ID, u.Avatar, HasAvatarImage = u.AvatarImage != null ? true : false });
#pragma warning restore S1125

                return db.Select<UserAvatar>(expression);
            });

        return avatars.ToDictionary(
            avatar => avatar.ID,
            avatar => this.GetAvatarUrlForUser(avatar.ID, avatar.Avatar, avatar.HasAvatarImage));
    }

    /// <summary>
    /// Removes the avatar of the user; an uploaded avatar file in the uploads folder is deleted.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> representing the asynchronous operation.
    /// </returns>
    public async Task DeleteAvatarAsync(int userId)
    {
        var user = await this.GetRepository<User>().GetByIdAsync(userId);

        // Delete File if Avatar was uploaded, only files inside the uploads folder
        if (user.Avatar.IsSet() && user.Avatar.StartsWith('/'))
        {
            var webRootPath = this.Get<IWebHostEnvironment>().WebRootPath;

            var uploadsFolder = Path.GetFullPath(
                Path.Combine(webRootPath, this.Get<BoardFolders>().Uploads))
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            var filePath = Path.GetFullPath(
                Path.Combine(webRootPath, user.Avatar.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

            if (filePath.StartsWith(uploadsFolder, StringComparison.OrdinalIgnoreCase) && File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

        await this.GetRepository<User>().ClearAvatarAsync(userId);
    }
}