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

namespace YAF.Data.Sqlite;

using System.Threading.Tasks;

/// <summary>
/// The Sqlite Database access.
/// </summary>
public class SqliteDbAccess : DbAccessBase
{
    /// <summary>
    /// The provider type name.
    /// </summary>
#if MICROSOFT_DATA_SQLITE
    public const string ProviderTypeName = "Microsoft.Data.Sqlite";
#else
    public const string ProviderTypeName = "System.Data.SQLite";
#endif

    /// <summary>
    /// The dialect of all connections, it keeps the prepared parts of the statements.
    /// </summary>
    private readonly static SqliteDialect ForumDialect = new(new DialectOptions { Naming = new ForumNamingStrategy() });

    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteDbAccess"/> class.
    /// </summary>
    /// <param name="dbProviderFactory">
    /// The database provider factory.
    /// </param>
    public SqliteDbAccess(Func<string, DbProviderFactory> dbProviderFactory)
        : base(dbProviderFactory, new SqliteDbInformation())
    {
    }

    /// <summary>
    /// Gets the SQL dialect with the table names of the forum.
    /// </summary>
    public override Dialect Dialect => ForumDialect;

    /// <summary>
    /// The pauses before an operation is tried again after "database is locked" (SQLITE_BUSY).
    /// </summary>
    private readonly static int[] BusyRetryDelays = [100, 300, 600];

#if MICROSOFT_DATA_SQLITE
    /// <summary>
    /// Opens a new connection that does not sync every commit to the disk (PRAGMA synchronous=NORMAL):
    /// System.Data.SQLite gets the setting from the connection string (<see cref="SqliteDbInformation.WithConcurrencySettings"/>),
    /// Microsoft.Data.Sqlite has no keyword for it. With the WAL journal of the forum a write took about 2.5 ms, the
    /// database can not get corrupted, a power loss or a crash of the system can lose the last commits.
    /// </summary>
    /// <returns>The open connection; the caller has to dispose it.</returns>
    public override DatabaseConnection CreateConnectionOpen()
    {
        var connection = base.CreateConnectionOpen();

        SetSynchronousNormal(connection);

        return connection;
    }

    /// <summary>
    /// Opens a new connection that does not sync every commit to the disk, see <see cref="CreateConnectionOpen"/>.
    /// </summary>
    /// <returns>The open connection; the caller has to dispose it.</returns>
    public async override Task<DatabaseConnection> CreateConnectionOpenAsync()
    {
        var connection = await base.CreateConnectionOpenAsync();

        SetSynchronousNormal(connection);

        return connection;
    }

    /// <summary>
    /// Sets synchronous to NORMAL (also for a connection of the pool, the setting belongs to the connection).
    /// </summary>
    /// <param name="connection">The open connection.</param>
    private static void SetSynchronousNormal(DatabaseConnection connection)
    {
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA synchronous=NORMAL;";
            command.ExecuteNonQuery();
        }
        catch
        {
            connection.Dispose();

            throw;
        }
    }

#endif
    /// <summary>
    /// Executes the command, an operation that fails with "database is locked" is tried again
    /// (parallel requests, e.g. the tabs of a page loaded at the same time, can still get SQLITE_BUSY
    /// although the connection waits for the busy timeout). SQLite rejects a statement as a whole,
    /// the operations of the repositories are single statements.
    /// </summary>
    /// <param name="execFunc">The execute function.</param>
    /// <param name="dbTransaction">The database transaction.</param>
    /// <typeparam name="T">The result type.</typeparam>
    /// <returns>The result.</returns>
    public override T Execute<T>(Func<IDbConnection, T> execFunc, IDbTransaction dbTransaction = null)
    {
        // inside a transaction the whole transaction would have to be repeated
        if (dbTransaction != null)
        {
            return base.Execute(execFunc, dbTransaction);
        }

        foreach (var delay in BusyRetryDelays)
        {
            try
            {
                return base.Execute(execFunc, dbTransaction);
            }
            catch (DbException ex) when (IsBusy(ex))
            {
                System.Threading.Thread.Sleep(delay);
            }
        }

        // the last attempt, now the exception is passed on
        return base.Execute(execFunc, dbTransaction);
    }

    /// <summary>
    /// Executes the function with an open connection, an operation that fails with "database is locked"
    /// is tried again (see <see cref="Execute{T}"/>).
    /// </summary>
    /// <param name="execFunc">The execute function.</param>
    /// <typeparam name="T">The result type.</typeparam>
    /// <returns>The result.</returns>
    public async override Task<T> ExecuteAsync<T>(Func<IDbConnection, Task<T>> execFunc)
    {
        foreach (var delay in BusyRetryDelays)
        {
            try
            {
                return await base.ExecuteAsync(execFunc);
            }
            catch (DbException ex) when (IsBusy(ex))
            {
                await Task.Delay(delay);
            }
        }

        // the last attempt, now the exception is passed on
        return await base.ExecuteAsync(execFunc);
    }

    /// <summary>
    /// Checks if the database was locked by another connection.
    /// </summary>
    /// <param name="ex">The exception.</param>
    /// <returns>Returns if the operation can be tried again.</returns>
    private static bool IsBusy(DbException ex)
    {
        // the low byte of an extended result code (e.g. Busy_Recovery) is the primary result code
#if MICROSOFT_DATA_SQLITE
        // SQLITE_BUSY (5) and SQLITE_LOCKED (6)
        return ex is SqliteException sqliteException && (sqliteException.SqliteErrorCode & 0xFF) is 5 or 6;
#else
        return ex is SQLiteException sqliteException
               && (SQLiteErrorCode)((int)sqliteException.ResultCode & 0xFF) is SQLiteErrorCode.Busy or SQLiteErrorCode.Locked;
#endif
    }
}