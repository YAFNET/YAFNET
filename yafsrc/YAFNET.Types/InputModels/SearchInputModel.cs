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
/// The input of the Search page.
/// </summary>
public class SearchInputModel
{
    /// <summary>
    /// Gets or sets the text that is searched for.
    /// </summary>
    public string SearchInput { get; set; }

    /// <summary>
    /// Gets or sets the name of the user whose posts are searched.
    /// </summary>
    public string SearchStringFromWho { get; set; }

    /// <summary>
    /// Gets or sets the tag the topics are searched by.
    /// </summary>
    public string SearchStringTag { get; set; }

    /// <summary>
    /// Gets or sets what is searched for (posts, topics or forums).
    /// </summary>
    /// <value>The search type.</value>
    public string SearchType { get; set; }

    /// <summary>
    /// Gets or sets how the words are matched: <c>0</c> all words, <c>1</c> any word, <c>2</c> the exact phrase.
    /// </summary>
    public string SearchWhat { get; set; }

    /// <summary>
    /// Gets or sets where is searched: <c>0</c> in the posts and titles, <c>1</c> in the titles only.
    /// </summary>
    public string TitleOnly { get; set; }

    /// <summary>
    /// Gets or sets the number of results per page.
    /// </summary>
    public string ResultsPerPage { get; set; }

    /// <summary>
    /// Gets or sets the order of the results (see SearchSortOrder).
    /// </summary>
    public string SortOrder { get; set; }

    /// <summary>
    /// Gets or sets the id of the forum that is searched (<c>0</c>: all forums).
    /// </summary>
    public string ForumListSelected { get; set; } = "0";
}