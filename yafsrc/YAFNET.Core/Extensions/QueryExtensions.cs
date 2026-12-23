/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Core.Extensions;

using System;
using System.Linq.Expressions;

/// <summary>
/// Extensions of the queries.
/// </summary>
public static class QueryExtensions
{
    /// <summary>
    /// Selects the number of rows.
    /// </summary>
    /// <typeparam name="T">The table type of the query.</typeparam>
    /// <param name="query">The query.</param>
    /// <param name="column">The SQL that is counted: a column (its NULL values are not counted), 1 or *.</param>
    /// <returns>The query.</returns>
    public static Query<T> SelectCount<T>(this Query<T> query, string column = "1")
    {
        return query.Select(x => Sql.Count(column));
    }

    /// <summary>
    /// Limits the query to the rows of a page; without page or page size the query is not changed.
    /// </summary>
    /// <typeparam name="T">The table type of the query.</typeparam>
    /// <param name="query">The query.</param>
    /// <param name="page">The page (1 based, a page of 0 or less is the first page).</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <returns>The query.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// pageSize - PageSize must be a number greater than 0.
    /// </exception>
    public static Query<T> Page<T>(this Query<T> query, int? page, int? pageSize)
    {
        if (!page.HasValue || !pageSize.HasValue)
        {
            return query;
        }

        if (pageSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "PageSize must be a number greater than 0.");
        }

        // the page comes from the url: a huge page number must not overflow to a negative offset
        // (the databases refuse it, SQLite shows the first page)
        var skip = (int)Math.Min((Math.Max(page.Value, 1) - 1L) * pageSize.Value, int.MaxValue);
        var take = pageSize.Value;

        return query.Limit(skip, take);
    }

    /// <summary>
    /// Combines two conditions of a table: a row has to match both.
    /// </summary>
    /// <typeparam name="T">The table type of the conditions.</typeparam>
    /// <param name="condition">The condition.</param>
    /// <param name="other">The other condition.</param>
    /// <returns>The condition with both.</returns>
    public static Expression<Func<T, bool>> AndAlso<T>(
        this Expression<Func<T, bool>> condition,
        Expression<Func<T, bool>> other)
    {
        var parameter = condition.Parameters[0];
        var otherBody = new ParameterReplacer(other.Parameters[0], parameter).Visit(other.Body);

        return Expression.Lambda<Func<T, bool>>(Expression.AndAlso(condition.Body, otherBody), parameter);
    }

    /// <summary>
    /// Replaces the parameter of a lambda expression.
    /// </summary>
    /// <param name="from">The parameter that is replaced.</param>
    /// <param name="to">The new parameter.</param>
    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        /// <summary>
        /// Visits a parameter.
        /// </summary>
        /// <param name="node">The parameter.</param>
        /// <returns>The new parameter, or the parameter when it is another one.</returns>
        protected override Expression VisitParameter(ParameterExpression node)
        {
            return node == from ? to : base.VisitParameter(node);
        }
    }
}
