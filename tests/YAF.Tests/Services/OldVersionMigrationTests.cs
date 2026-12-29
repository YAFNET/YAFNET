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

namespace YAF.Tests.Services;

using YAF.Core.Migrations;
using YAF.Orm;
using YAF.Orm.Migrations;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The migrations of a SQLite database of the versions 3.0.0 - 3.2.2.
/// </summary>
[TestFixture]
[NonParallelizable]
public class OldVersionMigrationTests
{
    [Test]
    [Description("Before version 81 the flag 32 was the daylight saving time of the user, it is removed from all users")]
    public void Migration81_Removes_Daylight_Saving_Flag_Test()
    {
        using var board = new TestBoardContext(useDatabase: true);

        var approved = board.Database.AddUser("DaylightSaving", u => u.Flags = 2 | 32 | 64);
        var waiting = board.Database.AddUser("Waiting", u => u.Flags = 32);

        new Migration81().MigrateDatabase(board.Resolve<IDbAccess>());

        using var db = board.Database.Open();

        db.Single<User>(u => u.ID == approved).Flags.Should().Be(2 | 64);
        db.Single<User>(u => u.ID == waiting).Flags.Should().Be(0);
    }

    [Test]
    [Description("Approved users with the old flag are enabled, the really disabled users (not approved) stay disabled")]
    public void Migration97_Enables_Users_With_Daylight_Saving_Flag_Test()
    {
        using var board = new TestBoardContext(useDatabase: true);

        var daylightSaving = board.Database.AddUser("DaylightSaving", u => u.Flags = 2 | 16 | 32);
        var disabled = board.Database.AddUser("Disabled", u => u.Flags = 32 | 64);

        new Migrator(board.Resolve<IDbAccess>().Database, typeof(Migration97)).Run(throwIfError: true);

        using var db = board.Database.Open();

        db.Single<User>(u => u.ID == daylightSaving).Flags.Should().Be(2 | 16, "the other flags are kept");
        db.Single<User>(u => u.ID == disabled).Flags.Should().Be(32 | 64);
    }

    [Test]
    [Description("The table of the topic tags gets its key, a tag that is there twice for a topic is kept once")]
    public void Migration84_Rebuilds_Topic_Tags_Test()
    {
        using var board = new TestBoardContext(useDatabase: true);

        using var db = board.Database.Open();

        var table = db.GetDialect().QuoteTable<TopicTag>();

        db.Execute($"DROP TABLE {table}");
        db.Execute($"CREATE TABLE {table} (TagID INTEGER NOT NULL, TopicID INTEGER NOT NULL)");
        db.Execute($"CREATE INDEX idx_topictag_topicid ON {table} (TopicID)");
        db.Execute("PRAGMA foreign_keys = OFF");
        db.Execute($"INSERT INTO {table} (TagID, TopicID) VALUES (1, 1), (1, 1), (2, 1)");

        new Migration84().MigrateDatabase(board.Resolve<IDbAccess>());

        db.Select<TopicTag>().Select(t => $"{t.TagID} {t.TopicID}").Should().BeEquivalentTo("1 1", "2 1");

        var insertAgain = () => db.Execute($"INSERT INTO {table} (TagID, TopicID) VALUES (1, 1)");

        insertAgain.Should().Throw<Exception>("the table has a primary key");
    }

    [Test]
    [Description("SQLite can not change the type of a column, the old text columns stay")]
    public void Migration86_Keeps_Text_Columns_Of_Sqlite_Test()
    {
        using var board = new TestBoardContext(useDatabase: true);

        using var db = board.Database.Open();

        var table = db.GetDialect().QuoteTable<Medal>();

        db.Execute($"DROP TABLE {table}");
        db.Execute($"CREATE TABLE {table} (MedalID INTEGER PRIMARY KEY, Description VARCHAR(1000000) NULL)");
        db.Execute($"INSERT INTO {table} (Description) VALUES ('old text')");

        new Migration86().MigrateDatabase(board.Resolve<IDbAccess>());

        db.Scalar<string>($"SELECT Description FROM {table}").Should().Be("old text");
    }

    [Test]
    [Description("The old column is removed, also without a default constraint (only SQL Server has one)")]
    public void Migration92_Removes_Dark_Mode_Test()
    {
        using var board = new TestBoardContext(useDatabase: true);

        using var db = board.Database.Open();

        db.Execute($"ALTER TABLE {db.GetDialect().QuoteTable<User>()} ADD DarkMode INTEGER NOT NULL DEFAULT 0");

        new Migrator(board.Resolve<IDbAccess>().Database, typeof(Migration92)).Run(throwIfError: true);

        db.ColumnExists<User>("DarkMode").Should().BeFalse();
    }
}
