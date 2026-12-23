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

using YAF.Data.SqlServer;

/// <summary>
/// The maintenance statements of SQL Server (database names that need quotes).
/// </summary>
[TestFixture]
public class SqlServerMaintenanceSqlTests
{
    private readonly SqlServerDbInformation information = new();

    [Test]
    [Description("The name of the database is quoted when the recovery mode is changed (a name with a - failed)")]
    public void Change_Recovery_Mode_Quotes_The_Database_Test()
    {
        this.information.GetChangeRecoveryModeSql("yaf-forum", "SIMPLE")
            .Should().Be("ALTER DATABASE [yaf-forum] SET RECOVERY SIMPLE");

        this.information.GetChangeRecoveryModeSql("odd]name", "FULL")
            .Should().Be("ALTER DATABASE [odd]]name] SET RECOVERY FULL");
    }

    [Test]
    [Description("The name of the database is a string when the database is shrunk")]
    public void Shrink_Quotes_The_Database_Test()
    {
        this.information.GetShrinkDatabaseSql("o'forum").Should().Be("DBCC SHRINKDATABASE(N'o''forum')");
    }

    [Test]
    [Description("The indexes are built again for the tables with the qualifier of the forum, as a text")]
    public void ReIndex_Quotes_The_Qualifier_Test()
    {
        this.information.GetReIndexDatabaseSql("forum", "o'_").Should().Contain("LEFT(name, 3) = N'o''_'");
    }
}
