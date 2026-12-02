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

using System.Diagnostics;

using Microsoft.Data.SqlClient;

/// <summary>
/// A SQL Server in a docker container, for the snapshots of the releases and the upgrade tests.
/// The container is started once and left running (it is reused by the next run).
/// </summary>
public static class SqlServerContainer
{
    /// <summary>
    /// The name of the container.
    /// </summary>
    public const string ContainerName = "yaf-upgrade-mssql";

    /// <summary>
    /// The port on the host.
    /// </summary>
    public const int Port = 8012;

    /// <summary>
    /// The password of the sa user.
    /// </summary>
    public const string Password = "MyPass@word";

    private const string Image = "mcr.microsoft.com/mssql/server:2025-latest";

    /// <summary>
    /// The folder of the backups in the container.
    /// </summary>
    private const string ContainerFolder = "/var/opt/mssql/data";

    private readonly static SemaphoreSlim StartLock = new(1, 1);

    private static bool started;

    /// <summary>
    /// The connection string for a database, for the old releases (System.Data.SqlClient of the .NET Framework).
    /// </summary>
    public static string LegacyConnectionString(string database) =>
        $"Data Source=localhost,{Port};Initial Catalog={database};User ID=sa;Password={Password}";

    /// <summary>
    /// The connection string for a database, for the current version (Microsoft.Data.SqlClient).
    /// </summary>
    public static string ConnectionString(string database) =>
        $"Data Source=localhost,{Port};Initial Catalog={database};User ID=sa;Password={Password};TrustServerCertificate=true";

    /// <summary>
    /// Starts the container if it does not run, and waits until SQL Server accepts connections.
    /// </summary>
    public static async Task EnsureStartedAsync()
    {
        await StartLock.WaitAsync();

        try
        {
            if (started)
            {
                return;
            }

            var state = await Docker.RunAsync($"inspect -f {{{{.State.Running}}}} {ContainerName}", throwOnError: false);

            if (state.ExitCode != 0)
            {
                await Docker.RunAsync(
                    $"run -d --name {ContainerName} -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD={Password} -p {Port}:1433 {Image}");
            }
            else if (state.Output.Trim() != "true")
            {
                await Docker.RunAsync($"start {ContainerName}");
            }

            var timeout = DateTime.UtcNow.AddMinutes(3);

            while (true)
            {
                try
                {
                    await ExecuteAsync("master", "SELECT 1");
                    break;
                }
                catch (SqlException) when (DateTime.UtcNow < timeout)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2));
                }
            }

            started = true;
        }
        finally
        {
            StartLock.Release();
        }
    }

    /// <summary>
    /// Creates an empty database (an existing one is dropped).
    /// </summary>
    public static async Task CreateDatabaseAsync(string database)
    {
        await DropDatabaseAsync(database);
        await ExecuteAsync("master", $"CREATE DATABASE [{database}]");
    }

    /// <summary>
    /// Drops a database if it exists.
    /// </summary>
    public static Task DropDatabaseAsync(string database) =>
        ExecuteAsync(
            "master",
            $"""
             IF DB_ID('{database}') IS NOT NULL
             BEGIN
                 ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                 DROP DATABASE [{database}];
             END
             """);

    /// <summary>
    /// Writes a compressed backup of a database to a file on the host.
    /// </summary>
    public static async Task BackupAsync(string database, string file)
    {
        var containerFile = $"{ContainerFolder}/{database}.bak";

        // the connections of the old forum keep the database busy
        SqlConnection.ClearAllPools();

        await ExecuteAsync(
            "master",
            $"BACKUP DATABASE [{database}] TO DISK = N'{containerFile}' WITH FORMAT, INIT, COMPRESSION, COPY_ONLY");

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        await Docker.RunAsync($"cp {ContainerName}:{containerFile} \"{file}\"");
        await Docker.RunAsync($"exec {ContainerName} rm -f {containerFile}");
    }

    /// <summary>
    /// Restores a backup file of the host into a database (an existing one is replaced).
    /// </summary>
    public static async Task RestoreAsync(string file, string database)
    {
        var containerFile = $"{ContainerFolder}/{database}.bak";

        await Docker.RunAsync($"cp \"{file}\" {ContainerName}:{containerFile}");

        // the file is copied as root, SQL Server runs as mssql
        await Docker.RunAsync($"exec -u root {ContainerName} chown mssql {containerFile}");

        await DropDatabaseAsync(database);

        var files = new List<(string LogicalName, string Type)>();

        await using (var connection = new SqlConnection(ConnectionString("master")))
        {
            await connection.OpenAsync();

            await using var command = new SqlCommand($"RESTORE FILELISTONLY FROM DISK = N'{containerFile}'", connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                files.Add((reader.GetString(reader.GetOrdinal("LogicalName")), reader.GetString(reader.GetOrdinal("Type"))));
            }
        }

        var moves = files.Select(
            f => $"MOVE N'{f.LogicalName}' TO N'{ContainerFolder}/{database}_{f.LogicalName}.{(f.Type == "L" ? "ldf" : "mdf")}'");

        await ExecuteAsync(
            "master",
            $"RESTORE DATABASE [{database}] FROM DISK = N'{containerFile}' WITH REPLACE, {string.Join(", ", moves)}");

        await Docker.RunAsync($"exec {ContainerName} rm -f {containerFile}");
    }

    /// <summary>
    /// Runs a command on a database.
    /// </summary>
    public static async Task ExecuteAsync(string database, string sql)
    {
        await using var connection = new SqlConnection(ConnectionString(database));

        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 600 };

        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Runs a query on a database and returns the first column of the first row.
    /// </summary>
    public static async Task<object> ScalarAsync(string database, string sql)
    {
        await using var connection = new SqlConnection(ConnectionString(database));

        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);

        return await command.ExecuteScalarAsync();
    }
}

/// <summary>
/// Runs the docker command line.
/// </summary>
public static class Docker
{
    /// <summary>
    /// Runs docker with the arguments and returns the exit code and the output.
    /// </summary>
    public static async Task<(int ExitCode, string Output)> RunAsync(string arguments, bool throwOnError = true)
    {
        using var process = Process.Start(
            new ProcessStartInfo("docker", arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            })!;

        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        if (throwOnError && process.ExitCode != 0)
        {
            throw new InvalidOperationException($"docker {arguments} failed ({process.ExitCode}): {await error}");
        }

        return (process.ExitCode, await output + await error);
    }
}
