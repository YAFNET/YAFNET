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

using System.Data.SQLite;
using System.IO.Compression;

/// <summary>
/// The database snapshots of the releases, in the Snapshots folder of the project:
/// a SQL Server backup (compressed by SQL Server), a gzipped SQLite database file or a gzipped SQL dump
/// (MySQL, PostgreSQL).
/// </summary>
public static class SnapshotStore
{
    /// <summary>
    /// Gets the folder of the snapshots (in the project, the generator writes them there).
    /// </summary>
    public static string Folder { get; } = Path.Combine(FindProjectFolder(), "Snapshots");

    /// <summary>
    /// The folder for downloaded releases, installed sites and temporary databases (outside of the repository).
    /// </summary>
    public static string WorkFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YAFNET.UpgradeTests");

    /// <summary>
    /// The snapshot file of a release and database type.
    /// </summary>
    public static string GetFile(ForumRelease release, DatabaseType database) =>
        Path.Combine(
            Folder,
            database switch
            {
                DatabaseType.SqlServer => $"{release.SnapshotName(database)}.bak",
                DatabaseType.Sqlite => $"{release.SnapshotName(database)}.db.gz",
                _ => $"{release.SnapshotName(database)}.sql.gz"
            });

    /// <summary>
    /// Writes a SQLite database file as snapshot.
    /// </summary>
    public static async Task SaveSqliteAsync(string databaseFile, string snapshotFile)
    {
        // the old forum used the write-ahead log, its changes are written into the database file
        await using (var connection = new SQLiteConnection($"Data Source={databaseFile};Version=3;"))
        {
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();

            command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE)";

            await command.ExecuteNonQueryAsync();
        }

        SQLiteConnection.ClearAllPools();

        Directory.CreateDirectory(Path.GetDirectoryName(snapshotFile)!);

        await using var source = File.OpenRead(databaseFile);
        await using var target = File.Create(snapshotFile);
        await using var gzip = new GZipStream(target, CompressionLevel.SmallestSize);

        await source.CopyToAsync(gzip);
    }

    /// <summary>
    /// Extracts a SQLite snapshot into a database file.
    /// </summary>
    public static async Task RestoreSqliteAsync(string snapshotFile, string databaseFile)
    {
        DeleteSqlite(databaseFile);

        await using var source = File.OpenRead(snapshotFile);
        await using var gzip = new GZipStream(source, CompressionMode.Decompress);
        await using var target = File.Create(databaseFile);

        await gzip.CopyToAsync(target);
    }

    /// <summary>
    /// Deletes a SQLite database file with its write-ahead log (it would be applied to the next file of that name).
    /// </summary>
    public static void DeleteSqlite(string databaseFile)
    {
        foreach (var file in new[] { databaseFile, databaseFile + "-wal", databaseFile + "-shm", databaseFile + "-journal" })
        {
            File.Delete(file);
        }
    }

    private static string FindProjectFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "YAFNET.Tests.UpgradeTests.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The folder of YAFNET.Tests.UpgradeTests was not found.");
    }
}
