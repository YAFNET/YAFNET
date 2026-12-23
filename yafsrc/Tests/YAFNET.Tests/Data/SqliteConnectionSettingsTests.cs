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

namespace YAF.Tests.Data;

using System.IO;
using System.Threading.Tasks;

using YAF.Data.Sqlite;
using YAF.Types.Extensions.Data;
using YAF.Tests.TestInfrastructure;

/// <summary>
/// The connection settings of SQLite for parallel requests (<see cref="SqliteDbInformation.WithConcurrencySettings"/>).
/// </summary>
[TestFixture]
public class SqliteConnectionSettingsTests
{
#if MICROSOFT_DATA_SQLITE
    [Test]
    [Description("Version=3 of the System.Data.SQLite connection strings is removed, Microsoft.Data.Sqlite doesn't know it")]
    public void Version_Is_Removed()
    {
        var builder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(
            SqliteDbInformation.WithConcurrencySettings("Data Source=yafnet.db;Version=3;"));

        builder.DataSource.Should().Be("yafnet.db");
        builder.Pooling.Should().BeTrue("pooled connections keep the WAL index open");
        builder.ContainsKey("version").Should().BeFalse();
        builder.ForeignKeys.Should().BeFalse("System.Data.SQLite doesn't check foreign keys either");
    }

    [Test]
    [Description("Settings of the admin in the connection string are kept")]
    public void Own_Settings_Are_Kept()
    {
        var builder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(
            SqliteDbInformation.WithConcurrencySettings("Data Source=yafnet.db;Default Timeout=100;Pooling=False;Foreign Keys=True"));

        builder.DefaultTimeout.Should().Be(100);
        builder.Pooling.Should().BeFalse();
        builder.ForeignKeys.Should().BeTrue();

        SqliteDbInformation.WithConcurrencySettings(null).Should().BeNull();
    }
#else
    [Test]
    [Description("A busy timeout is added, so parallel requests wait for a lock instead of failing with 'database is locked'")]
    public void Busy_Timeout_Is_Added()
    {
        var builder = new SQLiteConnectionStringBuilder(
            SqliteDbInformation.WithConcurrencySettings("Data Source=yafnet.db;Version=3;"));

        builder.DataSource.Should().Be("yafnet.db");
        builder.BusyTimeout.Should().Be(5000);
        builder.Pooling.Should().BeTrue("pooled connections keep the WAL index open");
        builder.ContainsKey("journal mode").Should().BeFalse("the journal mode is set once, not by every connection");
        builder.SyncMode.Should().Be(SynchronizationModes.Normal, "with WAL a commit is not synced to the disk");
    }

    [Test]
    [Description("Settings of the admin in the connection string are kept")]
    public void Own_Settings_Are_Kept()
    {
        var builder = new SQLiteConnectionStringBuilder(
            SqliteDbInformation.WithConcurrencySettings("Data Source=yafnet.db;BusyTimeout=100;Pooling=False"));

        builder.BusyTimeout.Should().Be(100);
        builder.Pooling.Should().BeFalse();

        new SQLiteConnectionStringBuilder(SqliteDbInformation.WithConcurrencySettings("Data Source=yafnet.db;Journal Mode=Delete"))
            .ContainsKey("synchronous").Should().BeFalse("NORMAL is only safe with WAL, the default of SQLite stays");

        SqliteDbInformation.WithConcurrencySettings(null).Should().BeNull();
    }
#endif

