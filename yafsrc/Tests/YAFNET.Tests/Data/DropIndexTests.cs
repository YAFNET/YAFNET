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

using YAF.Tests.TestInfrastructure;
using YAF.Types.Models;

/// <summary>
/// Dropping an index by its name (Db.DropIndex), which only worked on SQL Server.
/// </summary>
[TestFixture]
[NonParallelizable]
public class DropIndexTests
{
    private TestDatabase db;

    [SetUp]
    public void SetUp()
    {
        this.db = new TestDatabase();
    }

    [TearDown]
    public void TearDown()
    {
        this.db?.Dispose();
    }

    [Test]
    [Description("An index is dropped by its name on the databases besides SQL Server (the command was empty, Migration1008 failed on MySQL)")]
    public void Drops_The_Index_By_Its_Name_Test()
    {
        using var connection = this.db.Open();

        var table = connection.GetQuotedTableName<PollVote>();

        connection.ExecuteSql($"CREATE UNIQUE INDEX \"UC_Test_PollVote\" ON {table} (\"PollID\", \"UserID\")");

        connection.DropIndex<PollVote>("UC_Test_PollVote");

        connection.Column<string>("SELECT name FROM sqlite_master WHERE type = 'index'")
            .Should().NotContain("UC_Test_PollVote");

        // the same vote twice: the unique index is gone
        connection.Insert(new PollVote { PollID = 1, UserID = 2, ChoiceID = 3 });
        connection.Insert(new PollVote { PollID = 1, UserID = 2, ChoiceID = 4 });

        connection.Select<PollVote>().Count(v => v.PollID == 1).Should().Be(2);
    }

    [Test]
    [Description("Without a name the databases besides SQL Server can't find the index, the error says so")]
    public void Without_A_Name_Throws_Test()
    {
        using var connection = this.db.Open();

        FluentActions.Invoking(() => connection.DropIndex<PollVote>())
            .Should().Throw<NotSupportedException>().WithMessage("*name of the index*");
    }
}
