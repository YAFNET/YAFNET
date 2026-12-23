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

// The forum of the tests runs on System.Data.SQLite, or on Microsoft.Data.Sqlite with
// dotnet test -p:SqliteProvider=Microsoft.Data.Sqlite (YAFNET.Data.Sqlite.Data, the provider of YAF-SqliteData.csproj).
// The aliases let the tests use the names of System.Data.SQLite for both.
#if MICROSOFT_DATA_SQLITE
global using SQLiteConnection = Microsoft.Data.Sqlite.SqliteConnection;
global using SQLiteException = Microsoft.Data.Sqlite.SqliteException;
global using SQLiteFactory = Microsoft.Data.Sqlite.SqliteFactory;
#else
global using System.Data.SQLite;
#endif

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using System.Threading;

/// <summary>
/// What differs between System.Data.SQLite and Microsoft.Data.Sqlite in the tests.
/// </summary>
public static class SqliteHostProvider
{
    /// <summary>
    /// The provider name of the forum configuration.
    /// </summary>
#if MICROSOFT_DATA_SQLITE
    public const string ProviderName = "Microsoft.Data.Sqlite";
#else
    public const string ProviderName = "System.Data.SQLite";
#endif

    /// <summary>
    /// The name of the release package for the provider.
    /// </summary>
#if MICROSOFT_DATA_SQLITE
    public const string PackageName = "SqliteData";
#else
    public const string PackageName = "Sqlite";
#endif

    /// <summary>
    /// The connection string of the forum, as in the application settings of the provider.
    /// </summary>
    /// <param name="file">The database file.</param>
    /// <returns>The connection string.</returns>
    public static string ForumConnectionString(string file)
    {
#if MICROSOFT_DATA_SQLITE
        return $"Data Source={file}";
#else
        return $"Data Source={file};Version=3;";
#endif
    }

    /// <summary>
    /// The connection string of a database file which isn't created when it is missing.
    /// </summary>
    /// <param name="file">The database file.</param>
    /// <returns>The connection string.</returns>
    public static string ExistingFileConnectionString(string file)
    {
#if MICROSOFT_DATA_SQLITE
        return $"Data Source={file};Mode=ReadWrite";
#else
        return $"Data Source={file};Version=3;FailIfMissing=True;";
#endif
    }

    /// <summary>
    /// The connection string of the tests, which waits for the forum and isn't kept in the pool.
    /// </summary>
    /// <param name="file">The database file.</param>
    /// <returns>The connection string.</returns>
    public static string TestConnectionString(string file)
    {
#if MICROSOFT_DATA_SQLITE
        return $"Data Source={file};Default Timeout=5;Pooling=False;Foreign Keys=False";
#else
        return $"Data Source={file};Version=3;BusyTimeout=5000;Pooling=False;Foreign Keys=False;";
#endif
    }

    /// <summary>
    /// Determines whether the database was locked by another connection (SQLITE_BUSY or SQLITE_LOCKED).
    /// </summary>
    /// <param name="exception">The exception.</param>
    /// <returns><see langword="true"/> if the database was locked.</returns>
    public static bool IsLocked(SQLiteException exception)
    {
#if MICROSOFT_DATA_SQLITE
        return exception.SqliteErrorCode is 5 or 6;
#else
        return (exception.ResultCode & (SQLiteErrorCode)0xFF) is SQLiteErrorCode.Busy or SQLiteErrorCode.Locked;
#endif
    }
}

/// <summary>
/// Counts the connections that are opened until it is disposed. Microsoft.Data.Sqlite and the drivers of the servers
/// have no event for an opened connection, there the connections that run a command of the forum are counted.
/// </summary>
public sealed class OpenedConnections : IDisposable
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<object, bool> connections =
        new(ReferenceEqualityComparer.Instance);

#if MICROSOFT_DATA_SQLITE
    /// <summary>
    /// Initializes a new instance of the <see cref="OpenedConnections"/> class.
    /// </summary>
    public OpenedConnections()
    {
        YAF.Core.Data.DbAccessBase.BeforeExecute = command => this.connections.TryAdd(command.Connection, true);
    }

    /// <summary>
    /// Gets the number of opened connections.
    /// </summary>
    public int Count => this.connections.Count;

    /// <inheritdoc />
    public void Dispose()
    {
        YAF.Core.Data.DbAccessBase.BeforeExecute = null;
    }
#else
    private int count;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenedConnections"/> class.
    /// </summary>
    public OpenedConnections()
    {
        SQLiteConnection.Changed += this.Changed;

        if (HostDatabase.Kind != HostDatabaseKind.Sqlite)
        {
            YAF.Core.Data.DbAccessBase.BeforeExecute = command => this.connections.TryAdd(command.Connection, true);
        }
    }

    /// <summary>
    /// Gets the number of opened connections.
    /// </summary>
    public int Count => Volatile.Read(ref this.count) + this.connections.Count;

    /// <inheritdoc />
    public void Dispose()
    {
        SQLiteConnection.Changed -= this.Changed;
        YAF.Core.Data.DbAccessBase.BeforeExecute = null;
    }

    private void Changed(object sender, ConnectionEventArgs e)
    {
        if (e.EventType == SQLiteConnectionEventType.Opened)
        {
            Interlocked.Increment(ref this.count);
        }
    }
#endif
}
