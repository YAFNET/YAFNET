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
/// A class which represents the former NntpForum table (a newsgroup imported into a forum). Only used by the migration that drops it.
/// </summary>
[Serializable]
public class NntpForum : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [Alias("NntpForumID")]
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the nntp server id.
    /// </summary>
    [References(typeof(NntpServer))]
    [Required]
    public int NntpServerID { get; set; }

    /// <summary>
    /// Gets or sets the name of the newsgroup.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string GroupName { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    [References(typeof(Forum))]
    [Required]
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the number of the last imported newsgroup message.
    /// </summary>
    [Required]
    public int LastMessageNo { get; set; }

    /// <summary>
    /// Gets or sets the time of the last import.
    /// </summary>
    [Required]
    public DateTime LastUpdate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the import of the newsgroup was active.
    /// </summary>
    [Required]
    [Default(typeof(bool), "1")]
    public bool Active { get; set; }

    /// <summary>
    /// Gets or sets the date cut off of the import.
    /// </summary>
    public DateTime? DateCutOff { get; set; }
}