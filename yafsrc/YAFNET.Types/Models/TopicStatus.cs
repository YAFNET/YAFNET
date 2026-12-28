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

using YAF.Orm.Attributes;

namespace YAF.Types.Models;

/// <summary>
/// A status a topic can have (e.g. "Resolved" or "Implemented"), shown as a badge. The administrators define the
/// statuses of a board.
/// </summary>
[Serializable]
public class TopicStatus : IEntity, IHaveID, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("TopicStatusID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    [Index]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the background color of the badge (<c>#rrggbb</c>).
    /// </summary>
    [Required]
    [StringLength(7)]
    public string Color { get; set; }

    /// <summary>
    /// Gets or sets the Font Awesome icon name (one of <see cref="YAF.Types.Constants.TopicStatusIcons"/>).
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Icon { get; set; }

    /// <summary>
    /// Gets or sets the position in the list, lower first.
    /// </summary>
    [Required]
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only moderators can set or remove the status, not the topic starter.
    /// </summary>
    [Required]
    [Default(typeof(bool), "0")]
    public bool ModeratorsOnly { get; set; }
}
