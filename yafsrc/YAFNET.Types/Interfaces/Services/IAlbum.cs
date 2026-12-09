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

namespace YAF.Types.Interfaces.Services;

/// <summary>
/// Changes and deletes the albums and album images of users.
/// </summary>
public interface IAlbum
{
    /// <summary>
    /// Deletes the album with its images (the files and the database rows); nothing happens when the album is not an
    /// album of the user.
    /// </summary>
    /// <param name="uploadFolder">
    ///     The Upload folder.
    /// </param>
    /// <param name="albumId">
    ///     The album id.
    /// </param>
    /// <param name="userId">
    ///     The user id.
    /// </param>
    Task AlbumDeleteAsync(string uploadFolder, int albumId, int userId);

    /// <summary>
    /// Deletes the album image (the file and the database row); nothing happens when the image is not in an album of
    /// the user.
    /// </summary>
    /// <param name="uploadFolder">
    ///     The Upload folder.
    /// </param>
    /// <param name="imageId">
    ///     The image id.
    /// </param>
    /// <param name="userId">
    ///     The user id.
    /// </param>
    Task AlbumImageDeleteAsync(string uploadFolder, int imageId, int userId);

    /// <summary>
    /// Changes the title of an album of the current user.
    /// </summary>
    /// <param name="imageId">
    /// The album id (despite the name of the parameter).
    /// </param>
    /// <param name="newTitle">
    /// The New title.
    /// </param>
    void ChangeAlbumTitle(int imageId, string newTitle);

    /// <summary>
    /// Changes the caption of an image in an album of the current user.
    /// </summary>
    /// <param name="imageId">
    /// The Image id.
    /// </param>
    /// <param name="newCaption">
    /// The New caption.
    /// </param>
    void ChangeImageCaption(int imageId, string newCaption);
}