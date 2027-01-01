/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
* Copyright (C) 2014-2027 Ingo Herbote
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

using System.Threading.Tasks;

namespace YAF.Core.Services;

using System.IO;

using Model;

using Types.Models;

/// <summary>
/// Changes and deletes the albums and album images of the users.
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="userAlbumRepository">The user album repository.</param>
/// <param name="userAlbumImageRepository">The user album image repository.</param>
public class Album(
    BoardContext boardContext,
    IRepository<UserAlbum> userAlbumRepository,
    IRepository<UserAlbumImage> userAlbumImageRepository) : IAlbum
{
    /// <summary>
    /// Deletes an album with all its images, only the owner's albums.
    /// </summary>
    /// <param name="uploadFolder">The upload folder.</param>
    /// <param name="albumId">The album id.</param>
    /// <param name="userId">The user id (the owner of the album).</param>
    public async Task AlbumDeleteAsync(string uploadFolder,
        int albumId,
        int userId)
    {
        var album = await userAlbumRepository.GetByIdAsync(albumId);

        // unknown album or not the own one
        if (album is null || album.UserID != userId)
        {
            return;
        }

        foreach (var image in userAlbumImageRepository.List(albumId))
        {
            DeleteFile($"{uploadFolder}/{userId}.{albumId}.{image.FileName}.yafalbum");

            await userAlbumRepository.DeleteCoverAsync(image.ID);
        }

        await userAlbumImageRepository.DeleteAsync(a => a.AlbumID == albumId);
        await userAlbumRepository.DeleteAsync(a => a.ID == albumId);
    }

    /// <summary>
    /// Deletes an image of an album, only images in the owner's albums.
    /// </summary>
    /// <param name="uploadFolder">The upload folder.</param>
    /// <param name="imageId">The image id.</param>
    /// <param name="userId">The user id (the owner of the album).</param>
    public async Task AlbumImageDeleteAsync(string uploadFolder,
        int imageId,
        int userId)
    {
        var image = await userAlbumImageRepository.GetByIdAsync(imageId, true).ConfigureAwait(false);

        // unknown image or not in an own album
        if (image?.UserAlbum is null || image.UserAlbum.UserID != userId)
        {
            return;
        }

        DeleteFile($"{uploadFolder}/{userId}.{image.AlbumID}.{image.FileName}.yafalbum");

        await userAlbumImageRepository.DeleteByIdAsync(imageId);
        await userAlbumRepository.DeleteCoverAsync(imageId);
    }

    /// <summary>
    /// Changes the title of an album of the current user (an album of another user is not changed).
    /// </summary>
    /// <param name="imageId">
    /// The id of the album.
    /// </param>
    /// <param name="newTitle">
    /// The New title.
    /// </param>
    public void ChangeAlbumTitle(int imageId, string newTitle)
    {
        var album = userAlbumRepository.GetById(imageId);

        // unknown album or not the own one
        if (!this.CanChangeAlbums() || album is null || album.UserID != boardContext.PageUserID)
        {
            return;
        }

        album.Title = newTitle;

        userAlbumRepository.Update(album);
    }

    /// <summary>
    /// Changes the caption of an image in an album of the current user (an image of another user is not changed).
    /// </summary>
    /// <param name="imageId">
    /// The Image id.
    /// </param>
    /// <param name="newCaption">
    /// The New caption.
    /// </param>
    public void ChangeImageCaption(int imageId, string newCaption)
    {
        var image = userAlbumImageRepository.GetById(imageId, true);

        // the albums are off, unknown image or not in an own album
        if (!this.CanChangeAlbums() || image?.UserAlbum is null || image.UserAlbum.UserID != boardContext.PageUserID)
        {
            return;
        }

        image.Caption = newCaption;

        userAlbumImageRepository.Update(image);
    }

    /// <summary>
    /// Checks whether the albums are turned on and the user is a member.
    /// </summary>
    private bool CanChangeAlbums()
    {
        return boardContext.BoardSettings.EnableAlbum && !boardContext.IsGuest;
    }

    /// <summary>
    /// Deletes the file of an album image if it exists (images can also be stored in the database).
    /// </summary>
    /// <param name="fullName">The full file name.</param>
    private static void DeleteFile(string fullName)
    {
        if (!File.Exists(fullName))
        {
            return;
        }

        File.SetAttributes(fullName, FileAttributes.Normal);
        File.Delete(fullName);
    }
}
