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

using MySql.Data.MySqlClient;

using Npgsql;

/// <summary>
/// A MySQL (MariaDB) or PostgreSQL server in a docker container, for the snapshots of the releases and the upgrade
/// tests. The snapshots are gzipped SQL dumps. The container is started once and left running (it is reused by the
/// next run). The versions are fixed, the dumps are restored into the same server version they were made with.
/// </summary>
public sealed class DumpContainer
{
    /// <summary>
    /// The password of the root (MariaDB) or postgres (PostgreSQL) user.
    /// </summary>
    public const string Password = "MyPass@word";

    private readonly SemaphoreSlim startLock = new(1, 1);

    private bool started;

    static DumpContainer()
    {
        // the forum sets it in the PostgreSQL dialect, Npgsql reads it once: before the first connection of the tests
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }

    private DumpContainer(DatabaseType type, string containerName, string image, int port)
    {
        this.Type = type;
        this.ContainerName = containerName;
        this.Image = image;
        this.Port = port;
    }

    /// <summary>
    /// The MariaDB server (the MySQL database type of the forum).
    /// </summary>
    public static DumpContainer MySql { get; } = new(DatabaseType.MySql, "yaf-upgrade-mariadb", "mariadb:12.2", 8013);

    /// <summary>
    /// The PostgreSQL server.
    /// </summary>
    public static DumpContainer PostgreSql { get; } =
        new(DatabaseType.PostgreSQL, "yaf-upgrade-postgres", "postgres:18-alpine", 8014);

    /// <summary>
    /// Gets the database type.
    /// </summary>
    public DatabaseType Type { get; }

    /// <summary>
    /// Gets the name of the container.
    /// </summary>
    public string ContainerName { get; }

    /// <summary>
    /// Gets the port on the host.
    /// </summary>
    public int Port { get; }

    private string Image { get; }

    /// <summary>
    /// Gets the ADO.NET provider factory.
    /// </summary>
    public DbProviderFactory Factory =>
        this.Type == DatabaseType.MySql ? MySqlClientFactory.Instance : NpgsqlFactory.Instance;

