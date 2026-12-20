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

using System.Collections.Generic;

/// <summary>
/// A page of search results, returned by the search api.
/// </summary>
public class SearchGridDataSet
{
    /// <summary>
    /// Gets or sets the zero-based page number.
    /// </summary>
    /// <value>
    /// The page number.
    /// </value>
    public int PageNumber { get; set; }

    /// <summary>
    /// Gets or sets the total number of search results.
    /// </summary>
    /// <value>
    /// The total number of search results.
    /// </value>
    public int TotalRecords { get; set; }

    /// <summary>
    /// Gets or sets the size of the page.
    /// </summary>
    /// <value>
    /// The size of the page.
    /// </value>
    public int PageSize { get; set; }

    /// <summary>
    /// Gets or sets the search results of the page.
    /// </summary>
    /// <value>
    /// The search results of the page.
    /// </value>
    public List<SearchMessage> SearchResults { get; set; }

    /// <summary>
    /// Gets or sets the corrected words (the word of the search and the word that was searched instead), when nothing
    /// was found for the search as it was entered; null if the search was not corrected.
    /// </summary>
    public Dictionary<string, string> Corrections { get; set; }
}