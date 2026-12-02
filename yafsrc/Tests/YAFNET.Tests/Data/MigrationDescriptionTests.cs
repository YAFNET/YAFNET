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

using ServiceStack;
using ServiceStack.OrmLite;

using YAF.Core.Migrations;

/// <summary>
/// The descriptions of the migrations, the migrator saves them in the migration table.
/// </summary>
[TestFixture]
public class MigrationDescriptionTests
{
    [Test]
    [Description("The description of each migration fits into the Description column of the migration table on MySQL (VARCHAR(255)), a longer one stops the install and the upgrade")]
    public void Descriptions_Fit_Into_The_Migration_Table_Of_MySql_Test()
    {
        var migrations = typeof(Migration1008).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(MigrationBase)) && !type.IsAbstract)
            .ToList();

        migrations.Should().NotBeEmpty();

        migrations.Where(type => AppTasks.GetDesc(type)?.Length > 255)
            .Select(type => $"{type.Name} ({AppTasks.GetDesc(type)!.Length})")
            .Should().BeEmpty("the migration table of MySQL has a VARCHAR(255) Description column");
    }
}
