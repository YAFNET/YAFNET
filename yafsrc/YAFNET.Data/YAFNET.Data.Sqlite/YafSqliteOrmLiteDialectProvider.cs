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

namespace YAF.Data.Sqlite;

/// <summary>
/// The YAF Sqlite ORM lite dialect provider.
/// </summary>
public class YafSqliteOrmLiteDialectProvider : SqliteOrmLiteDialectProvider
{
    /// <summary>
    /// Initializes a new instance of the <see cref="YafSqliteOrmLiteDialectProvider"/> class.
    /// </summary>
    public YafSqliteOrmLiteDialectProvider()
    {
        this.NamingStrategy = new YafNamingStrategyBaseOverride();
    }

#if MICROSOFT_DATA_SQLITE
    /// <summary>
    /// Creates a connection that doesn't sync every commit to the disk, see <see cref="SqliteSynchronousNormalConnection"/>.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>The connection.</returns>
    protected override IDbConnection CreateConnection(string connectionString)
    {
        return new SqliteSynchronousNormalConnection(connectionString);
    }
#endif

    /// <summary>
    /// Gets or sets the instance.
    /// </summary>
    public new static YafSqliteOrmLiteDialectProvider Instance { get; set; } = new ();
}