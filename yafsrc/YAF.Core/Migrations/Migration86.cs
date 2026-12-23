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

using SlimRow;

using System.Data;

using YAF.Core.Context;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Version 86 Migrations
/// </summary>
public class Migration86 : IRepositoryMigration, IHaveServiceLocator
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
                UpgradeTable(this.GetRepository<BBCode>(), db);
                UpgradeTable(this.GetRepository<EventLog>(), db);
                UpgradeTable(this.GetRepository<Medal>(), db);
                UpgradeTable(this.GetRepository<Message>(), db);
                UpgradeTable(this.GetRepository<MessageHistory>(), db);
                UpgradeTable(this.GetRepository<PMessage>(), db);
                UpgradeTable(this.GetRepository<ProfileCustom>(), db);
                UpgradeTable(this.GetRepository<User>(), db);

                ///////////////////////////////////////////////////////////

                return true;
            });
    }

    /// <summary>Upgrades the BBCode table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    /// <param name="db"></param>
    private static void UpgradeTable(IRepository<BBCode> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<BBCode>(x => x.DisplayJS).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<BBCode>(x => x.DisplayJS, "_old");
            }
            else
            {
                db.AlterColumn<BBCode>(x => x.DisplayJS);
            }
        }

        if (db.ColumnDataType<BBCode>(x => x.EditJS).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<BBCode>(x => x.EditJS, "_old");
            }
            else
            {
                db.AlterColumn<BBCode>(x => x.EditJS);
            }
        }

        if (db.ColumnDataType<BBCode>(x => x.DisplayCSS).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<BBCode>(x => x.DisplayCSS, "_old");
            }
            else
            {
                db.AlterColumn<BBCode>(x => x.DisplayCSS);
            }
        }

        if (db.ColumnDataType<BBCode>(x => x.SearchRegex).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<BBCode>(x => x.SearchRegex, "_old");
            }
            else
            {
                db.AlterColumn<BBCode>(x => x.SearchRegex);
            }
        }

        if (db.ColumnDataType<BBCode>(x => x.ReplaceRegex).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<BBCode>(x => x.ReplaceRegex, "_old");
            }
            else
            {
                db.AlterColumn<BBCode>(x => x.ReplaceRegex);
            }
        }
    }

    /// <summary>Upgrades the EventLog table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<EventLog> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<EventLog>(x => x.Description).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<EventLog>(x => x.Description, "_old");
            }
            else
            {
                db.AlterColumn<EventLog>(x => x.Description);
            }
        }
    }

    /// <summary>Upgrades the Medal table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<Medal> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<Medal>(x => x.Description).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<Medal>(x => x.Description, "_old");
            }
            else
            {
                db.AlterColumn<Medal>(x => x.Description);
            }
        }
    }

    /// <summary>Upgrades the Message table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<Message> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<Message>(x => x.MessageText).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<Message>(x => x.MessageText, "_old");
            }
            else
            {
                db.AlterColumn<Message>(x => x.MessageText);
            }
        }
    }

    /// <summary>Upgrades the MessageHistory table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<MessageHistory> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<MessageHistory>(x => x.Message).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<MessageHistory>(x => x.Message, "_old");
            }
            else
            {
                db.AlterColumn<MessageHistory>(x => x.Message);
            }
        }
    }

    /// <summary>Upgrades the PMessage table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<PMessage> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<PMessage>(x => x.Body).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<PMessage>(x => x.Body, "_old");
            }
            else
            {
                db.AlterColumn<PMessage>(x => x.Body);
            }
        }
    }

    /// <summary>Upgrades the ProfileCustom table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<ProfileCustom> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<ProfileCustom>(x => x.Value).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<ProfileCustom>(x => x.Value, "_old");
            }
            else
            {
                db.AlterColumn<ProfileCustom>(x => x.Value);
            }
        }
    }

    /// <summary>Upgrades the User table.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<User> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<User>(x => x.Signature).StartsWithIgnoreCase("varchar"))
        {
            if (repository.DbAccess.Dialect.Kind == DatabaseKind.Sqlite)
            {
                db.AlterColumn<User>(x => x.Signature, "_old");
            }
            else
            {
                db.AlterColumn<User>(x => x.Signature);
            }
        }
    }

    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;
}