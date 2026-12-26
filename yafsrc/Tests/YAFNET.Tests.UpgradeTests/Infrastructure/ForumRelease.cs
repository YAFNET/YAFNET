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

/// <summary>
/// The database types of the forum.
/// </summary>
public enum DatabaseType
{
    /// <summary>
    /// Microsoft SQL Server, the only database before YAF.NET 3.0.
    /// </summary>
    SqlServer,

    /// <summary>
    /// SQLite (System.Data.SQLite).
    /// </summary>
    Sqlite,

    /// <summary>
    /// MySQL (the tests use MariaDB).
    /// </summary>
    MySql,

    /// <summary>
    /// PostgreSQL.
    /// </summary>
    PostgreSQL
}

/// <summary>
/// A released version of the forum that can be installed and upgraded to the current version.
/// </summary>
/// <param name="Version">The version, as it is written in the snapshot names.</param>
/// <param name="Tag">The tag of the GitHub release.</param>
/// <param name="Assets">The install package of the release for each database type.</param>
public record ForumRelease(string Version, string Tag, IReadOnlyDictionary<DatabaseType, string> Assets)
{
    /// <summary>
    /// The releases the upgrade is tested from: the oldest supported release (2.2.4.x) and the last release of
    /// each database version. Before 3.0 the forum only runs on SQL Server, 3.x on all four database types.
    /// </summary>
    public static IReadOnlyList<ForumRelease> All { get; } =
    [
        // made with the install scripts of the tags release_0_9_9b and release_1_0_2 (there are no packages): 0.9.9
        // is the first version with a version of the database, its flags are columns of their own (IsAdmin, Approved ...)
        new("0.9.9", "release_0_9_9b", new Dictionary<DatabaseType, string>())
        {
            Databases = [DatabaseType.SqlServer],
            HasEventLog = false
        },
        new("1.0.2", "release_1_0_2", new Dictionary<DatabaseType, string>())
        {
            Databases = [DatabaseType.SqlServer]
        },
        // not on GitHub: the package has to be in the releases folder of the work folder (see the README),
        // users of the YAF tables only (no membership provider), ASP.NET 2.0
        new("1.9.1", null, new Dictionary<DatabaseType, string>
        {
            [DatabaseType.SqlServer] = "YAF-v1.9.1-FINAL-BIN.zip"
        })
        {
            Clr = "v2.0"
        },
        // not on GitHub: a forum installed and used by hand (the backup of SQL Server), its users have the
        // passwords of the old YAF membership provider
        new("1.9.6.1", null, new Dictionary<DatabaseType, string>())
        {
            Databases = [DatabaseType.SqlServer],
            Seed = new ForumSeed(
                "yaf 1.96",
                "Watcher1234!",
                "Watcher1234!",
                "Watcher1234!",
                "testopic b",
                // the upgrade adds the attachments of the message as BB codes
                ["sdfsdfsdfsd", "attach test [ATTACH]1[/Attach]  [ATTACH]2[/Attach] "],
                ["sdfsdfsdfsd", "attach test"])
        },
        new("2.2.4.15", "v2.2.4.15", new Dictionary<DatabaseType, string>
        {
            [DatabaseType.SqlServer] = "YAF-v2.2.4.15-Install.zip"
        }),
        new("2.3.1.16", "v2.31.16", new Dictionary<DatabaseType, string>
        {
            [DatabaseType.SqlServer] = "YAF-v2.3.1.16-Install.zip"
        }),
        new("3.2.19", "v3.2.19", new Dictionary<DatabaseType, string>
        {
            [DatabaseType.SqlServer] = "YAF.SqlServer-v3.2.19-Install.zip",
            [DatabaseType.Sqlite] = "YAF.Sqlite-v3.2.19-Install.zip",
            [DatabaseType.MySql] = "YAF.MySql-v3.2.19-Install.zip",
            [DatabaseType.PostgreSQL] = "YAF.PostgreSQL-v3.2.19-Install.zip"
        })
        {
            // the PostgreSQL package does not start without them (its build deletes them from the bin folder),
            // Npgsql 8 needs them; and the pages using Npgsql (a .NET Standard library) only compile with a
            // reference to netstandard
            MissingAssemblies = new Dictionary<DatabaseType, string[]>
            {
                [DatabaseType.PostgreSQL] = ["System.Text.Json/8.0.5", "System.Text.Encodings.Web/8.0.0"]
            },
            NetStandardReference = [DatabaseType.PostgreSQL]
        }
    ];

    /// <summary>
    /// All combinations of release and database type, the test cases.
    /// </summary>
    /// <summary>
    /// The database types of the snapshots (the install packages, if the snapshots are generated).
    /// </summary>
    public IReadOnlyList<DatabaseType> Databases
    {
        get => field ?? [.. this.Assets.Keys];
        init;
    }

    /// <summary>
    /// Whether the database of the release has an event log.
    /// </summary>
    public bool HasEventLog { get; init; } = true;

    /// <summary>
    /// The .NET runtime of the old forum in IIS Express (ASP.NET 2.0 for 1.x).
    /// </summary>
    public string Clr { get; init; } = "v4.0";

    /// <summary>
    /// The NuGet packages ("id/version") whose assemblies (.NET Framework 4.6.2) the install package of a
    /// database type misses, the generator adds them to the bin folder.
    /// </summary>
    public IReadOnlyDictionary<DatabaseType, string[]> MissingAssemblies { get; init; } =
        new Dictionary<DatabaseType, string[]>();

    /// <summary>
    /// The database types whose install package misses the reference to netstandard in the compilation of the
    /// pages (the generator adds it to the web.config).
    /// </summary>
    public IReadOnlyList<DatabaseType> NetStandardReference { get; init; } = [];

    /// <summary>
    /// The data of the forum in the snapshots.
    /// </summary>
    public ForumSeed Seed { get; init; } = SeedData.Generated;

    /// <summary>
    /// The upgrade tests: each release with each database type.
    /// </summary>
    public static IEnumerable<TestCaseData> TestCases =>
        All.SelectMany(
            release => release.Databases.Select(
                database => new TestCaseData(release.Version, database).SetArgDisplayNames(release.Version, database.ToString())));

    /// <summary>
    /// The snapshots the generator makes: the releases with an install package.
    /// </summary>
    public static IEnumerable<TestCaseData> GeneratorCases =>
        All.SelectMany(
            release => release.Assets.Keys.Select(
                database => new TestCaseData(release.Version, database).SetArgDisplayNames(release.Version, database.ToString())));

    /// <summary>
    /// Finds a release by its version.
    /// </summary>
    public static ForumRelease Get(string version) => All.Single(r => r.Version == version);

    /// <summary>
    /// The name of the snapshot of this release for a database type.
    /// </summary>
    public string SnapshotName(DatabaseType database) => $"{this.Version}-{database}";

    /// <inheritdoc />
    public override string ToString() => this.Version;
}
