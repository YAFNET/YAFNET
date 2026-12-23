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

using System;
using System.Linq;

using SlimRow;
using SlimRow.Migrations;

using YAF.Core.Migrations;
using YAF.Tests.TestInfrastructure;

/// <summary>
/// The descriptions of the migrations, the migrator saves them in the migration table.
/// </summary>
[TestFixture]
public class MigrationDescriptionTests
{
    [Test]
    [Description("The description of each migration fits into the Description column of the migration table (TEXT on MySQL since MigrationLogTable.Prepare widens it, a sanity limit)")]
    public void Descriptions_Fit_Into_The_Migration_Table_Test()
    {
        var migrations = typeof(Migration1008).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(MigrationBase)) && !type.IsAbstract)
            .ToList();

        migrations.Should().NotBeEmpty();

        migrations.Where(type => GetDescription(type)?.Length > 4000)
            .Select(type => $"{type.Name} ({GetDescription(type)!.Length})")
            .Should().BeEmpty("the descriptions are a short summary of the migration");
    }

    [Test]
    [Description("Prepare creates the migration table, a long description can be stored (the column is only widened on MySQL)")]
    public void Prepare_Creates_The_Migration_Table_Test()
    {
        using var board = new TestBoardContext(useDatabase: true);
        using var db = board.Database.Open();

        db.DropTable<MigrationRecord>();

        MigrationLogTable.Prepare(db).Should().BeFalse("SQLite has no length limit");
        MigrationLogTable.Prepare(db).Should().BeFalse("a second call changes nothing");

        db.TableExists<MigrationRecord>().Should().BeTrue();

        var description = new string('x', 1000);

        db.Insert(new MigrationRecord { Name = "Long", Description = description, CreatedDate = DateTime.UtcNow });

        db.Single<MigrationRecord>(m => m.Name == "Long").Description.Should().Be(description);
    }

    private static string GetDescription(Type type)
    {
        return ((SlimRow.Attributes.DescriptionAttribute)Attribute.GetCustomAttribute(type, typeof(SlimRow.Attributes.DescriptionAttribute)))?.Text;
    }
}
