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

using ServiceStack.OrmLite;
using ServiceStack.OrmLite.PostgreSQL;
using ServiceStack.OrmLite.SqlServer;

/// <summary>
/// MergeParamsIntoSql() of OrmLite: the values of the params are written into the SQL text (sub queries).
/// </summary>
[TestFixture]
public class OrmLiteMergeParamsTests
{
    [Test]
    [Description("Every param is replaced by its value, @1 is not replaced in @10")]
    public void Replaces_The_Params_Test()
    {
        Merge(SqlServerDialect.Provider, "SELECT 1 WHERE (a = @1) AND b IN (@0,@10) AND c = @1\nAND d = @2", ("@0", 5), ("@1", 7), ("@10", 9), ("@2", null))
            .Should().Be("SELECT 1 WHERE (a = 7) AND b IN (5,9) AND c = 7\nAND d = null");
    }

    [Test]
    [Description("PostgreSQL: the params start with a colon, a cast (::) stays")]
    public void PostgreSql_Params_Test()
    {
        Merge(PostgreSqlDialect.Provider, "SELECT a::text WHERE b = :0 AND c = :1", (":0", 5), (":1", 7))
            .Should().Be("SELECT a::text WHERE b = 5 AND c = 7");
    }

    [Test]
    [Description("The name of a param in a text value is text, it was replaced by the value of that param (the quotes of it ended the text)")]
    public void Param_Name_In_A_Value_Test()
    {
        var provider = SqlServerDialect.Provider;

        Merge(provider, "a = @0 AND b = @1", ("@0", "x @1 y"), ("@1", "z"))
            .Should().Be($"a = {provider.GetQuotedValue("x @1 y")} AND b = {provider.GetQuotedValue("z")}");
    }

    [Test]
    [Description("The name of a param in a text of the SQL (e.g. of a merged sub query) is not replaced")]
    public void Param_Name_In_A_Literal_Test()
    {
        Merge(SqlServerDialect.Provider, "a = 'it''s @0 ' AND b = @0", ("@0", 5))
            .Should().Be("a = 'it''s @0 ' AND b = 5");
    }

    [Test]
    [Description("A $ in a value stays as it is")]
    public void Dollar_In_A_Value_Test()
    {
        var provider = SqlServerDialect.Provider;

        Merge(provider, "a = @0", ("@0", "$1 $$ $&")).Should().Be($"a = {provider.GetQuotedValue("$1 $$ $&")}");
    }

    private static string Merge(IOrmLiteDialectProvider provider, string sql, params (string Name, object Value)[] values)
    {
        var dbParams = values.Select(x =>
        {
            var dbParam = provider.CreateParam();
            dbParam.ParameterName = x.Name;
            dbParam.Value = x.Value;
            return dbParam;
        }).ToArray();

        return provider.MergeParamsIntoSql(sql, dbParams);
    }
}
