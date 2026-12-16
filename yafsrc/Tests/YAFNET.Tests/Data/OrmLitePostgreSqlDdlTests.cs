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
using ServiceStack.OrmLite.PostgreSQL;

/// <summary>
/// The tables of PostgreSQL.
/// </summary>
[TestFixture]
public class OrmLitePostgreSqlDdlTests
{
    [Test]
    [Description("A bool default of true or 1 is TRUE (a default of \"true\" was FALSE), of false or 0 FALSE")]
    public void Bool_Default_Test()
    {
        var sql = PostgreSqlDialect.Provider.ToCreateTableStatement(typeof(BoolDefaultRow));

        sql.Should().Contain("\"one\" BOOLEAN NOT NULL DEFAULT (TRUE)")
            .And.Contain("\"text_true\" BOOLEAN NOT NULL DEFAULT (TRUE)")
            .And.Contain("\"zero\" BOOLEAN NOT NULL DEFAULT (FALSE)")
            .And.Contain("\"text_false\" BOOLEAN NOT NULL DEFAULT (FALSE)");
    }

    [Test]
    [Description("AlterColumn() has the type of the column in TYPE (its DEFAULT (5) or serial PRIMARY KEY was in it, an error) and a primary key stays NOT NULL")]
    public void Alter_Column_Test()
    {
        var dialect = PostgreSqlDialect.Provider;
        var modelDef = typeof(PostgreSqlAlterRow).GetModelMetadata();

        dialect.ToAlterColumnStatement(new TableRef(modelDef), modelDef.GetFieldDefinition("Count")).Replace("\n", " ")
            .Should().Contain("ALTER COLUMN \"count\" TYPE INTEGER,").And.Contain("ALTER COLUMN \"count\" SET NOT NULL");
        dialect.ToAlterColumnStatement(new TableRef(modelDef), modelDef.GetFieldDefinition("Id")).Replace("\n", " ")
            .Should().Contain("ALTER COLUMN \"id\" TYPE INTEGER,").And.Contain("ALTER COLUMN \"id\" SET NOT NULL");
    }

    [Test]
    [Description("ChangeColumnName() renames the column in a statement of its own (RENAME combined with ALTER COLUMN TYPE was a syntax error)")]
    public void Change_Column_Name_Test()
    {
        var modelDef = typeof(PostgreSqlAlterRow).GetModelMetadata();

        PostgreSqlDialect.Provider.ToChangeColumnNameStatement(new TableRef(modelDef), modelDef.GetFieldDefinition("Count"), "old_count")
            .Should().Be("ALTER TABLE \"postgre_sql_alter_row\" ALTER COLUMN \"old_count\" TYPE INTEGER; "
                         + "ALTER TABLE \"postgre_sql_alter_row\" RENAME COLUMN \"old_count\" TO \"count\";");
    }

    public class PostgreSqlAlterRow
    {
        [AutoIncrement]
        public int Id { get; set; }

        [Default(5)]
        public int Count { get; set; }
    }

    public class BoolDefaultRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        [Default(typeof(bool), "1")]
        public bool One { get; set; }

        [Default(typeof(bool), "true")]
        public bool TextTrue { get; set; }

        [Default(typeof(bool), "0")]
        public bool Zero { get; set; }

        [Default(typeof(bool), "false")]
        public bool TextFalse { get; set; }
    }
}
