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
/// The transactions of the methods that write several rows.
/// </summary>
[TestFixture]
public class OrmLiteTransactionTests
{
    [Test]
    [Description("UpdateAllAsync() of a model without columns to update doesn't keep its transaction open: a following insert is committed")]
    public async Task Update_All_Without_Columns_Ends_Its_Transaction_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<KeyOnlyRow>();

        (await connection.UpdateAllAsync([new KeyOnlyRow { Id = 1 }])).Should().Be(0);

        connection.Insert(new KeyOnlyRow { Id = 2 });

        using var other = db.Open();
        other.Count<KeyOnlyRow>().Should().Be(1);
    }

    public class KeyOnlyRow
    {
        [PrimaryKey]
        public int Id { get; set; }
    }
}
