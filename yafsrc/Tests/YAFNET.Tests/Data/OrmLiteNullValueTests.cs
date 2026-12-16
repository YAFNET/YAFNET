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

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// A NULL read into a value type is its default, as Column() does.
/// </summary>
[TestFixture]
public class OrmLiteNullValueTests
{
    [Test]
    [Description("A NULL read as an int by Column, ColumnDistinct, ColumnLazy, Lookup, Dictionary, KeyValuePairs and their async methods is 0 (it threw a NullReferenceException)")]
    public async Task Null_Is_The_Default_Of_A_Value_Type_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<NullValueRow>();
        connection.Insert(new NullValueRow { Id = 1, Number = 5 });
        connection.Insert(new NullValueRow { Id = 2, Number = null });

        var table = connection.GetDialectProvider().GetQuotedTableName(typeof(NullValueRow).GetModelMetadata());
        var sql = $"SELECT Id, Number FROM {table} ORDER BY Id";
        var numberSql = $"SELECT Number FROM {table} ORDER BY Id";

        connection.Column<int>(numberSql).Should().Equal(5, 0);
        connection.ColumnDistinct<int>(numberSql).Should().BeEquivalentTo([5, 0]);
        connection.ColumnLazy<int>(numberSql).ToList().Should().Equal(5, 0);
        connection.Lookup<int, int>(sql)[2].Should().Equal(0);
        connection.Dictionary<int, int>(sql)[2].Should().Be(0);
        connection.KeyValuePairs<int, int>(sql).Should().Equal(new KeyValuePair<int, int>(1, 5), new KeyValuePair<int, int>(2, 0));
        connection.SqlList<int>(numberSql).Should().Equal(5, 0);

        (await connection.ColumnAsync<int>(numberSql)).Should().Equal(5, 0);
        (await connection.ColumnDistinctAsync<int>(numberSql)).Should().BeEquivalentTo([5, 0]);
        (await connection.LookupAsync<int, int>(sql))[2].Should().Equal(0);
        (await connection.DictionaryAsync<int, int>(sql))[2].Should().Be(0);
        (await connection.KeyValuePairsAsync<int, int>(sql)).Should().Equal(new KeyValuePair<int, int>(1, 5), new KeyValuePair<int, int>(2, 0));
        (await connection.SqlListAsync<int>(numberSql)).Should().Equal(5, 0);
        (await connection.SelectAsync<int>(numberSql)).Should().Equal(5, 0);
    }

    [Test]
    [Description("The id or count of a statement is a long for NULL and every integer type (NULL, short, uint or a numeric text threw)")]
    public void To_Long_Test()
    {
        var toLong = typeof(OrmLiteReadCommandExtensions).GetMethod("ToLong", BindingFlags.NonPublic | BindingFlags.Static, [typeof(object)]);

        long ToLong(object value) => (long)toLong!.Invoke(null, [value])!;

        ToLong(null).Should().Be(0);
        ToLong(System.DBNull.Value).Should().Be(0);
        ToLong(5).Should().Be(5);
        ToLong(5L).Should().Be(5);
        ToLong((short)5).Should().Be(5);
        ToLong(5u).Should().Be(5);
        ToLong(5UL).Should().Be(5);
        ToLong(5m).Should().Be(5);
        ToLong("5").Should().Be(5);
    }

    [Alias("NullValueRow")]
    public class NullValueRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public int? Number { get; set; }
    }
}
