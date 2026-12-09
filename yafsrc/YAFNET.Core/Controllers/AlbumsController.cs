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

using Microsoft.AspNetCore.Hosting;

using System;
using System.IO;
using System.Security.Cryptography;

using Microsoft.Extensions.Logging;

using Model;

using Types.Models;

using YAF.Core.BasePages;

/// <summary>
/// The images of the user albums. Only users who may view profiles get them.
/// </summary>
[Route("api/[controller]")]
public class Albums : ForumBaseController
{
    /// <summary>
    /// Gets an album image and counts the download.
    /// </summary>
    /// <param name="imageId">The image identifier.</param>
    /// <returns>The image, or not found when the user may not view profiles or the image does not exist.</returns>
    [Produces("image/png")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ActionResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetImage")]
    public async Task<ActionResult> GetImage(int imageId)
    {
        try
        {
            if (!this.ModelState.IsValid)
            {
                return this.NotFound();
            }

            // Check if user has access
            if (!this.Get<IPermissions>().Check(this.Get<BoardSettings>().ProfileViewPermissions))
            {
                return this.NotFound();
            }

            // ImageID
            var image = await this.GetRepository<UserAlbumImage>()
                .GetImageAsync(imageId);

            // an unknown image is no error (no event log entry)
            if (image is null || !IsImage(image.Item1))
            {
                return this.NotFound();
            }

            // add a download count...
            await this.GetRepository<UserAlbumImage>().IncrementDownloadAsync(
                imageId);

            // output stream...
            var stream = new FileStream(this.GetImageFileName(image), FileMode.Open, FileAccess.Read, FileShare.Read);

            return new FileStreamResult(stream, ImageContentType(image.Item1));
        }
        catch (Exception x)
        {
            this.Get<ILogger<Albums>>().Log(this.PageBoardContext.PageUserID, this, x, EventLogTypes.Information);

            return this.NotFound();
        }
    }

    /// <summary>
    /// Gets an album image for a preview (the download is not counted).
    /// </summary>
    /// <param name="imageId">The image identifier.</param>
    /// <returns>The image, or not found when the user may not view profiles or the image does not exist.</returns>
    [Produces("image/png")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ActionResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetImagePreview")]
    public async Task<ActionResult> GetImagePreview(int imageId)
    {
        try
        {
            if (!this.ModelState.IsValid)
            {
                return this.NotFound();
            }

            // Check if user has access
            if (!this.Get<IPermissions>().Check(this.Get<BoardSettings>().ProfileViewPermissions))
            {
                return this.NotFound();
            }

            // ImageID
            var image = await this.GetRepository<UserAlbumImage>()
                .GetImageAsync(imageId);

            // an unknown image is no error (no event log entry)
            if (image is null || !IsImage(image.Item1))
            {
                return this.NotFound();
            }

            // output stream...
            var stream = new FileStream(this.GetImageFileName(image), FileMode.Open, FileAccess.Read, FileShare.Read);

            return new FileStreamResult(stream, ImageContentType(image.Item1));
        }
        catch (Exception x)
        {
            this.Get<ILogger<Albums>>().Log(this.PageBoardContext.PageUserID, this, x, EventLogTypes.Information);

            return this.NotFound();
        }
    }

    /// <summary>
    /// Gets the cover image of an album: the chosen cover image, or a random image of the album when the album has no cover.
    /// </summary>
    /// <param name="albumId">The album identifier.</param>
    /// <param name="coverId">The image id of the cover, 0 for a random image of the album.</param>
    /// <returns>The image, or not found when the user may not view profiles or there is no image.</returns>
    [Produces("image/png")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ActionResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetAlbumCover")]
    public async Task<ActionResult> GetAlbumCover(int albumId, int coverId)
    {
        try
        {
            if (!this.ModelState.IsValid)
            {
                return this.NotFound();
            }

            // Check if user has access
            if (!this.Get<IPermissions>().Check(this.Get<BoardSettings>().ProfileViewPermissions))
            {
                return this.NotFound();
            }

            Tuple<UserAlbumImage, UserAlbum> image = null;

            // CoverID
            if (coverId == 0)
            {
                var album = this.GetRepository<UserAlbumImage>().List(albumId);

                if (!album.NullOrEmpty())
                {
                    image = await this.GetRepository<UserAlbumImage>()
                        .GetImageAsync(album[album.Count > 1 ? RandomNumberGenerator.GetInt32(album.Count) : 0].ID);
                }
            }
            else
            {
                image = await this.GetRepository<UserAlbumImage>()
                    .GetImageAsync(coverId);
            }

            if (image is null || !IsImage(image.Item1))
            {
                return this.NotFound();
            }

            var stream = new FileStream(this.GetImageFileName(image), FileMode.Open, FileAccess.Read, FileShare.Read);

            return new FileStreamResult(stream, ImageContentType(image.Item1));
        }
        catch (Exception x)
        {
            this.Get<ILogger<Albums>>().Log(this.PageBoardContext.PageUserID, this, x, EventLogTypes.Information);

            return this.NotFound();
        }
    }

    /// <summary>
    /// Checks whether an album image can be served: only images are served, never files with a text content type
    /// (e.g. html uploaded as album image).
    /// </summary>
    /// <param name="image">The album image.</param>
    /// <returns><c>true</c> if the file can be served as image.</returns>
    private static bool IsImage(UserAlbumImage image)
    {
        return image.ContentType.IsNotSet() || !image.ContentType.Contains("text", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Gets the file name of an album image in the uploads folder (new name with extension, or the old name).
    /// </summary>
    /// <param name="image">The image and its album.</param>
    /// <returns>Returns the full file name</returns>
    private string GetImageFileName(Tuple<UserAlbumImage, UserAlbum> image)
    {
        var uploadFolder = Path.Combine(this.Get<IWebHostEnvironment>().WebRootPath, this.Get<BoardFolders>().Uploads);

        var oldFileName = $"{uploadFolder}/{image.Item2.UserID}.{image.Item1.AlbumID}.{image.Item1.FileName}";
        var newFileName = $"{oldFileName}.yafalbum";

        // use the new fileName (with extension) if it exists...
        return System.IO.File.Exists(newFileName) ? newFileName : oldFileName;
    }

    /// <summary>
    /// Gets the content type an album image is served with: its own type when it is a raster image, otherwise png
    /// (never e.g. svg or html, which could contain script).
    /// </summary>
    /// <param name="image">The image.</param>
    /// <returns>Returns the content type</returns>
    private static string ImageContentType(UserAlbumImage image)
    {
        string[] rasterTypes = ["image/png", "image/jpeg", "image/gif", "image/webp", "image/bmp"];

        var contentType = image.ContentType?.Trim().ToLowerInvariant();

        return contentType is not null && rasterTypes.Contains(contentType) ? contentType : "image/png";
    }
}
