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

namespace YAF.Data.MySql;

/// <summary>
/// The MySQL Database access.
/// </summary>
public class MySqlDbAccess : DbAccessBase
{
    /// <summary>
    /// The provider type name.
    /// </summary>
    public const string ProviderTypeName = "MySql.Data.MySqlClient";

    /// <summary>
    /// The dialect of all connections, it keeps the prepared parts of the statements.
    /// </summary>
    private readonly static MySqlDialect ForumDialect = new(new DialectOptions { Naming = new ForumNamingStrategy() });

    /// <summary>
    /// Initializes a new instance of the <see cref="MySqlDbAccess"/> class.
    /// </summary>
    /// <param name="dbProviderFactory">
    /// The database provider factory.
    /// </param>
    public MySqlDbAccess(Func<string, DbProviderFactory> dbProviderFactory)
        : base(dbProviderFactory, new MySqlDbInformation())
    {
    }

    /// <summary>
    /// Gets the SQL dialect with the table names of the forum.
    /// </summary>
    public override Dialect Dialect => ForumDialect;
}