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

namespace YAF.Core.Controllers;

using System.Threading.Tasks;

using YAF.Core.BasePages;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The topic tags of the board for the tag select boxes.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class TagsController : ForumBaseController
{
    /// <summary>
    /// Gets the tags of the current board: the tags that contain the search term, or a page of 20 tags when there is no search term.
    /// The value of each option is the tag name.
    /// </summary>
    /// <param name="searchTopic">The search term and the page index.</param>
    /// <returns>
    /// The matching tags as select options.
    /// </returns>
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SearchGridDataSet))]
    [HttpPost("GetBoardTags")]
    public async Task<ActionResult<SearchGridDataSet>> GetBoardTags([FromBody] SearchTopic searchTopic)
    {
        // the value of a tag is its name: the topic saves the names (the id of a chosen tag was saved as its name)
        // not cached: a new tag was not found and a deleted one was still listed for 5 minutes
        var tags = await this.GetRepository<Tag>().GetByBoardIdAsync();

        if (searchTopic.SearchTerm.IsSet())
        {
            var tagsList = tags.Where(tag => tag.TagName.ToLower().Contains(searchTopic.SearchTerm.ToLower()))
                .Select(tag => new SelectOptions {text = tag.TagName, id = tag.TagName}).ToList();

            var pagedTags = new SelectPagedOptions {Total = 0, Results = tagsList};

            return this.Ok(pagedTags);
        }
        else
        {
            var pager = new Paging {CurrentPageIndex = searchTopic.Page, PageSize = 20};

            var tagsPaged = tags.GetPaged(pager);
            var tagsList = (from Tag tag in tagsPaged
                            select new SelectOptions {text = tag.TagName, id = tag.TagName}).ToList();

            var pagedTags = new SelectPagedOptions {Total = tagsList.HasItems() ? tags.Count : 0, Results = tagsList};

            return this.Ok(pagedTags);
        }
    }
}