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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.UpgradeTests.Infrastructure;

using System.Data.Common;
using System.Data.SQLite;

using Microsoft.Data.SqlClient;

/// <summary>
/// A database of a test for the current version: restored from a snapshot or empty (a new install).
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private TestDatabase(DatabaseType type, string name)
    {
        this.Type = type;
        this.Name = name;
        this.SqliteFile = Path.Combine(SnapshotStore.WorkFolder, "databases", $"{name}.db");
    }

    /// <summary>
    /// Gets the database type.
    /// </summary>
    public DatabaseType Type { get; }

    /// <summary>
    /// Gets the name of the database (SQL Server) or of the file (SQLite).
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the connection string for the forum.
    /// </summary>
    public string ConnectionString =>
        this.Type == DatabaseType.SqlServer
            ? SqlServerContainer.ConnectionString(this.Name)
            : $"Data Source={this.SqliteFile};Version=3;";

    /// <summary>
    /// Gets the provider name of the forum configuration (BoardConfiguration:ConnectionProviderName).
    /// </summary>
    public string ProviderName =>
        this.Type == DatabaseType.SqlServer ? "Microsoft.Data.SqlClient" : "System.Data.SQLite";

    /// <summary>
    /// Gets the ADO.NET provider factory.
    /// </summary>
    public DbProviderFactory Factory =>
        this.Type == DatabaseType.SqlServer ? SqlClientFactory.Instance : SQLiteFactory.Instance;

    private string SqliteFile { get; }

    /// <summary>
    /// Creates the database from the snapshot of a release.
    /// </summary>
    public static async Task<TestDatabase> RestoreAsync(ForumRelease release, DatabaseType type)
    {
        var snapshot = SnapshotStore.GetFile(release, type);

        if (!File.Exists(snapshot))
        {
            Assert.Ignore($"There is no snapshot {snapshot}, run the SnapshotGenerator first.");
        }

        var database = new TestDatabase(type, "yaf_upgrade_" + release.Version.Replace('.', '_'));

        switch (type)
        {
            case DatabaseType.SqlServer:
                await SqlServerContainer.EnsureStartedAsync();
                await SqlServerContainer.RestoreAsync(snapshot, database.Name);
                break;
            case DatabaseType.Sqlite:
                Directory.CreateDirectory(Path.GetDirectoryName(database.SqliteFile)!);
                await SnapshotStore.RestoreSqliteAsync(snapshot, database.SqliteFile);
                break;
        }

        return database;
    }

    /// <summary>
    /// Creates an empty database, for a new install of the current version.
    /// </summary>
    public static async Task<TestDatabase> CreateEmptyAsync(DatabaseType type)
    {
        var database = new TestDatabase(type, $"yaf_new_install_{type}".ToLowerInvariant());

        switch (type)
        {
            case DatabaseType.SqlServer:
                await SqlServerContainer.EnsureStartedAsync();
                await SqlServerContainer.CreateDatabaseAsync(database.Name);
                break;
            case DatabaseType.Sqlite:
                Directory.CreateDirectory(Path.GetDirectoryName(database.SqliteFile)!);
                SnapshotStore.DeleteSqlite(database.SqliteFile);
                break;
        }

        return database;
    }

    /// <summary>
    /// Runs a query and returns the first column of the first row.
    /// </summary>
    public async Task<object> ScalarAsync(string sql)
    {
        await using var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = this.ConnectionString;

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = sql;

        var value = await command.ExecuteScalarAsync();

        return value is DBNull ? null : value;
    }

    /// <summary>
    /// Runs a query and returns the values of its rows.
    /// </summary>
    public async Task<List<object[]>> QueryAsync(string sql)
    {
        await using var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = this.ConnectionString;

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = sql;

        await using var reader = await command.ExecuteReaderAsync();

        var rows = new List<object[]>();

        while (await reader.ReadAsync())
        {
            var values = new object[reader.FieldCount];

            reader.GetValues(values);

            rows.Add(values);
        }

        return rows;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearAllPools();
        SQLiteConnection.ClearAllPools();

        switch (this.Type)
        {
            case DatabaseType.SqlServer:
                await SqlServerContainer.DropDatabaseAsync(this.Name);
                break;
            case DatabaseType.Sqlite:
                try
                {
                    SnapshotStore.DeleteSqlite(this.SqliteFile);
                }
                catch (IOException)
                {
                    // the file can still be locked
                }

                break;
        }
    }
}
