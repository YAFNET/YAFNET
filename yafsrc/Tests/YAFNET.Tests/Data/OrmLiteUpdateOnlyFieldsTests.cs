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

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// UpdateOnlyFields() with the values of a dictionary, whose primary key finds the row.
/// </summary>
[TestFixture]
[NonParallelizable]
public class OrmLiteUpdateOnlyFieldsTests
{
    [Test]
    [Description("The primary key of the dictionary in another case (id) finds the row and isn't updated too, a dictionary without it throws (the exception was the value of the key)")]
    public void Primary_Key_Of_The_Dictionary_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<FieldsRow>();
        connection.Insert(new FieldsRow { Id = 1, Name = "a" });
        connection.Insert(new FieldsRow { Id = 2, Name = "b" });

        string sql = null;
        var filter = OrmLiteConfig.BeforeExecFilter;
        try
        {
            // the filter is global, other tests run at the same time
            OrmLiteConfig.BeforeExecFilter = cmd =>
            {
                if (cmd.CommandText.Contains("UPDATE") && cmd.CommandText.Contains("FieldsRow"))
                {
                    sql = cmd.CommandText;
                }
            };
            connection.UpdateOnlyFields<FieldsRow>(new Dictionary<string, object> { ["id"] = 1, ["Name"] = "c" }).Should().Be(1);
        }
        finally
        {
            OrmLiteConfig.BeforeExecFilter = filter;
        }

        connection.SingleById<FieldsRow>(1).Name.Should().Be("c");
        connection.SingleById<FieldsRow>(2).Name.Should().Be("b");
        Regex.Matches(sql, "\"Id\"").Count.Should().Be(1, "the key is only in the WHERE: " + sql);

        connection.Invoking(c => c.UpdateOnlyFields<FieldsRow>(new Dictionary<string, object> { ["Name"] = "d" }))
            .Should().Throw<NotSupportedException>();
    }

    public class FieldsRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
