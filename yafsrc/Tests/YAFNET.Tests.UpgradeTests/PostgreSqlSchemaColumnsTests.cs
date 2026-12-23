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

namespace YAF.Tests.UpgradeTests;

using SlimRow;
using SlimRow.Attributes;
using SlimRow.PostgreSQL;
using SlimRow.Schemas;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// The columns of a PostgreSQL table, as the schema diff of the migrations reads them (in the PostgreSQL container).
/// </summary>
[TestFixture]
public class PostgreSqlSchemaColumnsTests
{
    [Test]
    [NUnit.Framework.Description("The columns are read in the transaction of a migration that has altered the table (a second connection waited for its locks until the command timed out)")]
    public async Task Columns_In_A_Migration_Transaction_Test()
    {
        await using var database = await TestDatabase.CreateEmptyAsync(DatabaseType.PostgreSQL, "yaf_schema_columns");

        await using var db = await new Database(new PostgreSqlDialect(), $"{database.ConnectionString};Command Timeout=10").OpenAsync();

        await db.DropTableAsync<SchemaColumnsRow>();
        await db.CreateTableAsync<SchemaColumnsRow>();

        (await db.GetSchemaDiffAsync<SchemaColumnsRow>()).Should().BeEmpty();

        var table = db.GetDialect().QuoteTable<SchemaColumnsRow>();

        await using (var transaction = db.BeginTransaction())
        {
            await db.ExecuteAsync($"ALTER TABLE {table} DROP COLUMN note");

            var watch = System.Diagnostics.Stopwatch.StartNew();

            (await db.ColumnExistsAsync<SchemaColumnsRow>(x => x.Note)).Should().BeFalse();
            (await db.ColumnExistsAsync<SchemaColumnsRow>(x => x.Name)).Should().BeTrue();

            var diff = await db.GetSchemaDiffAsync<SchemaColumnsRow>();
            diff.Should().ContainSingle(c => c.Type == SchemaChangeType.AddColumn && c.Name == "note");

            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));

            await transaction.RollbackAsync();
        }

        (await db.GetSchemaDiffAsync<SchemaColumnsRow>()).Should().BeEmpty();
    }

    [Alias("schema_columns_row")]
    public class SchemaColumnsRow
    {
        [PrimaryKey]
        [AutoIncrement]
        [Alias("id")]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Alias("name")]
        public string Name { get; set; }

        [Alias("note")]
        public string Note { get; set; }

        [Alias("amount")]
        public decimal Amount { get; set; }

        [Alias("created")]
        public DateTime? Created { get; set; }

        [Alias("active")]
        public bool Active { get; set; }
    }
}
