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

#if MICROSOFT_DATA_SQLITE
namespace YAF.Data.Sqlite;

/// <summary>
/// A connection of Microsoft.Data.Sqlite that doesn't sync every commit to the disk (PRAGMA synchronous=NORMAL):
/// System.Data.SQLite gets the setting from the connection string (<see cref="SqliteDbInformation.WithConcurrencySettings"/>),
/// Microsoft.Data.Sqlite has no keyword for it. With the WAL journal of the forum a write took about 2.5 ms, the
/// database can not get corrupted, a power loss or a crash of the system can lose the last commits.
/// </summary>
public class SqliteSynchronousNormalConnection : SqliteConnection
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteSynchronousNormalConnection"/> class.
    /// </summary>
    public SqliteSynchronousNormalConnection()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteSynchronousNormalConnection"/> class.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    public SqliteSynchronousNormalConnection(string connectionString)
        : base(connectionString)
    {
    }

    /// <summary>
    /// Opens the connection and sets synchronous to NORMAL (also a connection of the pool, the setting belongs to the
    /// connection). OpenAsync() calls it too.
    /// </summary>
    public override void Open()
    {
        base.Open();

        using var command = this.CreateCommand();
        command.CommandText = "PRAGMA synchronous=NORMAL;";
        command.ExecuteNonQuery();
    }
}

/// <summary>
/// The provider factory of Microsoft.Data.Sqlite with the connections of <see cref="SqliteSynchronousNormalConnection"/>.
/// </summary>
public class SqliteSynchronousNormalFactory : DbProviderFactory
{
    /// <summary>
    /// The instance.
    /// </summary>
    public readonly static SqliteSynchronousNormalFactory Instance = new();

    /// <inheritdoc />
    public override DbConnection CreateConnection() => new SqliteSynchronousNormalConnection();

    /// <inheritdoc />
    public override DbCommand CreateCommand() => SqliteFactory.Instance.CreateCommand();

    /// <inheritdoc />
    public override DbParameter CreateParameter() => SqliteFactory.Instance.CreateParameter();

    /// <inheritdoc />
    public override DbConnectionStringBuilder CreateConnectionStringBuilder() =>
        SqliteFactory.Instance.CreateConnectionStringBuilder();
}
#endif
