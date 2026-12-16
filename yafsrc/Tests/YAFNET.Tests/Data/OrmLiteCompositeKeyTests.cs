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

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;
using ServiceStack.OrmLite.MySql;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// A model with a composite primary key ([CompositePrimaryKey]): its first property isn't its primary key.
/// </summary>
[TestFixture]
public class OrmLiteCompositeKeyTests
{
    [Test]
    [Description("The [Index] of the first property is created (UserAchievement.UserID, the second column of its key)")]
    public void Index_Of_First_Property_Is_Created_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();

        connection.GetDialectProvider().ToCreateIndexStatements(typeof(CompositeRow))
            .Should().ContainSingle(x => x.Contains("idx_compositerow_userid"));
    }

    [Test]
    [Description("Update(entity) and Delete(entity) change only the row of the entity, not every row with its first property")]
    public void Update_And_Delete_Find_The_Row_By_The_Whole_Key_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<CompositeRow>();
        connection.Insert(new CompositeRow { UserID = 1, AchievementID = 1, Seen = false });
        connection.Insert(new CompositeRow { UserID = 1, AchievementID = 2, Seen = false });

        connection.Update(new CompositeRow { UserID = 1, AchievementID = 1, Seen = true }).Should().Be(1);
        connection.Select<CompositeRow>(x => x.Seen).Select(x => x.AchievementID).Should().Equal(1);

        connection.Delete(new CompositeRow { UserID = 1, AchievementID = 2, Seen = false }).Should().Be(1);
        connection.Select<CompositeRow>().Select(x => x.AchievementID).Should().Equal(1);
    }

    [Test]
    [Description("MySQL: AddCompositePrimaryKey() names the table once (it was written twice, an error of the upgrade of yaf_Active)")]
    public void MySql_Add_Composite_Primary_Key_Test()
    {
        var dialect = MySqlDialect.Provider;
        var modelDef = typeof(CompositeRow).GetModelMetadata();

        dialect.GetAddCompositePrimaryKey("forum", modelDef, "AchievementID", "UserID").Should().Be(
            $"ALTER TABLE {dialect.GetQuotedTableName(modelDef)} ADD PRIMARY KEY (`AchievementID`, `UserID`)");
    }

    [CompositePrimaryKey(nameof(AchievementID), nameof(UserID))]
    public class CompositeRow
    {
        [Index]
        public int UserID { get; set; }

        public int AchievementID { get; set; }

        public bool Seen { get; set; }
    }
}
