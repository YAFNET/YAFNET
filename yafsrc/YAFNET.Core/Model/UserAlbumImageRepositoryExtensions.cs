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

namespace YAF.Core.Model;

using System;
using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
/// The UserAlbumImage repository extensions: the images of the user albums.
/// </summary>
public static class UserAlbumImageRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<UserAlbumImage> repository)
    {
        /// <summary>
        /// Gets the number of images of an album.
        /// </summary>
        /// <param name="albumId">
        /// The album Id.
        /// </param>
        /// <returns>
        /// The number of images.
        /// </returns>
        public long CountAlbumImages(int albumId)
        {
            return repository.Count(albumImage => albumImage.AlbumID == albumId);
        }

        /// <summary>
        /// Gets the images of an album, the newest first.
        /// </summary>
        /// <param name="albumId">
        /// The album Id.
        /// </param>
        /// <returns>
        /// The images.
        /// </returns>
        public List<UserAlbumImage> List(int albumId)
        {
            return [.. repository.Get(albumImage => albumImage.AlbumID == albumId).OrderByDescending(a => a.Uploaded)];
        }

        /// <summary>
        /// Gets a page of the images of an album (the images of the page are sorted the newest first).
        /// </summary>
        /// <param name="albumId">
        /// The album Id.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <returns>
        /// The images of the page.
        /// </returns>
        public List<UserAlbumImage> ListPaged(int albumId,
            int pageIndex,
            int pageSize)
        {
            return [.. repository.GetPaged(albumImage => albumImage.AlbumID == albumId, pageIndex, pageSize).OrderByDescending(a => a.Uploaded)];
        }

        /// <summary>
        /// Gets an image with its album.
        /// </summary>
        /// <param name="imageId">
        /// The image Id.
        /// </param>
        /// <returns>
        /// The image and its album, or <c>null</c> if the image does not exist.
        /// </returns>
        public async Task<Tuple<UserAlbumImage, UserAlbum>> GetImageAsync(int imageId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbumImage>();

            expression.Join<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.ID == image.AlbumID)
                .Where<UserAlbumImage, UserAlbum>((image, userAlbum) => image.ID == imageId);

            return (await repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<UserAlbumImage, UserAlbum>(expression))).FirstOrDefault();
        }

        /// <summary>
        /// Gets a page of the images of all albums of a user, the newest first.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="pageIndex">Index of the page (0 based).</param>
        /// <param name="pageSize">Size of the page.</param>
        /// <returns>
        /// The images of the page.
        /// </returns>
        public List<UserAlbumImage> GetUserAlbumImagesPaged(int userId,
            int pageIndex = 0,
            int pageSize = 10000000)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbumImage>();

            expression.Join<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.ID == image.AlbumID)
                .Where<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.UserID == userId)
                .OrderByDescending<UserAlbumImage>(item => item.ID).Page(pageIndex + 1, pageSize);

            return repository.DbAccess.Execute(db => db.Connection.Select(expression));
        }

        /// <summary>
        /// Gets the number of images in all albums of a user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <returns>
        /// The number of images.
        /// </returns>
        public int GetUserAlbumImageCount(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<UserAlbumImage>();

            expression.Join<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.ID == image.AlbumID)
                .Where<UserAlbumImage, UserAlbum>((image, userAlbum) => userAlbum.UserID == userId);

            return repository.DbAccess.Execute(db => db.Connection.Select(expression)).Count;
        }

        /// <summary>
        /// Increments the download count of an image.
        /// </summary>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task IncrementDownloadAsync(int imageId)
        {
            return repository.UpdateAddAsync(() => new UserAlbumImage { Downloads = 1 }, u => u.ID == imageId);
        }

        /// <summary>
        /// Adds an image to an album (the image is always inserted, also when an image id is given).
        /// </summary>
        /// <param name="imageId">
        /// The image Id.
        /// </param>
        /// <param name="albumId">
        /// the album id for adding a new image.
        /// </param>
        /// <param name="caption">
        /// the caption of the existing/new image.
        /// </param>
        /// <param name="fileName">
        /// the file name of the new image.
        /// </param>
        /// <param name="bytes">
        /// the size of the new image in bytes.
        /// </param>
        /// <param name="contentType">
        /// the content type.
        /// </param>
        public void Save(int? imageId,
            int albumId,
            string caption,
            string fileName,
            int bytes,
            string contentType)
        {
            repository.Insert(
                new UserAlbumImage
                {
                    ID = imageId ?? 0,
                    AlbumID = albumId,
                    Caption = caption,
                    Bytes = bytes,
                    ContentType = contentType,
                    Uploaded = DateTime.UtcNow,
                    FileName = fileName,
                    Downloads = 0
                });
        }
    }
}