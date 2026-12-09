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

using Microsoft.AspNetCore.OutputCaching;

namespace YAF.Core.Controllers;

using System;
using System.IO;

using Microsoft.Extensions.Logging;

using YAF.Core.BasePages;
using YAF.Core.Helpers;
using YAF.Types.Models;

/// <summary>
/// The avatar images that are not files: the generated avatars and the avatars uploaded into the database.
/// </summary>
[Route("api/[controller]")]
public class AvatarController : ForumBaseController
{
    /// <summary>
    /// The output cache tag of the generated avatars.
    /// </summary>
    public const string CacheTag = "GeneratedAvatars";

    /// <summary>
    /// Gets the generated avatar of a user without an own avatar, in the style of the host settings (the initials,
    /// an identicon, a pattern...).
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="style">
    /// Another style than the one of the host settings (the preview of the styles in the host settings).
    /// </param>
    /// <returns>
    /// The SVG image, or not found when the user does not exist.
    /// </returns>
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ActionResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // one hour, a changed display name shows the new letters soon (creating the svg is cheap); saving another style
    // in the host settings removes the cached avatars (tag)
    [OutputCache(Duration = 3600, Tags = [CacheTag])]
    [HttpGet("GetTextAvatar")]
    public ActionResult GetTextAvatar(int userId, int? style = null)
    {
        try
        {
            var user = this.GetRepository<User>()
                .GetById(userId);

            if (user == null)
            {
                return this.NotFound();
            }

            var boardSettings = this.Get<BoardSettings>();

            string backgroundColor;

            if (user.UserFlags.IsGuest)
            {
                backgroundColor = "#0c7333";
            }
            else if (user.ProviderUserKey is { Length: >= 6 } key && key[..6].All(char.IsAsciiHexDigit))
            {
                backgroundColor = $"#{key[..6]}";
            }
            else
            {
                // no usable provider key, a color from the user id
                backgroundColor = $"#{(uint)user.ID * 2654435761u % 0xFFFFFF:x6}";
            }

            // the user key (the same picture after a new name), the id for users without key
            var seed = user.ProviderUserKey.IsSet() ? user.ProviderUserKey : user.ID.ToString();

            var svg = AvatarGenerator.CreateSvg(
                (AvatarStyle)(style ?? boardSettings.AvatarStyle),
                seed,
                user.DisplayOrUserName().GetAbbreviation(),
                backgroundColor,
                boardSettings.AvatarWidth,
                boardSettings.AvatarHeight);

            // the svg declares UTF-8
            var byteArray = Encoding.UTF8.GetBytes(svg);

            var stream = new MemoryStream(byteArray, 0, byteArray.Length);
            return new FileStreamResult(stream, "image/svg+xml");
        }
        catch (Exception x)
        {
            this.Get<ILogger<AvatarController>>()
                .Log(
                    this.PageBoardContext.PageUserID,
                    this,
                    $"Exception: {x}",
                    EventLogTypes.Information);

            return this.NotFound();
        }
    }

    /// <summary>
    /// Gets the uploaded avatar of a user that is stored in the database. Only image content types are served.
    /// </summary>
    /// <param name="userId">
    /// The User Id.
    /// </param>
    /// <returns>
    /// The image, or not found when the user does not exist or has no uploaded avatar.
    /// </returns>
    [HttpGet("GetResponseLocalAvatar")]
    public ActionResult GetResponseLocalAvatar(int userId)
    {
        try
        {
            var user = this.GetRepository<User>()
                .GetById(userId);

            if (user == null)
            {
                return this.NotFound();
            }

            var data = user.AvatarImage;

            // a user without uploaded avatar (the link is only used for uploaded avatars)
            if (data is null)
            {
                return this.NotFound();
            }

            // the stored type comes from the upload, only ever serve image types
            var contentType = user.AvatarImageType?.Trim().ToLowerInvariant() switch
            {
                "image/png" or "image/jpeg" or "image/gif" or "image/webp" or "image/bmp" => user.AvatarImageType.Trim()
                    .ToLowerInvariant(),
                "image/jpg" or "image/pjpeg" => "image/jpeg",
                null or "" => "image/jpeg",
                _ => "image/png"
            };

            var stream = new MemoryStream(data, 0, data.Length);
            return new FileStreamResult(stream, contentType);
        }
        catch (Exception x)
        {
            this.Get<ILogger<AvatarController>>()
                .Log(
                    this.PageBoardContext.PageUserID,
                    this,
                    $"Exception: {x}",
                    EventLogTypes.Information);

            return this.NotFound();
        }
    }
}