    [Test]
    [Description("The database file is switched to the WAL journal mode, unless the connection string sets a journal mode")]
    public void Wal_Journal_Mode_Is_Set_Once()
    {
        var file = Path.Combine(Path.GetTempPath(), $"yaf-wal-{Guid.NewGuid():N}.db");

        try
        {
            var connectionString = $"Data Source={file};Pooling=False";

            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();

                SqliteDbInformation.EnableWalJournalMode(connection, connectionString).Should().BeTrue();
            }

            // the mode is stored in the file, a new connection has it without any setting
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();

                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA journal_mode;";
                command.ExecuteScalar().Should().Be("wal");

                SqliteDbInformation.EnableWalJournalMode(connection, $"{connectionString};Journal Mode=Delete")
                    .Should().BeFalse("the admin set an own journal mode");
            }
        }
        finally
        {
            SQLiteConnection.ClearAllPools();

            foreach (var name in new[] { file, $"{file}-wal", $"{file}-shm" })
            {
                if (File.Exists(name))
                {
                    File.Delete(name);
                }
            }
        }
    }

    [Test]
    [Description("The provider init (first use of the database) switches the database file to WAL")]
    public void Provider_Init_Sets_Wal_Test()
    {
        var file = Path.Combine(Path.GetTempPath(), $"yaf-wal-init-{Guid.NewGuid():N}.db");

        try
        {
            var connectionString = $"Data Source={file};Version=3;";

            var dbAccess = new SqliteDbAccess(_ => SQLiteFactory.Instance);
            dbAccess.Information.ConnectionString = () => SqliteDbInformation.WithConcurrencySettings(connectionString);

            new SetSqliteJournalModeEvent().Handle(
                new YAF.Core.Events.InitDatabaseProviderEvent(SqliteDbAccess.ProviderTypeName, dbAccess));

            using var connection = new SQLiteConnection(SqliteDbInformation.WithConcurrencySettings(connectionString));
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode;";
            command.ExecuteScalar().Should().Be("wal");
        }
        finally
        {
            SQLiteConnection.ClearAllPools();

            foreach (var name in new[] { file, $"{file}-wal", $"{file}-shm" })
            {
                if (File.Exists(name))
                {
                    File.Delete(name);
                }
            }
        }
    }

    [Test]
    [Description("The connections of the forum (synchronous and asynchronous) don't sync every commit to the disk (synchronous NORMAL, with WAL a write took about 2.5 ms); a setting of the connection string is kept")]
    public async Task Synchronous_Is_Normal_Test()
    {
        var file = Path.Combine(Path.GetTempPath(), $"yaf-sync-{Guid.NewGuid():N}.db");

        try
        {
            var connectionString = $"Data Source={file};Version=3;";

            var dbAccess = new SqliteDbAccess(_ => SQLiteFactory.Instance);
            dbAccess.Information.ConnectionString = () => SqliteDbInformation.WithConcurrencySettings(connectionString);

            new SetSqliteJournalModeEvent().Handle(
                new YAF.Core.Events.InitDatabaseProviderEvent(SqliteDbAccess.ProviderTypeName, dbAccess));

            static long Synchronous(System.Data.IDbConnection connection)
            {
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA synchronous;";
                return Convert.ToInt64(command.ExecuteScalar());
            }

            // the synchronous method is tested next to the asynchronous one
            static long SynchronousOfOpenedConnection(SqliteDbAccess access)
            {
                using var connection = access.CreateConnectionOpen();
                return Synchronous(connection);
            }

            // the migrations open their connections with the database
            static long SynchronousOfMigration(SqliteDbAccess access)
            {
                using var connection = access.Database.Open();
                return Synchronous(connection);
            }

            SynchronousOfOpenedConnection(dbAccess).Should().Be(1, "NORMAL");

            using (var connection = await dbAccess.CreateConnectionOpenAsync())
            {
                Synchronous(connection).Should().Be(1, "NORMAL");
            }

            SynchronousOfMigration(dbAccess).Should().Be(1, "NORMAL");

#if !MICROSOFT_DATA_SQLITE
            dbAccess.Information.ConnectionString =
                () => SqliteDbInformation.WithConcurrencySettings($"{connectionString}Synchronous=Full;");

            SynchronousOfOpenedConnection(dbAccess).Should().Be(2, "the admin set FULL");
#endif
        }
        finally
        {
            SQLiteConnection.ClearAllPools();

            foreach (var name in new[] { file, $"{file}-wal", $"{file}-shm" })
            {
                if (File.Exists(name))
                {
                    File.Delete(name);
                }
            }
        }
    }

    [Test]
    [Description("An operation that fails with 'database is locked' (SQLITE_BUSY) is tried again")]
    public async Task Busy_Operation_Is_Retried()
    {
        var dbAccess = CreateDbAccess();
        var calls = 0;

        var result = await dbAccess.ExecuteAsync(
                         _ =>
                             {
                                 calls++;

                                 return calls == 1
                                            ? throw SqliteTestProvider.Busy()
                                            : Task.FromResult(42);
                             });

        result.Should().Be(42);
        calls.Should().Be(2);

        calls = 0;
        dbAccess.Execute(
                _ =>
                    {
                        calls++;

                        return calls == 1 ? throw SqliteTestProvider.Busy() : 1;
                    })
            .Should().Be(1);
        calls.Should().Be(2);
    }

    [Test]
    [Description("A lasting lock and other errors are not retried forever")]
    public async Task Retry_Ends_Test()
    {
        var dbAccess = CreateDbAccess();
        var calls = 0;

        await FluentActions.Awaiting(
                () => dbAccess.ExecuteAsync<int>(
                    _ =>
                        {
                            calls++;
                            throw SqliteTestProvider.Busy();
                        }))
            .Should().ThrowAsync<SQLiteException>();

        calls.Should().Be(4, "the first try and three retries");

        calls = 0;

        await FluentActions.Awaiting(
                () => dbAccess.ExecuteAsync<int>(
                    _ =>
                        {
                            calls++;
                            throw SqliteTestProvider.ConstraintFailed();
                        }))
            .Should().ThrowAsync<SQLiteException>();

        calls.Should().Be(1, "only a locked database is tried again");
    }

    private static SqliteDbAccess CreateDbAccess()
    {
        var dbAccess = new SqliteDbAccess(_ => SQLiteFactory.Instance);

        dbAccess.Information.ConnectionString = () => SqliteTestProvider.InMemoryConnectionString($"yaf_retry_{Guid.NewGuid():N}");

        return dbAccess;
    }
}
