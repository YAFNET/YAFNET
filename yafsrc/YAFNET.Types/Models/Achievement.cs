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

using YAF.Types.Constants;

namespace YAF.Types.Models;

/// <summary>
/// A class which represents the Achievement table: an achievement (trophy) the users of a board unlock automatically
/// when they reach its goal (e.g. 100 posts).
/// </summary>
[Serializable]
public class Achievement : IEntity, IHaveBoardID, IHaveID
{
    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [Required]
    [Index]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [Alias("AchievementID")]
    [AutoIncrement]
    [PrimaryKey]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the name, without a name the achievement has the localized name of its <see cref="TextKey"/>.
    /// </summary>
    [StringLength(100)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description, without a description the achievement has the localized description of
    /// its <see cref="TextKey"/>.
    /// </summary>
    [StringLength(255)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the key of the texts of a default achievement (language page ACHIEVEMENT_DEFAULTS,
    /// tags {key}_NAME and {key}_DESC), so it is shown in the language of the user until the administrator
    /// changes the text.
    /// </summary>
    [StringLength(50)]
    public string TextKey { get; set; }

    /// <summary>
    /// Gets or sets the Font Awesome icon (one of <see cref="AchievementIcons.All"/>).
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Icon { get; set; }

    /// <summary>
    /// Gets or sets what the achievement counts (see <see cref="AchievementType"/>).
    /// </summary>
    [Required]
    public int Type { get; set; }

    /// <summary>
    /// Gets or sets the goal (e.g. 100 posts).
    /// </summary>
    [Required]
    public int Threshold { get; set; }

    /// <summary>
    /// Gets or sets the type of the second goal (optional, both goals have to be reached).
    /// </summary>
    public int? ExtraType { get; set; }

    /// <summary>
    /// Gets or sets the second goal.
    /// </summary>
    public int? ExtraThreshold { get; set; }

    /// <summary>
    /// Gets or sets the achievement points the user gets.
    /// </summary>
    [Required]
    [Default(0)]
    public int Points { get; set; }

    /// <summary>
    /// Gets or sets the rarity (see <see cref="AchievementRarity"/>).
    /// </summary>
    [Required]
    [Default(0)]
    public int Rarity { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the achievement can be unlocked (an inactive achievement is not
    /// listed and not awarded, the users keep it).
    /// </summary>
    [Required]
    [Default(typeof(bool), "1")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Gets what the achievement counts (the <see cref="Type"/> column).
    /// </summary>
    [Ignore]
    public AchievementType AchievementType => (AchievementType)this.Type;

    /// <summary>
    /// Gets the rarity (the <see cref="Rarity"/> column).
    /// </summary>
    [Ignore]
    public AchievementRarity AchievementRarity => (AchievementRarity)this.Rarity;

    /// <summary>
    /// Gets the type of the second goal.
    /// </summary>
    [Ignore]
    public AchievementType? AchievementExtraType => this.HasExtraGoal ? (AchievementType)this.ExtraType!.Value : null;

    /// <summary>
    /// Gets a value indicating whether the achievement has a second goal.
    /// </summary>
    [Ignore]
    public bool HasExtraGoal => this.ExtraType is > 0 && this.ExtraThreshold is > 0;
}
