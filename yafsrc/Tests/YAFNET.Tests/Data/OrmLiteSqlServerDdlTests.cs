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
