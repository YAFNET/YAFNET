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

using ServiceStack.DataAnnotations;

namespace YAF.Types.Models;

/// <summary>
///     A class which represents the Rank table: a rank of users, given by the admin or reached by the post count (ladder rank).
/// </summary>
[Serializable]
[UniqueConstraint(nameof(BoardID), nameof(Name))]
public class Rank : IEntity, IHaveID, IHaveBoardID
{
    /// <summary>
    ///     Gets or sets the rank id.
    /// </summary>
    [AutoIncrement]
    [Alias("RankID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the name of the rank.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the number of posts a user needs for a ladder rank (<c>null</c> for other ranks).
    /// </summary>
    public int? MinPosts { get; set; }

    /// <summary>
    /// Gets or sets the options of the rank as bit flags (see <see cref="YAF.Types.Flags.RankFlags"/>).
    /// </summary>
    [Required]
    [Default(0)]
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the options of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public RankFlags RankFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the CSS style of the user names of the users with this rank.
    /// </summary>
    [StringLength(255)]
    public string Style { get; set; }

    /// <summary>
    /// Gets or sets the position of the rank in the lists.
    /// </summary>
    [Required]
    [Default(0)]
    public short SortOrder { get; set; }

    /// <summary>
    /// Gets or sets the description of the rank.
    /// </summary>
    [StringLength(128)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the number of characters the users with this rank can use in the signature.
    /// </summary>
    [Required]
    [Default(0)]
    public int UsrSigChars { get; set; }

    /// <summary>
    /// Gets or sets the BBCodes the users with this rank can use in the signature (comma separated).
    /// </summary>
    [StringLength(255)]
    public string UsrSigBBCodes { get; set; }

    /// <summary>
    /// Gets or sets the number of albums the users with this rank can have.
    /// </summary>
    [Required]
    [Default(0)]
    public int UsrAlbums { get; set; }

    /// <summary>
    /// Gets or sets the number of images the users with this rank can have in an album.
    /// </summary>
    [Required]
    [Default(0)]
    public int UsrAlbumImages { get; set; }
}