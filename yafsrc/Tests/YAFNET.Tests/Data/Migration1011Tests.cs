/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

using YAF.Orm;

using YAF.Core.Migrations;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Models;

/// <summary>
/// The upgrade enabling the users again that had the daylight saving time flag of an old version.
/// </summary>
[TestFixture]
[NonParallelizable]
public class Migration1011Tests
{
    [Test]
    [Description("Approved users with the old flag are enabled, the really disabled users (not approved) stay disabled")]
    public void Old_Daylight_Saving_Flag_Test()
    {
        using var db = new TestDatabase();

        var approved = db.AddUser("Approved", u => u.Flags = 2);
        var daylightSaving = db.AddUser("DaylightSaving", u => u.Flags = 2 | 32);
        var otherFlags = db.AddUser("OtherFlags", u => u.Flags = 1 | 2 | 16 | 32 | 64);
        var disabled = db.AddUser("Disabled", u => u.Flags = 32 | 64);
        var waiting = db.AddUser("Waiting", u => u.Flags = 0);

        // a second run changes nothing
        db.RunMigration<Migration1011>();
        db.RunMigration<Migration1011>();

        using var connection = db.Open();

        int Flags(int id) => connection.Single<User>(u => u.ID == id).Flags;

        Flags(approved).Should().Be(2);
        Flags(daylightSaving).Should().Be(2);
        Flags(otherFlags).Should().Be(1 | 2 | 16 | 64, "the other flags are kept");
        Flags(disabled).Should().Be(32 | 64);
        Flags(waiting).Should().Be(0);
    }
}
