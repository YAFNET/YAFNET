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

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// A comparison with the values of a list (IN).
/// </summary>
[TestFixture]
public class OrmLiteInListTests
{
    [Test]
    [Description("Not in an empty list is every row (NOT IN (NULL) was no row), in an empty list is no row")]
    public void Not_In_Empty_List_Is_Every_Row_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<InListRow>();
        connection.InsertAll(Enumerable.Range(1, 3).Select(i => new InListRow { Id = i }));

        var none = new List<int>();
        var some = new List<int> { 2 };

        connection.Select<InListRow>(x => !none.Contains(x.Id)).Select(x => x.Id).Order().Should().Equal(1, 2, 3);
        connection.Select<InListRow>(x => none.Contains(x.Id)).Should().BeEmpty();
        connection.Select<InListRow>(x => !Sql.In(x.Id, none)).Select(x => x.Id).Order().Should().Equal(1, 2, 3);
        connection.Select<InListRow>(x => Sql.In(x.Id, none)).Should().BeEmpty();
        connection.Select<InListRow>(x => !some.Contains(x.Id)).Select(x => x.Id).Order().Should().Equal(1, 3);
        connection.Select<InListRow>(x => x.Id > 1 && !none.Contains(x.Id)).Select(x => x.Id).Order().Should().Equal(2, 3);
    }

    public class InListRow
    {
        [PrimaryKey]
        public int Id { get; set; }
    }
}
