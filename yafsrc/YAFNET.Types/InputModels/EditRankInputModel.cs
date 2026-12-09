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
/// The input of the Admin &gt; Edit Rank page.
/// </summary>
public class EditRankInputModel
{
    /// <summary>
    /// Gets or sets the id of the rank (<c>0</c> for a new rank).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the rank.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the rank.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new users get the rank.
    /// </summary>
    public bool IsStart { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the rank is part of the ladder, where users advance with their number of posts.
    /// </summary>
    public bool IsLadder { get; set; }

    /// <summary>
    /// Gets or sets the priority (sort order) of the rank.
    /// </summary>
    public short RankPriority { get; set; }

    /// <summary>
    /// Gets or sets the number of posts a user needs to advance to the rank (ladder ranks only).
    /// </summary>
    public int MinPosts { get; set; }

    /// <summary>
    /// Gets or sets the priority. Not used by the page, see <see cref="RankPriority"/>.
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Gets or sets the maximum length of the signature of the users with the rank.
    /// </summary>
    public int UsrSigChars { get; set; } = 128;

    /// <summary>
    /// Gets or sets the BB codes (comma separated) allowed in the signature of the users with the rank.
    /// </summary>
    public string UsrSigBBCodes { get; set; }

    /// <summary>
    /// Gets or sets the number of albums a user with the rank can have.
    /// </summary>
    public int UsrAlbums { get; set; }

    /// <summary>
    /// Gets or sets the number of images per album a user with the rank can have.
    /// </summary>
    public int UsrAlbumImages { get; set; }

    /// <summary>
    /// Gets or sets the style of the names of the users with the rank (e.g. the color).
    /// </summary>
    public string Style { get; set; }
}