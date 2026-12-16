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


namespace YAF.Tests.Data;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// The tables of SQLite: CREATE TABLE has the rules of SQLite for its columns.
/// </summary>
[TestFixture]
public class OrmLiteSqliteCreateTableTests
{
    [Test]
    [Description("A row of a table with a RowVersion is inserted (the column had no default, NOT NULL failed) and its RowVersion is incremented by an update")]
    public void Insert_Of_Row_With_Row_Version_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<SqliteVersionedRow>();

        connection.Insert(new SqliteVersionedRow { Id = 1, Name = "a" });

        var row = connection.SingleById<SqliteVersionedRow>(1);
        row.RowVersion.Should().Be(1);

        row.Name = "b";
        connection.Update(row);
        connection.SingleById<SqliteVersionedRow>(1).RowVersion.Should().Be(2);
    }

    [Test]
    [Description("A long [AutoIncrement] primary key is INTEGER (BIGINT PRIMARY KEY AUTOINCREMENT was an error of CREATE TABLE)")]
    public void Long_Auto_Increment_Primary_Key_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<SqliteLongRow>();

        connection.Insert(new SqliteLongRow { Name = "a" }, selectIdentity: true).Should().Be(1);
        connection.Insert(new SqliteLongRow { Name = "b" }, selectIdentity: true).Should().Be(2);
    }

    [Test]
    [Description("ColumnDataType() of a table with a [Schema] is the type of the column (an AND TABLE_SCHEMA after the end of the statement was an error, SQLite has the schema in the table name)")]
    public void Column_Data_Type_Of_Table_With_Schema_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<SqliteSchemaRow>();

        connection.ColumnDataType<SqliteSchemaRow>(x => x.Name).Should().Be("NVARCHAR(20)");
    }

    [Schema("forum")]
    public class SqliteSchemaRow
    {
        public int Id { get; set; }

        [StringLength(20)]
        public string Name { get; set; }
    }

    public class SqliteVersionedRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public string Name { get; set; }

        public ulong RowVersion { get; set; }
    }

    public class SqliteLongRow
    {
        [AutoIncrement]
        public long Id { get; set; }

        public string Name { get; set; }
    }
}
