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

namespace YAF.Core.Helpers;

using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.Routing;

using YAF.Types.Extensions;

/// <summary>
/// Centralizes the /category/{id}/{name} route definition
/// used by both URL generation (LinkBuilder) and URL rewriting (middleware).
/// </summary>
public static class CategoryRouteHelper
{
    /// <summary>
    /// The route segment.
    /// </summary>
    public const string PathSegment = "category";

    /// <summary>
    /// Builds a category URL: /category/{id}/{name} or /{area}/category/{id}/{name}.
    /// When <paramref name="routeOptions"/> is provided, the URL respects
    /// <c>RouteOptions.LowercaseUrls</c> and <c>RouteOptions.AppendTrailingSlash</c>.
    /// </summary>
    /// <param name="area">The area of the forum, if any.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="categoryName">The category name (cleaned for the url).</param>
    /// <param name="routeOptions">The route options of the application, or null.</param>
    /// <returns>The url path of the category.</returns>
    public static string BuildUrl(string area, int categoryId, string categoryName,
        RouteOptions routeOptions = null)
    {
        var name = UrlRewriteHelper.CleanStringForUrl(categoryName);

        var url = area.IsSet()
            ? $"/{area}/{PathSegment}/{categoryId}/{name}"
            : $"/{PathSegment}/{categoryId}/{name}";

        if (routeOptions == null)
        {
            return url;
        }

        if (routeOptions.LowercaseUrls)
        {
            url = url.ToLowerInvariant();
        }

        return routeOptions.AppendTrailingSlash ? url.AppendTrailingSlash() : url;
    }

    /// <summary>
    /// Adds rewrite rules that map /category/{id}/{name} to the Index page.
    /// When <paramref name="routeOptions"/> is provided, the rewrite targets respect
    /// <c>RouteOptions.LowercaseUrls</c> and <c>RouteOptions.AppendTrailingSlash</c>.
    /// </summary>
    /// <param name="options">The rewrite options.</param>
    /// <param name="area">The area of the forum, if any.</param>
    /// <param name="routeOptions">The route options of the application, or null.</param>
    /// <returns>The rewrite options.</returns>
    public static RewriteOptions AddCategoryRules(RewriteOptions options, string area,
        RouteOptions routeOptions = null)
    {
        var areaSegment = area.IsSet() ? $"{area}/" : string.Empty;
        var indexPage = nameof(ForumPages.Index);

        var trailingSlash = "";

        if (routeOptions is null)
        {
            return AddRewriteOptions(options, areaSegment, indexPage, trailingSlash);
        }

        if (routeOptions.AppendTrailingSlash)
        {
            trailingSlash = "/";
        }

        if (!routeOptions.LowercaseUrls)
        {
            return AddRewriteOptions(options, areaSegment, indexPage, trailingSlash);
        }

        areaSegment = areaSegment.ToLowerInvariant();
        indexPage = indexPage.ToLowerInvariant();


        return AddRewriteOptions(options, areaSegment, indexPage, trailingSlash);
    }

    /// <summary>
    /// Adds the rewrite rules of the category urls, with and without a page handler at the end.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <param name="areaSegment">The area segment (with a slash at the end), or an empty string.</param>
    /// <param name="indexPage">The name of the index page in the rewritten path.</param>
    /// <param name="trailingSlash">The slash after the page name, or an empty string.</param>
    /// <returns>The rewrite options.</returns>
    private static RewriteOptions AddRewriteOptions(RewriteOptions options, string areaSegment, string indexPage,
        string trailingSlash)
    {
        return options
            .AddRewrite($@"(?i)^{areaSegment}{PathSegment}/(\d+)/([^/]+)/?$",
                $"{areaSegment}{indexPage}{trailingSlash}?c=$1",
                skipRemainingRules: true)
            // Also rewrite /category/{id}/{name}/{handler} so page handlers like ShowMore work
            .AddRewrite($@"(?i)^{areaSegment}{PathSegment}/(\d+)/([^/]+)/([A-Za-z]+)/?$",
                $"{areaSegment}{indexPage}/$3{trailingSlash}?c=$1",
                skipRemainingRules: true);
    }
}
