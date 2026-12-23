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

namespace YAF.Tests.UpgradeTests.Infrastructure;

using System.Data.Common;
using System.Data.SQLite;
using System.Text.RegularExpressions;

using Microsoft.Data.SqlClient;

/// <summary>
/// A database of a test for the current version: restored from a snapshot or empty (a new install).
/// </summary>
public sealed partial class TestDatabase : IAsyncDisposable
{
    /// <summary>
    /// The login of the forum on SQL Server, when it is not the one of the tests.
    /// </summary>
    private string login;

    private TestDatabase(DatabaseType type, string name)
    {
        this.Type = type;
        this.Name = name;
        this.SqliteFile = Path.Combine(SnapshotStore.WorkFolder, "databases", $"{name}.db");
        this.ForumConnectionString = this.ConnectionString;
    }

    /// <summary>
    /// Gets the database type.
    /// </summary>
    public DatabaseType Type { get; }

    /// <summary>
    /// Gets the name of the database (the file name for SQLite).
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the connection string for the forum, by default the one of the tests.
    /// </summary>
    public string ForumConnectionString { get; private set; }

    /// <summary>
    /// Gets the connection string of the administrator, for the tests.
    /// </summary>
    public string ConnectionString =>
        this.Type switch
        {
            DatabaseType.SqlServer => SqlServerContainer.ConnectionString(this.Name),
            DatabaseType.Sqlite => $"Data Source={this.SqliteFile};Version=3;",
            _ => DumpContainer.Of(this.Type).ConnectionString(this.Name)
        };

    /// <summary>
    /// Gets the connection string for an old release (.NET Framework).
    /// </summary>
    public string LegacyConnectionString =>
        this.Type == DatabaseType.SqlServer ? SqlServerContainer.LegacyConnectionString(this.Name) : this.ConnectionString;

    /// <summary>
    /// Gets the provider name of the forum configuration (BoardConfiguration:ConnectionProviderName).
    /// </summary>
    public string ProviderName =>
        this.Type switch
        {
            DatabaseType.SqlServer => "Microsoft.Data.SqlClient",
            DatabaseType.Sqlite => "System.Data.SQLite",
            DatabaseType.MySql => "MySql.Data.MySqlClient",
            _ => "Npgsql Data Provider"
        };

    /// <summary>
    /// Gets the ADO.NET provider factory.
    /// </summary>
    public DbProviderFactory Factory =>
        this.Type switch
        {
            DatabaseType.SqlServer => SqlClientFactory.Instance,
            DatabaseType.Sqlite => SQLiteFactory.Instance,
            _ => DumpContainer.Of(this.Type).Factory
        };

    /// <summary>
    /// Gets the SQL literal of true (PostgreSQL has a boolean type).
    /// </summary>
    public string True => this.Type == DatabaseType.PostgreSQL ? "true" : "1";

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
            default:
                await DumpContainer.Of(type).EnsureStartedAsync();
                await DumpContainer.Of(type).RestoreAsync(snapshot, database.Name);
                break;
        }

        return database;
    }

    /// <summary>
    /// Creates an empty database: for a new install of the current version, or the one the snapshot generator
    /// installs an old release into.
    /// </summary>
    public static async Task<TestDatabase> CreateEmptyAsync(DatabaseType type, string name = null)
    {
        var database = new TestDatabase(type, name ?? $"yaf_new_install_{type}".ToLowerInvariant());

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
            default:
                await DumpContainer.Of(type).EnsureStartedAsync();
                await DumpContainer.Of(type).CreateDatabaseAsync(database.Name);
                break;
        }

        return database;
    }

    /// <summary>
    /// The forum uses a login of its own on SQL Server: an owner of the database with another default schema than dbo.
    /// </summary>
    public async Task UseLoginWithOtherSchemaAsync()
    {
        this.login = $"{this.Name}_{Guid.NewGuid():N}";

        // only for this test, the login is deleted with the database
        var password = $"Aa1!{Guid.NewGuid():N}";

        await SqlServerContainer.ExecuteAsync("master", $"CREATE LOGIN [{this.login}] WITH PASSWORD = '{password}'");
        await SqlServerContainer.ExecuteAsync(
            this.Name,
            $"""
             EXEC('CREATE SCHEMA [other]');
             CREATE USER [{this.login}] WITH DEFAULT_SCHEMA = [other];
             ALTER ROLE db_owner ADD MEMBER [{this.login}];
             """);

        this.ForumConnectionString =
            new SqlConnectionStringBuilder(this.ConnectionString) { UserID = this.login, Password = password }.ConnectionString;
    }

    /// <summary>
    /// Saves the database as the snapshot file.
    /// </summary>
    public async Task SaveSnapshotAsync(string snapshot)
    {
        switch (this.Type)
        {
            case DatabaseType.SqlServer:
                await SqlServerContainer.BackupAsync(this.Name, snapshot);
                break;
            case DatabaseType.Sqlite:
                SQLiteConnection.ClearAllPools();
                await SnapshotStore.SaveSqliteAsync(this.SqliteFile, snapshot);
                break;
            default:
                await DumpContainer.Of(this.Type).BackupAsync(this.Name, snapshot);
                break;
        }
    }

    /// <summary>
    /// The SQL for the database type: the names in brackets ([yaf_Topic], [TopicID]) are quoted for the database
    /// (PostgreSQL only finds the tables and columns of the forum by their quoted names).
    /// </summary>
    public string Sql(string sql) =>
        this.Type switch
        {
            DatabaseType.MySql => BracketNameRegex().Replace(sql, "`$1`"),
            DatabaseType.PostgreSQL => BracketNameRegex().Replace(sql, "\"$1\""),
            _ => sql
        };

    /// <summary>
    /// Runs a query and returns the first column of the first row.
    /// </summary>
    /// <remarks>The names in brackets are quoted for the database, see <see cref="Sql"/>.</remarks>
    public async Task<object> ScalarAsync(string sql)
    {
        await using var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = this.ConnectionString;

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = this.Sql(sql);

        var value = await command.ExecuteScalarAsync();

        return value is DBNull ? null : value;
    }

    /// <summary>
    /// Runs a query and returns the values of its rows.
    /// </summary>
    /// <remarks>The names in brackets are quoted for the database, see <see cref="Sql"/>.</remarks>
    public async Task<List<object[]>> QueryAsync(string sql)
    {
        await using var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = this.ConnectionString;

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = this.Sql(sql);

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
        DumpContainer.ClearPools();

        switch (this.Type)
        {
            case DatabaseType.SqlServer:
                await SqlServerContainer.DropDatabaseAsync(this.Name);

                if (this.login != null)
                {
                    await SqlServerContainer.ExecuteAsync("master", $"DROP LOGIN [{this.login}]");
                }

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
            default:
                await DumpContainer.Of(this.Type).DropDatabaseAsync(this.Name);
                break;
        }
    }

    [GeneratedRegex(@"\[(\w+)\]")]
    private static partial Regex BracketNameRegex();
}
