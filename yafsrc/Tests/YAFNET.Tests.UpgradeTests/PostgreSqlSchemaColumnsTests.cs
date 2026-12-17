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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.UpgradeTests;

using System.Data;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;
using ServiceStack.OrmLite.PostgreSQL;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// The columns of a PostgreSQL table, as the schema diff of the migrations reads them (in the PostgreSQL container).
/// </summary>
[TestFixture]
public class PostgreSqlSchemaColumnsTests
{
    [Test]
    [Description("The columns are the ones Npgsql reads with KeyInfo, and they are read in the transaction of a migration that has altered the table (Npgsql's KeyInfo waited for its locks on a second connection until the command timed out)")]
    public async Task Columns_In_A_Migration_Transaction_Test()
    {
        await using var database = await TestDatabase.CreateEmptyAsync(DatabaseType.PostgreSQL, "yaf_schema_columns");

        var factory = new OrmLiteConnectionFactory($"{database.ConnectionString};Command Timeout=10", PostgreSqlDialect.Provider);
        using var db = factory.OpenDbConnection();

        db.DropAndCreateTable<SchemaColumnsRow>();

        var dialect = db.GetDialectProvider();
        var table = dialect.GetQuotedTableName(ModelDefinition<SchemaColumnsRow>.Definition);

        // the columns Npgsql reads with KeyInfo, outside of a transaction
        var expected = db.GetTableColumns($"SELECT * FROM {table} WHERE 1=0");
        var columns = dialect.GetSchemaColumns(db, table);

        columns.Select(Describe).Should().Equal(expected.Select(Describe));
        columns.Single(c => c.ColumnName == "id").IsKey.Should().BeTrue();
        columns.Single(c => c.ColumnName == "name").AllowDBNull.Should().BeFalse();
        columns.Single(c => c.ColumnName == "note").AllowDBNull.Should().BeTrue();

        using (var transaction = db.OpenTransaction())
        {
            db.ExecuteSql($"ALTER TABLE {table} DROP COLUMN note");

            var watch = System.Diagnostics.Stopwatch.StartNew();

            dialect.GetSchemaColumns(db, table).Select(c => c.ColumnName).Should().NotContain("note");

            var diff = db.GetSchemaDiff<SchemaColumnsRow>();
            diff.Changes.Should().ContainSingle(c => c.Type == SchemaChangeType.AddColumn && c.Name == "note");

            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));

            transaction.Rollback();
        }

        db.GetSchemaDiff<SchemaColumnsRow>().Changes.Should().BeEmpty();
    }

    private static string Describe(ColumnSchema column) =>
        $"{column.ColumnName} {column.DataTypeName} {column.ColumnSize} {column.NumericPrecision} {column.NumericScale} "
        + $"{column.DataType} null={column.AllowDBNull} key={column.IsKey}";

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
        [DecimalLength(10, 2)]
        public decimal Amount { get; set; }

        [Alias("created")]
        public DateTime? Created { get; set; }

        [Alias("active")]
        public bool Active { get; set; }
    }
}
