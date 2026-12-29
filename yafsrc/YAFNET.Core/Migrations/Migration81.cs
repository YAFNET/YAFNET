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

using System;

namespace YAF.Core.Migrations;

using YAF.Orm;

using System.Data;
using System.Threading.Tasks;

using YAF.Core.Context;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Migration 81: removes the old password column and the daylight saving time flag of the users and adds the ShowOnRegisterPage column to the profile definitions.
/// </summary>
public class Migration81 : IRepositoryMigration, IHaveServiceLocator
{
    /// <summary>
    /// Upgrades the ProfileDefinition and the User tables.
    /// </summary>
    /// <param name="dbAccess">
    ///     The Database access.
    /// </param>
    public Task MigrateDatabaseAsync(IDbAccess dbAccess)
    {
        dbAccess.Execute(
            db =>
            {
                UpgradeTable(this.GetRepository<ProfileDefinition>(), db);

                UpgradeTable(this.GetRepository<User>(), db);

                ///////////////////////////////////////////////////////////

                return true;
            });

        return Task.CompletedTask;
    }

    /// <summary>
    /// Upgrades the User table: drops the old Password column and removes the daylight saving time flag.
    /// </summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<User> repository, IDbConnection db)
    {
        ArgumentNullException.ThrowIfNull(repository);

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

    /// <summary>
    /// Upgrades the ProfileDefinition table: adds the ShowOnRegisterPage column.
    /// </summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<ProfileDefinition> repository, IDbConnection db)
    {
        ArgumentNullException.ThrowIfNull(repository);

        if (!db.ColumnExists<ProfileDefinition>(x => x.ShowOnRegisterPage))
        {
            db.AddColumn<ProfileDefinition>(x => x.ShowOnRegisterPage);
        }
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    /// <value>The service locator.</value>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;
}