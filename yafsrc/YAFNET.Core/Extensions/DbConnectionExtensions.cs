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
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

using SlimRow.Attributes;

/// <summary>
/// Extensions of the database connection.
/// </summary>
public static class DbConnectionExtensions
{
    /// <summary>
    /// Gets the name of a table in the database, with the object qualifier (e.g. <c>yaf_User</c>).
    /// </summary>
    /// <param name="db">The connection.</param>
    /// <param name="name">The name without the qualifier.</param>
    /// <returns>The name, not quoted.</returns>
    public static string GetTableName(this IDbConnection db, string name)
    {
        return db.GetDialect().Naming.GetTableName(name);
    }

    /// <summary>
    /// Gets the name of the table in the database, with the object qualifier (e.g. <c>yaf_User</c>).
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="db">The connection.</param>
    /// <returns>The name, not quoted.</returns>
    public static string GetTableName<T>(this IDbConnection db)
        where T : IEntity
    {
        return db.GetDialect().GetTableName<T>();
    }

    /// <summary>
    /// Gets the name of the table in the database, with the object qualifier (e.g. <c>yaf_User</c>).
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="dialect">The dialect.</param>
    /// <returns>The name, not quoted.</returns>
    public static string GetTableName<T>(this Dialect dialect)
        where T : IEntity
    {
        var alias = (AliasAttribute)Attribute.GetCustomAttribute(typeof(T), typeof(AliasAttribute));

        return dialect.Naming.GetTableName(alias?.Name ?? typeof(T).Name);
    }

    /// <summary>
    /// Converts the rows of a query of two tables.
    /// </summary>
    /// <typeparam name="T1">The first entity type.</typeparam>
    /// <typeparam name="T2">The second entity type.</typeparam>
    /// <param name="rows">The rows.</param>
    /// <returns>The rows as tuples.</returns>
    public static List<Tuple<T1, T2>> ToTuples<T1, T2>(this List<(T1, T2)> rows)
    {
        return rows.ConvertAll(row => row.ToTuple());
    }

    /// <summary>
    /// Converts the rows of a query of three tables.
    /// </summary>
    /// <typeparam name="T1">The first entity type.</typeparam>
    /// <typeparam name="T2">The second entity type.</typeparam>
    /// <typeparam name="T3">The third entity type.</typeparam>
    /// <param name="rows">The rows.</param>
    /// <returns>The rows as tuples.</returns>
    public static List<Tuple<T1, T2, T3>> ToTuples<T1, T2, T3>(this List<(T1, T2, T3)> rows)
    {
        return rows.ConvertAll(row => row.ToTuple());
    }

    /// <summary>
    /// Converts the rows of a query of four tables.
    /// </summary>
    /// <typeparam name="T1">The first entity type.</typeparam>
    /// <typeparam name="T2">The second entity type.</typeparam>
    /// <typeparam name="T3">The third entity type.</typeparam>
    /// <typeparam name="T4">The fourth entity type.</typeparam>
    /// <param name="rows">The rows.</param>
    /// <returns>The rows as tuples.</returns>
    public static List<Tuple<T1, T2, T3, T4>> ToTuples<T1, T2, T3, T4>(this List<(T1, T2, T3, T4)> rows)
    {
        return rows.ConvertAll(row => row.ToTuple());
    }

    /// <summary>
    /// Converts the rows of a query of two tables.
    /// </summary>
    /// <typeparam name="T1">The first entity type.</typeparam>
    /// <typeparam name="T2">The second entity type.</typeparam>
    /// <param name="rows">The task that reads the rows.</param>
    /// <returns>The rows as tuples.</returns>
    public async static Task<List<Tuple<T1, T2>>> ToTuplesAsync<T1, T2>(this Task<List<(T1, T2)>> rows)
    {
        return (await rows).ToTuples();
    }

    /// <summary>
    /// Converts the rows of a query of three tables.
    /// </summary>
    /// <typeparam name="T1">The first entity type.</typeparam>
    /// <typeparam name="T2">The second entity type.</typeparam>
    /// <typeparam name="T3">The third entity type.</typeparam>
    /// <param name="rows">The task that reads the rows.</param>
    /// <returns>The rows as tuples.</returns>
    public async static Task<List<Tuple<T1, T2, T3>>> ToTuplesAsync<T1, T2, T3>(this Task<List<(T1, T2, T3)>> rows)
    {
        return (await rows).ToTuples();
    }
}
