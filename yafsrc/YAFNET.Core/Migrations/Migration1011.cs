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

namespace YAF.Core.Migrations;

using YAF.Orm.Attributes;

using YAF.Types.Models;

/// <summary>
/// Migration 1011: enables the users again that were disabled by the upgrade from an old version.
/// </summary>
[Description("Enables the users again that an upgrade from version 2.x, 3.0.0 or 3.0.1 disabled (the old daylight saving time flag).")]
public class Migration1011 : MigrationBase
{
    /// <summary>
    /// Runs the changes of the migration.
    /// </summary>
    public override void Up()
    {
        // the flag 32 (disabled) was the daylight saving time of the user before version 3.0.2, older upgrades kept it.
        // A user that is really disabled is not approved (2) either
        var expression = this.Db.From<User>();
        var flags = expression.Column<User>(x => x.Flags);

        this.Db.Execute(
            $"update {expression.Table<User>()} set {flags} = {flags} - 32 where ({flags} & 34) = 34");
    }
}