    /// <summary>
    /// Gets the container of a database type.
    /// </summary>
    public static DumpContainer Of(DatabaseType type) =>
        type switch
        {
            DatabaseType.MySql => MySql,
            DatabaseType.PostgreSQL => PostgreSql,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

    /// <summary>
    /// The connection string for a database (the same for the old releases and the current version).
    /// </summary>
    public string ConnectionString(string database) =>
        this.Type == DatabaseType.MySql
            ? $"Server=localhost;Port={this.Port};Database={database};User Id=root;Password={Password};AllowLoadLocalInfile=true;CharSet=utf8mb4"
            : $"Server=localhost;Port={this.Port};Database={database};User Id=postgres;Password={Password}";

    /// <summary>
    /// Starts the container if it does not run, and waits until the server accepts connections.
    /// </summary>
    public async Task EnsureStartedAsync()
    {
        await this.startLock.WaitAsync();

        try
        {
            if (this.started)
            {
                return;
            }

            var state = await Docker.RunAsync($"inspect -f {{{{.State.Running}}}} {this.ContainerName}", throwOnError: false);

            if (state.ExitCode != 0)
            {
                var environment = this.Type == DatabaseType.MySql
                                      ? $"-e MARIADB_ROOT_PASSWORD={Password}"
                                      : $"-e POSTGRES_PASSWORD={Password}";

                await Docker.RunAsync(
                    $"run -d --name {this.ContainerName} {environment} -p {this.Port}:{(this.Type == DatabaseType.MySql ? 3306 : 5432)} {this.Image}");
            }
            else if (state.Output.Trim() != "true")
            {
                await Docker.RunAsync($"start {this.ContainerName}");
            }

            // the server of the image restarts once after its first initialization
            var timeout = DateTime.UtcNow.AddMinutes(3);
            var connected = 0;

            while (connected < 2)
            {
                try
                {
                    await this.ScalarAsync(this.AdminDatabase, "SELECT 1");
                    connected++;
                }
                catch (DbException) when (DateTime.UtcNow < timeout)
                {
                    connected = 0;
                }
                catch (InvalidOperationException) when (DateTime.UtcNow < timeout)
                {
                    connected = 0;
                }

                await Task.Delay(TimeSpan.FromSeconds(2));
            }

            this.started = true;
        }
        finally
        {
            this.startLock.Release();
        }
    }

    /// <summary>
    /// Creates an empty database (an existing one is dropped).
    /// </summary>
    public async Task CreateDatabaseAsync(string database)
    {
        await this.DropDatabaseAsync(database);

        await this.ExecuteAsync(
            this.AdminDatabase,
            this.Type == DatabaseType.MySql
                ? $"CREATE DATABASE `{database}` CHARACTER SET utf8mb4"
                : $"CREATE DATABASE \"{database}\"");
    }

    /// <summary>
    /// Drops a database if it exists.
    /// </summary>
    public async Task DropDatabaseAsync(string database)
    {
        ClearPools();

        await this.ExecuteAsync(
            this.AdminDatabase,
            this.Type == DatabaseType.MySql
                ? $"DROP DATABASE IF EXISTS `{database}`"
                : $"DROP DATABASE IF EXISTS \"{database}\" WITH (FORCE)");
    }

    /// <summary>
    /// Writes a gzipped SQL dump of a database to a file on the host.
    /// </summary>
    public async Task BackupAsync(string database, string file)
    {
        var containerFile = $"/tmp/{database}.sql";

        ClearPools();

        var dump = this.Type == DatabaseType.MySql
                       ? $"mariadb-dump -uroot -p'{Password}' --single-transaction --routines --triggers --skip-dump-date {database}"
                       : $"pg_dump -U postgres --no-owner --no-privileges {database}";

        // no pipe: the shells of the images do not fail on an error inside a pipe (no pipefail)
        await Docker.RunAsync($"exec {this.ContainerName} sh -c \"{dump} > {containerFile} && gzip -9 -f {containerFile}\"");

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        await Docker.RunAsync($"cp {this.ContainerName}:{containerFile}.gz \"{file}\"");
        await Docker.RunAsync($"exec {this.ContainerName} rm -f {containerFile}.gz");
    }

    /// <summary>
    /// Restores a dump file of the host into a database (an existing one is replaced).
    /// </summary>
    public async Task RestoreAsync(string file, string database)
    {
        var containerFile = $"/tmp/{database}.sql";

        await Docker.RunAsync($"cp \"{file}\" {this.ContainerName}:{containerFile}.gz");

        await this.CreateDatabaseAsync(database);

        var load = this.Type == DatabaseType.MySql
                       ? $"mariadb -uroot -p'{Password}' {database}"
                       : $"psql -U postgres -q -v ON_ERROR_STOP=1 -d {database}";

        await Docker.RunAsync(
            $"exec {this.ContainerName} sh -c \"gunzip -f {containerFile}.gz && {load} < {containerFile} > /dev/null\"");
        await Docker.RunAsync($"exec {this.ContainerName} rm -f {containerFile}");
    }

    /// <summary>
    /// Runs a command on a database.
    /// </summary>
    public async Task ExecuteAsync(string database, string sql)
    {
        await using var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = this.ConnectionString(database);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = sql;
        command.CommandTimeout = 600;

        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Closes the pooled connections (they keep a database busy).
    /// </summary>
    public static void ClearPools()
    {
        MySqlConnection.ClearAllPools();
        NpgsqlConnection.ClearAllPools();
    }

    private string AdminDatabase => this.Type == DatabaseType.MySql ? "mysql" : "postgres";

    private async Task<object> ScalarAsync(string database, string sql)
    {
        await using var connection = this.Factory.CreateConnection()!;

        connection.ConnectionString = this.ConnectionString(database);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText = sql;

        return await command.ExecuteScalarAsync();
    }
}
