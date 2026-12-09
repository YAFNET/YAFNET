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
/// The filter and sort order of the Members page.
/// </summary>
public class MembersInputModel
{
    /// <summary>
    /// Gets or sets the sort order by user name: <c>1</c> ascending, <c>2</c> descending, <c>0</c> none.
    /// </summary>
    public int SortNameField { get; set; }

    /// <summary>
    /// Gets or sets the sort order by rank: <c>1</c> ascending, <c>2</c> descending, <c>0</c> none.
    /// </summary>
    public int SortRankNameField { get; set; }

    /// <summary>
    /// Gets or sets the sort order by the join date: <c>1</c> ascending, <c>2</c> descending, <c>0</c> none.
    /// </summary>
    public int SortJoinedField { get; set; }

    /// <summary>
    /// Gets or sets the sort order by the number of posts: <c>1</c> ascending, <c>2</c> descending, <c>0</c> none.
    /// </summary>
    public int SortNumPostsField { get; set; }

    /// <summary>
    /// Gets or sets the sort order by the last visit: <c>1</c> ascending, <c>2</c> descending, <c>0</c> none.
    /// </summary>
    public int SortLastVisitField { get; set; }

    /// <summary>
    /// Gets or sets the number of posts the members are filtered by (see <see cref="NumPostValue"/>).
    /// </summary>
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets how the number of posts is compared with <see cref="NumPosts"/>: <c>1</c> equal, <c>2</c> at most, <c>3</c> at least.
    /// </summary>
    public int NumPostValue { get; set; }

    /// <summary>
    /// Gets or sets the id of the group the members are filtered by (<c>0</c>: all groups).
    /// </summary>
    public int Group { get; set; }

    /// <summary>
    /// Gets or sets the id of the rank the members are filtered by (<c>0</c>: all ranks).
    /// </summary>
    public int Rank { get; set; }

    /// <summary>
    /// Gets or sets the text the user names are filtered by.
    /// </summary>
    public string UserSearchName { get; set; }
}