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

namespace YAF.Types.Interfaces;

using System.Collections.Generic;
using System.Linq;

/// <summary>
///     The extension methods of <see cref="IPager"/>.
/// </summary>
public static class IPagerExtensions
{
    /// <summary>
    /// Gets the items of the current page of the pager, and sets the <see cref="IPager.Count"/> of the pager to the number of items of the list.
    /// </summary>
    /// <param name="list">
    /// The whole list.
    /// </param>
    /// <param name="pager">
    /// The pager.
    /// </param>
    /// <typeparam name="T">
    /// The type of the items.
    /// </typeparam>
    /// <returns>
    /// The items of the current page.
    /// </returns>
    public static IList<T> GetPaged<T>(this IList<T> list, IPager pager)
    {
        pager.Count = list.Count;

        return [.. list.Skip(pager.SkipIndex()).Take(pager.PageSize)];
    }

    /// <summary>
    /// Gets the number of pages of the pager.
    /// </summary>
    /// <param name="pager">
    /// The pager.
    /// </param>
    /// <returns>
    /// The number of pages.
    /// </returns>
    public static int PageCount(this IPager pager)
    {
        return PageCount(pager.Count, pager.PageSize);
    }

    /// <summary>
    /// Gets the Page Count from the Page Items Count and Page Size
    /// </summary>
    /// <param name="pageItemsCount">
    /// The page Items Count.
    /// </param>
    /// <param name="pageSize">
    /// Size of the page.
    /// </param>
    /// <returns>
    /// Returns the Pages Count
    /// </returns>
    public static int PageCount(int pageItemsCount, int pageSize)
    {
        return (int)Math.Ceiling((double)pageItemsCount / pageSize);
    }

    /// <summary>
    /// Gets the number of items before the current page (never negative).
    /// </summary>
    /// <param name="pager">
    /// The pager.
    /// </param>
    /// <returns>
    /// The number of items to skip.
    /// </returns>
    public static int SkipIndex(this IPager pager)
    {
        // the page index comes from the url: not negative and no overflow
        return (int)Math.Clamp((double)pager.CurrentPageIndex * pager.PageSize, 0, int.MaxValue);
    }
}