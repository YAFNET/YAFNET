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

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Admin &gt; Edit Group page (a role).
/// </summary>
public class EditGroupInputModel
{
    /// <summary>
    /// Gets or sets the id of the group (<c>0</c> for a new group).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the group.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the group.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the group is the group of the guest user.
    /// </summary>
    public bool IsGuestX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new users become members of the group.
    /// </summary>
    public bool IsStartX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the members of the group are moderators of the board.
    /// </summary>
    public bool IsModeratorX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the members of the group are admins.
    /// </summary>
    public bool IsAdminX { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the members of the group can upload attachments.
    /// </summary>
    public bool UploadAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the members of the group can download attachments.
    /// </summary>
    public bool DownloadAccess { get; set; }

    /// <summary>
    /// Gets or sets the priority (sort order) of the group.
    /// </summary>
    public short Priority { get; set; }

    /// <summary>
    /// Gets or sets the maximum length of the signature of the members of the group.
    /// </summary>
    public int UsrSigChars { get; set; } = 128;

    /// <summary>
    /// Gets or sets the BB codes (comma separated) allowed in the signature of the members of the group.
    /// </summary>
    public string UsrSigBBCodes { get; set; }

    /// <summary>
    /// Gets or sets the number of albums a member of the group can have.
    /// </summary>
    public int UsrAlbums { get; set; }

    /// <summary>
    /// Gets or sets the number of images per album a member of the group can have.
    /// </summary>
    public int UsrAlbumImages { get; set; }

    /// <summary>
    /// Gets or sets the style of the names of the members of the group (e.g. the color).
    /// </summary>
    public string Style { get; set; }

    /// <summary>
    /// Gets or sets the id of the access mask a new group gets in all forums.
    /// </summary>
    public int NewAccessMaskID { get; set; }
}