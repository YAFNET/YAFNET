/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Tests.Data;

using System.Linq;
using System.Threading.Tasks;

using SlimRow;

using YAF.Tests.TestInfrastructure;
using YAF.Types.Models;

/// <summary>
/// A model with a composite primary key ([CompositePrimaryKey], e.g. the achievements of the users): its first property isn't
/// its primary key.
/// </summary>
[TestFixture]
public class CompositeKeyTests
{
    [Test]
    [Description("The [Index] of the first property is created (UserAchievement.UserID, the second column of its key)")]
    public void Index_Of_First_Property_Is_Created_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();

        connection.GetIndexes<UserAchievement>().Should().ContainSingle(x => x.Name == "idx_userachievement_userid");
    }

    [Test]
    [Description("Update(entity) and Delete(entity) change only the row of the entity, not every row with its first property")]
    public void Update_And_Delete_Find_The_Row_By_The_Whole_Key_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.Insert(Row(1, 1));
        connection.Insert(Row(1, 2));

        connection.Update(Row(1, 1, seen: true)).Should().Be(1);
        connection.Select<UserAchievement>(x => x.Seen).Select(x => x.AchievementID).Should().Equal(1);

        connection.Delete(Row(1, 2)).Should().Be(1);
        connection.Select<UserAchievement>().Select(x => x.AchievementID).Should().Equal(1);
    }

    [Test]
    [Description("Upsert() finds the row by the whole key: a new row with the first key value of another row is inserted, an existing row is updated alone")]
    public void Upsert_Finds_The_Row_By_The_Whole_Key_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.Insert(Row(1, 1));
        connection.Insert(Row(1, 2));

        connection.Upsert(Row(1, 3)).Should().BeTrue();
        connection.Upsert(Row(1, 1, seen: true)).Should().BeFalse();
        Rows(connection).Should().Be("1/1+,1/2-,1/3-");

        connection.Upsert(Row(4, 1, seen: true), x => x.UserID == 4 && x.AchievementID == 1);
        connection.Upsert(Row(1, 3, seen: true), x => x.UserID == 1 && x.AchievementID == 3);
        Rows(connection).Should().Be("1/1+,1/2-,1/3+,4/1+");
    }

    [Test]
    [Description("UpsertAsync() finds the row by the whole key as Upsert()")]
    public async Task Upsert_Async_Finds_The_Row_By_The_Whole_Key_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        await connection.InsertAsync(Row(1, 1));
        await connection.InsertAsync(Row(1, 2));

        (await connection.UpsertAsync(Row(1, 4, seen: true))).Should().BeTrue();
        (await connection.UpsertAsync(Row(1, 2, seen: true))).Should().BeFalse();
        Rows(connection).Should().Be("1/1-,1/2+,1/4+");
    }

    private static string Rows(System.Data.IDbConnection connection)
    {
        return string.Join(
            ",",
            connection.Select<UserAchievement>().OrderBy(x => x.UserID).ThenBy(x => x.AchievementID)
                .Select(x => $"{x.UserID}/{x.AchievementID}{(x.Seen ? "+" : "-")}"));
    }

    private static UserAchievement Row(int userId, int achievementId, bool seen = false)
    {
        return new UserAchievement { UserID = userId, AchievementID = achievementId, Seen = seen, DateAwarded = DateTime.UtcNow };
    }
}
