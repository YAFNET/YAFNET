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

namespace YAF.Core.Migrations;

using YAF.Orm;

using System.Data;

using YAF.Core.Context;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Version 81 Migrations
/// </summary>
public class Migration81 : IRepositoryMigration, IHaveServiceLocator
{
    /// <summary>
    /// Migrate Repositories (Database).
    /// </summary>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    public void MigrateDatabase(IDbAccess dbAccess)
    {
        dbAccess.Execute(
            db =>
            {
                UpgradeTable(this.GetRepository<ProfileDefinition>(), db);

                UpgradeTable(this.GetRepository<User>(), db);

                ///////////////////////////////////////////////////////////

                return true;
            });
    }

    private static void UpgradeTable(IRepository<User> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnExists<User>("Password"))
        {
            db.DropColumn<User>("Password");
        }

        // the flag 32 was the daylight saving time of the user before this version, now it is a disabled user
        var expression = db.From<User>();
        var flags = expression.Column<User>(x => x.Flags);

        db.Execute(
            $"update {expression.Table<User>()} set {flags} = {flags} - 32 where ({flags} & 32) = 32");
    }

    private static void UpgradeTable(IRepository<ProfileDefinition> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<ProfileDefinition>(x => x.ShowOnRegisterPage))
        {
            db.AddColumn<ProfileDefinition>(x => x.ShowOnRegisterPage);
        }
    }

    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;
}