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
/// The input of the Admin &gt; Edit Access Mask page.
/// </summary>
public class EditAccessMaskInputModel
{
    /// <summary>
    /// Gets or sets the id of the access mask (<c>0</c> for a new access mask).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the access mask.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the sort order of the access mask.
    /// </summary>
    public short SortOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows reading the forum.
    /// </summary>
    public bool ReadAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows creating topics.
    /// </summary>
    public bool PostAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows replying to topics.
    /// </summary>
    public bool ReplyAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows setting the priority of topics (sticky, announcement).
    /// </summary>
    public bool PriorityAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows creating polls.
    /// </summary>
    public bool PollAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows voting in polls.
    /// </summary>
    public bool VoteAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows moderating the forum.
    /// </summary>
    public bool ModeratorAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows editing own posts.
    /// </summary>
    public bool EditAccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the access mask allows deleting own posts.
    /// </summary>
    public bool DeleteAccess { get; set; }
}