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

using YAF.Types.Attributes;

namespace YAF.Core.Controllers;

using System;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.OutputCaching;

using YAF.Core.BasePages;
using YAF.Core.Model;
using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The search of the forum: the search page and the similar topic titles.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class SearchController : ForumBaseController
{
    /// <summary>
    /// Gets the topics whose titles are similar to the search term.
    /// </summary>
    /// <param name="searchTopic">
    /// The search term (the title).
    /// </param>
    /// <returns>
    /// The similar topics (an empty result when nothing was found).
    /// </returns>
    [ValidateAntiForgeryToken]
    [OutputCache]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SearchGridDataSet))]
    [HttpPost("GetSimilarTitles")]
    public Task<ActionResult<SearchGridDataSet>> GetSimilarTitles([FromBody] SearchTopic searchTopic)
    {
        var results = this.Get<ISearch>().SearchSimilar(
            string.Empty,
            searchTopic.SearchTerm,
            "Topic");

        if (results is null)
        {
            return Task.FromResult<ActionResult<SearchGridDataSet>>(
                this.Ok(new SearchGridDataSet {PageNumber = 0, TotalRecords = 0, PageSize = 0}));
        }

        return Task.FromResult<ActionResult<SearchGridDataSet>>(
            this.Ok(
                new SearchGridDataSet
                    {
                        PageNumber = 1, TotalRecords = results.Count, PageSize = 20, SearchResults = results
                    }));
    }

    /// <summary>
    /// Gets a page of the results of the search page: posts, topics (the posts grouped by topic) or forums. Needs the
    /// search permission of the board settings.
    /// </summary>
    /// <param name="searchTopic">
    /// The search term, the forum, the result type, the page index and the page size (1 to 50).
    /// </param>
    /// <returns>
    /// The page of the search results, or not found when the user may not search.
    /// </returns>
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SearchGridDataSet))]
    [HttpPost("GetSearchResults")]
    public async Task<ActionResult<SearchGridDataSet>> GetSearchResults([FromBody] SearchTopic searchTopic)
    {
        // the same permission as for the search page
        if (!this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.SearchPermissions))
        {
            return this.NotFound();
        }

        // the page size of the search page is at most 50
        searchTopic.PageSize = Math.Clamp(searchTopic.PageSize, 1, 50);
        searchTopic.Page = Math.Max(searchTopic.Page, 0);

        if (searchTopic.SearchType == SearchResultType.Forums)
        {
            return this.Ok(this.SearchForums(searchTopic));
        }

        var results = await this.Get<ISearch>().SearchPagedAsync(
            searchTopic.ForumId,
            searchTopic.SearchTerm,
            searchTopic.Page,
            searchTopic.PageSize,
            groupByTopic: searchTopic.SearchType == SearchResultType.Topics);

        return await Task.FromResult<ActionResult<SearchGridDataSet>>(
                   this.Ok(
                       new SearchGridDataSet
                       {
                           PageNumber = searchTopic.Page,
                           TotalRecords = results.Item2,
                           PageSize = searchTopic.PageSize,
                           SearchResults = results.Item1
                       }));
    }

    /// <summary>
    /// Searches the names of the forums the user can read (forums are not part of the search index).
    /// </summary>
    /// <param name="searchTopic">
    /// The search term, the page index and the page size.
    /// </param>
    /// <returns>
    /// Returns the page of the forums, the category of a forum is the description of the result.
    /// </returns>
    private SearchGridDataSet SearchForums(SearchTopic searchTopic)
    {
        var forums = searchTopic.SearchTerm.IsSet()
                         ? this.GetRepository<Forum>()
                             .ListAllSorted(
                                 this.PageBoardContext.PageBoardID,
                                 this.PageBoardContext.PageUserID,
                                 searchTopic.SearchTerm.Trim())
                             .SelectMany(
                                 category => category.children.Select(
                                     forum => new SearchMessage
                                                  {
                                                      ForumId = forum.id.ToType<int>(),
                                                      ForumName = forum.text.TrimStart(' ', '-'),
                                                      ForumUrl = forum.url,
                                                      Description = category.text
                                                  }))
                             .ToList()
                         : [];

        return new SearchGridDataSet
                   {
                       PageNumber = searchTopic.Page,
                       TotalRecords = forums.Count,
                       PageSize = searchTopic.PageSize,
                       SearchResults = [.. forums.Skip(searchTopic.Page * searchTopic.PageSize).Take(searchTopic.PageSize)]
                   };
    }
}