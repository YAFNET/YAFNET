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

namespace YAF.Types.Objects;

using YAF.Types.Constants;

/// <summary>
/// The request of a search for topics or forums (e.g. in the select boxes), sent by the scripts to the api.
/// </summary>
public class SearchTopic
{
    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    public int ForumId { get; set; }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    public int TopicId { get; set; }

    /// <summary>
    /// Gets or sets the page size.
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Gets or sets the zero-based page number.
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Gets or sets the search term.
    /// </summary>
    public string SearchTerm { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the result starts with the option "all forums".
    /// </summary>
    public bool AllForumsOption { get; set; }

    /// <summary>
    /// Gets or sets what is searched for.
    /// </summary>
    public SearchResultType SearchType { get; set; }

    /// <summary>
    /// Gets or sets the order of the search results.
    /// </summary>
    public SearchSortOrder Sort { get; set; }
}