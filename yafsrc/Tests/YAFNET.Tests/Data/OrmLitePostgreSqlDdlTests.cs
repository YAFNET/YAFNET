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
