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

using ServiceStack.Data;
using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// The optimistic concurrency of a model with a RowVersion.
/// </summary>
[TestFixture]
public class OrmLiteRowVersionTests
{
    [Test]
    [Description("UpdateAsync(object, where) with an outdated RowVersion throws like Update(object, where); it updated no row without an error")]
    public async Task Update_With_Outdated_Row_Version_Throws_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<VersionedRow>();
        connection.Insert(new VersionedRow { Id = 1, Name = "a" });

        var current = connection.SingleById<VersionedRow>(1).RowVersion;

        connection.Invoking(c => c.Update<VersionedRow>(new { Name = "b", RowVersion = current + 10 }, x => x.Id == 1))
            .Should().Throw<OptimisticConcurrencyException>();
        await connection.Awaiting(c => c.UpdateAsync<VersionedRow>(new { Name = "b", RowVersion = current + 10 }, x => x.Id == 1))
            .Should().ThrowAsync<OptimisticConcurrencyException>();

        (await connection.UpdateAsync<VersionedRow>(new { Name = "c", RowVersion = current }, x => x.Id == 1)).Should().Be(1);
        connection.SingleById<VersionedRow>(1).Name.Should().Be("c");
    }

    public class VersionedRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public string Name { get; set; }

        public ulong RowVersion { get; set; }
    }
}
