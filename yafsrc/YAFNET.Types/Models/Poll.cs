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
/// A class which represents the Poll table: the poll of a topic.
/// </summary>
[Serializable]
public class Poll : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the Poll id.
    /// </summary>
    [Alias("PollID")]
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the question of the poll.
    /// </summary>
    [Required]
    [StringLength(256)]
    public string Question { get; set; }

    /// <summary>
    /// Gets or sets the time the poll closes, or <c>null</c> when it stays open.
    /// </summary>
    public DateTime? Closes { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who created the poll.
    /// </summary>
    [Required]
    [Default(1)]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the object path.
    /// </summary>
    [StringLength(255)]
    public string ObjectPath { get; set; }

    /// <summary>
    /// Gets or sets the options of the poll as bit flags (see <see cref="YAF.Types.Flags.PollFlags"/>).
    /// </summary>
    [Default(0)]
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the options of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public PollFlags PollFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }
}