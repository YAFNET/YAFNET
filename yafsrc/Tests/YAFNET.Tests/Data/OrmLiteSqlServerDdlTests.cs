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

using System.Linq;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;
using ServiceStack.OrmLite.SqlServer;

/// <summary>
/// The schema changes of SQL Server.
/// </summary>
[TestFixture]
public class OrmLiteSqlServerDdlTests
{
    [Test]
    [Description("DropConstraint() finds the constraint in the schema of the table (the database owner of YAF), not in the default schema of the user")]
    public void Drop_Constraint_Of_Table_In_Schema_Test()
    {
        var dialect = SqlServer2012Dialect.Provider;

        var sql = dialect.GetDropConstraint(typeof(SchemaRow).GetModelMetadata(), "DF_SchemaRow_Name");

        sql.Should().Contain("OBJECT_ID(N'forum.DF_SchemaRow_Name')").And.Contain("= 1 BEGIN")
            .And.Contain($"ALTER TABLE {dialect.GetQuotedTableName(typeof(SchemaRow).GetModelMetadata())} DROP constraint DF_SchemaRow_Name");
    }

    [Test]
    [Description("DropIndex() drops the constraint of a primary key or unique constraint and an index with DROP INDEX (ALTER TABLE DROP CONSTRAINT failed for an index: 'is not a constraint')")]
    public void Drop_Index_Or_Constraint_Test()
    {
        var dialect = SqlServer2012Dialect.Provider;
        var modelDef = typeof(SchemaRow).GetModelMetadata();
        var table = dialect.GetQuotedTableName(modelDef);

        var sql = dialect.GetDropIndexConstraint(modelDef, "IX_SchemaRow_Name");

        sql.Should().StartWith("IF EXISTS (SELECT top 1 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[forum].[SchemaRow]') and name = N'IX_SchemaRow_Name' and (is_primary_key = 1 or is_unique_constraint = 1))")
            .And.Contain($"ALTER TABLE {table} DROP constraint IX_SchemaRow_Name END ELSE IF EXISTS (SELECT top 1 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'[forum].[SchemaRow]') and name = N'IX_SchemaRow_Name')")
            .And.EndWith($"DROP INDEX [IX_SchemaRow_Name] ON {table} END");
    }

    [Test]
    [Description("AlterColumn() has the type, collation and NULL of the column only (DEFAULT (5) or PRIMARY KEY IDENTITY was a syntax error of ALTER COLUMN)")]
    public void Alter_Column_Test()
    {
        var dialect = SqlServer2012Dialect.Provider;
        var modelDef = typeof(AlterRow).GetModelMetadata();

        dialect.ToAlterColumnStatement(new TableRef(modelDef), modelDef.GetFieldDefinition(nameof(AlterRow.Count)))
            .Should().EndWith("ALTER COLUMN \"Count\" INTEGER NOT NULL;");
        dialect.ToAlterColumnStatement(new TableRef(modelDef), modelDef.GetFieldDefinition(nameof(AlterRow.Id)))
            .Should().EndWith("ALTER COLUMN \"Id\" INTEGER NOT NULL;");
        dialect.ToAlterColumnStatement(new TableRef(modelDef), modelDef.GetFieldDefinition(nameof(AlterRow.Name)))
            .Should().EndWith("ALTER COLUMN \"Name\" VARCHAR(20) NULL;");
    }

    [Test]
    [Description("An IN list of more integers than SQL Server allows params (2100) has the numbers in the SQL; as params in chunks of 1000 it had too many params")]
    public void Large_In_List_Of_Integers_Test()
    {
        var ids = Enumerable.Range(1, 3000).ToList();
        var names = Enumerable.Range(1, 1500).Select(i => "n" + i).ToList();

        var q = SqlServer2012Dialect.Provider.SqlExpression<AlterRow>().Where(x => ids.Contains(x.Id));
        q.Params.Count.Should().Be(0);
        q.WhereExpression.Should().Contain("IN (1,2,3,").And.Contain(",2999,3000)");

        SqlServer2012Dialect.Provider.SqlExpression<AlterRow>().Where(x => Sql.In(x.Id, ids)).Params.Count.Should().Be(0);
        SqlServer2012Dialect.Provider.SqlExpression<AlterRow>().Where(x => ids.Take(10).Contains(x.Id)).Params.Count.Should().Be(10);
        SqlServer2012Dialect.Provider.SqlExpression<AlterRow>().Where(x => names.Contains(x.Name)).Params.Count.Should().Be(1500);
    }

    [Test]
    [Description("CREATE TABLE has the [Sequence] of a key (it was IDENTITY) and the name of a default constraint (it was left out)")]
    public void Create_Table_With_Sequence_And_Named_Default_Test()
    {
        var sql = SqlServer2012Dialect.Provider.ToCreateTableStatement(typeof(SequenceRow));

        sql.Should().Contain("DEFAULT NEXT VALUE FOR").And.NotContain("IDENTITY");
        sql.Should().Contain("CONSTRAINT \"DF_SequenceRow_Count\" DEFAULT (5)");
    }

    public class SequenceRow
    {
        [AutoIncrement]
        [Sequence("SequenceRowSeq")]
        public long Id { get; set; }

        [Default(5, WithConstraint = "DF_SequenceRow_Count")]
        public int Count { get; set; }
    }

    public class AlterRow
    {
        [AutoIncrement]
        public int Id { get; set; }

        [Default(5)]
        public int Count { get; set; }

        [StringLength(20)]
        public string Name { get; set; }
    }

    [Schema("forum")]
    public class SchemaRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
