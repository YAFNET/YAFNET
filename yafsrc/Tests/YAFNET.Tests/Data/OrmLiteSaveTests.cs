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
using System.Threading.Tasks;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// Save() and SaveAsync() of a row: a new one is inserted, an existing one updated.
/// </summary>
[TestFixture]
[NonParallelizable]
public class OrmLiteSaveTests
{
    [Test]
    [Description("UpsertAsync() (SaveAsync()) of a new row with the default id inserts it without reading the row by its id first, like Upsert() (it ran a SELECT of id 0 per new row)")]
    public async Task Save_Async_Of_New_Row_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<SaveRow>();

        var statements = new List<string>();
        var filter = OrmLiteConfig.BeforeExecFilter;
        bool inserted;
        try
        {
            // the filter is global, other tests run at the same time
            OrmLiteConfig.BeforeExecFilter = cmd =>
            {
                if (cmd.CommandText.Contains("SaveRow"))
                {
                    statements.Add(cmd.CommandText);
                }
            };

            inserted = await connection.UpsertAsync(new SaveRow { Name = "a" }, references: false);
        }
        finally
        {
            OrmLiteConfig.BeforeExecFilter = filter;
        }

        inserted.Should().BeTrue();
        statements.Should().ContainSingle().Which.Should().StartWith("INSERT");

        var row = connection.Single<SaveRow>(x => x.Name == "a");
        row.Name = "b";
        (await connection.UpsertAsync(row, references: false)).Should().BeFalse();
        connection.SingleById<SaveRow>(row.Id).Name.Should().Be("b");
    }

    public class SaveRow
    {
        [AutoIncrement]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
