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

using System.Threading.Tasks;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// The anonymous params of the SQL text queries.
/// </summary>
[TestFixture]
public class OrmLiteSqlParamsTests
{
    [Test]
    [Description("The anonymous params of SqlColumnAsync() and the other queries with a dictionary of params are converted like the params of SqlColumn() (an enum, stored as its name, was sent as its number, Microsoft.Data.Sqlite found no row)")]
    public async Task Sql_Column_Async_Params_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<ParamsRow>();
        connection.Insert(new ParamsRow { Id = 1, Color = ParamsColor.Green });

        var table = connection.GetDialectProvider().GetQuotedTableName(typeof(ParamsRow).GetModelMetadata());
        var sql = $"SELECT Id FROM {table} WHERE Color = @color";

        connection.SqlColumn<int>(sql, new { color = ParamsColor.Green }).Should().Equal(1);
        (await connection.SqlColumnAsync<int>(sql, new { color = ParamsColor.Green })).Should().Equal(1);
    }

    [Test]
    [Description("DBNull.Value in a dictionary of params is NULL, not converted by a converter")]
    public void DbNull_In_Dictionary_Params_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<ParamsRow>();
        connection.Insert(new ParamsRow { Id = 1, Color = ParamsColor.Green, Note = "note" });

        var table = connection.GetDialectProvider().GetQuotedTableName(typeof(ParamsRow).GetModelMetadata());

        connection.ExecuteSql($"UPDATE {table} SET Note = @note WHERE Id = 1", new Dictionary<string, object> { { "note", DBNull.Value } });

        connection.SingleById<ParamsRow>(1).Note.Should().BeNull();
    }

    public enum ParamsColor
    {
        Red,

        Green
    }

    public class ParamsRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public ParamsColor Color { get; set; }

        public string Note { get; set; }
    }
}
