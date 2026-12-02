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

namespace YAF.Core.Migrations;

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Configuration;
using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// The upgrade of YAF.NET 1.x and 2.x (SQL Server) to ASP.NET Identity: creates the identity tables (like a new
/// install) and imports the users, roles and role memberships of the ASP.NET membership provider (aspnet_ tables)
/// and of the YAF.NET membership provider (prov_ tables). 1.x before the membership provider has neither, its users
/// get their identity user from <see cref="Migration30"/>.
/// </summary>
/// <remarks>
/// The tables are created from the models. Where the data of a forum does not fit them (e.g. a user name longer
/// than 50 characters, the hash of a password with its salt longer than 100 characters, users without an e-mail
/// address, the same user name twice) the column is widened, allows NULL or keeps no unique index, so no user is
/// lost. Role memberships of deleted users or roles are not imported, roles with the same name are imported once.
/// </remarks>
public class MembershipMigration : IRepositoryMigration, IHaveServiceLocator
{
    /// <summary>
    /// The profile columns of the YAF.NET provider and the columns of the users they are imported into
    /// (1.x before 1.9.3 has none of the later ones).
    /// </summary>
    private readonly static (string Profile, string User)[] ProfileColumns =
    [
        ("Birthday", nameof(AspNetUsers.Profile_Birthday)),
        ("Blog", nameof(AspNetUsers.Profile_Blog)),
        ("Gender", nameof(AspNetUsers.Profile_Gender)),
        ("Homepage", nameof(AspNetUsers.Profile_Homepage)),
        ("Interests", nameof(AspNetUsers.Profile_Interests)),
        ("Location", nameof(AspNetUsers.Profile_Location)),
        ("Country", nameof(AspNetUsers.Profile_Country)),
        ("Region", nameof(AspNetUsers.Profile_Region)),
        ("City", nameof(AspNetUsers.Profile_City)),
        ("Occupation", nameof(AspNetUsers.Profile_Occupation)),
        ("RealName", nameof(AspNetUsers.Profile_RealName))
    ];

    /// <summary>
    /// The columns of the users the import writes, in the order of the SELECT of each provider.
    /// </summary>
    private readonly static string[] UserColumns =
    [
        nameof(AspNetUsers.ApplicationId), nameof(AspNetUsers.Id), nameof(AspNetUsers.UserName),
        nameof(AspNetUsers.PasswordHash), nameof(AspNetUsers.SecurityStamp), nameof(AspNetUsers.EmailConfirmed),
        nameof(AspNetUsers.PhoneNumberConfirmed), nameof(AspNetUsers.TwoFactorEnabled),
        nameof(AspNetUsers.LockoutEndDateUtc), nameof(AspNetUsers.LockoutEnabled),
        nameof(AspNetUsers.AccessFailedCount), nameof(AspNetUsers.Email), nameof(AspNetUsers.LoweredUserName),
        nameof(AspNetUsers.LastActivityDate), nameof(AspNetUsers.IsAnonymous), nameof(AspNetUsers.IsApproved),
        nameof(AspNetUsers.IsLockedOut), nameof(AspNetUsers.CreateDate), nameof(AspNetUsers.LastLoginDate),
        nameof(AspNetUsers.LastPasswordChangedDate), nameof(AspNetUsers.LastLockoutDate),
        nameof(AspNetUsers.FailedPasswordAttemptCount), nameof(AspNetUsers.FailedPasswordAttemptWindowStart),
        nameof(AspNetUsers.FailedPasswordAnswerAttemptCount),
        nameof(AspNetUsers.FailedPasswordAnswerAttemptWindowStart), .. ProfileColumns.Select(c => c.User)
    ];

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <inheritdoc />
    public Task MigrateDatabaseAsync(IDbAccess dbAccess)
    {
        dbAccess.Execute(
            db =>
            {
                Migrate(db.Connection);
                return true;
            });

        // the application of the imported users, a new one if there are none (1.x before the membership provider)
        var applicationId = dbAccess.Execute(
                                db => db.Connection.Select(db.Connection.From<AspNetUsers>().Limit(1)).FirstOrDefault())
                                ?.ApplicationId
                            ?? Guid.NewGuid();

        this.GetRepository<Registry>().Save("applicationid", applicationId.ToString());

        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates the tables and imports the users and roles.
    /// </summary>
    private static void Migrate(IDbConnection db)
    {
        db.CreateTableIfNotExists<AspNetUsers>();
        db.CreateTableIfNotExists<AspNetRoles>();
        db.CreateTableIfNotExists<AspNetUserClaims>();
        db.CreateTableIfNotExists<AspNetUserLogins>();
        db.CreateTableIfNotExists<AspNetUserRoles>();

        // the membership providers only existed on SQL Server
        if (db.GetDialectProvider().Kind != DbKind.SqlServer)
        {
            return;
        }

        var standardUsers = Table("aspnet_Users", false);
        var standardMembership = Table("aspnet_Membership", false);
        var standardRoles = Table("aspnet_Roles", false);
        var standardUsersInRoles = Table("aspnet_UsersInRoles", false);
        var yafMembership = Table("prov_Membership", true);
        var yafProfile = Table("prov_Profile", true);
        var yafRoles = Table("prov_Role", true);
        var yafRoleMembership = Table("prov_RoleMembership", true);

        var userSources = new List<string>();

        if (Exists(db, standardUsers) && Exists(db, standardMembership))
        {
            userSources.Add(
                $"""
                 SELECT u.ApplicationId, CAST(u.UserId AS NVARCHAR(56)),
                     u.UserName, m.Password + '|' + CAST(m.PasswordFormat AS VARCHAR) + '|' + m.PasswordSalt,
                     CAST(NEWID() AS NVARCHAR(56)), 1, 0, 0,
                     CASE WHEN m.IsLockedOut = 1 THEN DATEADD(YEAR, 1000, SYSUTCDATETIME()) END, 1, 0,
                     m.Email, u.LoweredUserName, u.LastActivityDate, 0, m.IsApproved, m.IsLockedOut,
                     m.CreateDate, m.LastLoginDate, m.LastPasswordChangedDate, m.LastLockoutDate,
                     m.FailedPasswordAttemptCount, m.FailedPasswordAttemptWindowStart,
                     m.FailedPasswordAnswerAttemptCount, m.FailedPasswordAnswerAttemptWindowStart,
                     {string.Join(", ", ProfileColumns.Select(c => ProfileValue(c.User, null)))}
                 FROM {standardUsers} u
                 JOIN {standardMembership} m ON m.ApplicationId = u.ApplicationId AND m.UserId = u.UserId
                 """);
        }

        if (Exists(db, yafMembership))
        {
            // the profile columns the profile table has (it is optional, older versions have fewer columns)
            var hasProfile = Exists(db, yafProfile);
            var profile = ProfileColumns.Select(
                c => ProfileValue(c.User, hasProfile && ColumnExists(db, yafProfile, c.Profile) ? $"p.[{c.Profile}]" : null));

            userSources.Add(
                $"""
                 SELECT m.ApplicationId, CAST(m.UserId AS NVARCHAR(56)),
                     m.UserName, m.Password + '|' + CAST(m.PasswordFormat AS VARCHAR) + '|' + m.PasswordSalt,
                     CAST(NEWID() AS NVARCHAR(56)), 1, 0, 0,
                     CASE WHEN m.IsLockedOut = 1 THEN DATEADD(YEAR, 1000, SYSUTCDATETIME()) END, 1, 0,
                     m.Email, m.UsernameLwd, ISNULL(m.LastActivity, CAST('1753-01-01' AS DATETIME)), 0, ISNULL(m.IsApproved, 0), 0,
                     ISNULL(m.Joined, CAST('1753-01-01' AS DATETIME)), ISNULL(m.Joined, CAST('1753-01-01' AS DATETIME)),
                     CAST('1753-01-01' AS DATETIME), CAST('1753-01-01' AS DATETIME),
                     0, CAST('1753-01-01' AS DATETIME), 0, CAST('1753-01-01' AS DATETIME),
                     {string.Join(", ", profile)}
                 FROM {yafMembership} m
                 {(hasProfile ? $"LEFT JOIN {yafProfile} p ON p.UserID = m.UserId" : string.Empty)}
                 """);
        }

        ImportUsers(db, userSources);

        var roleSources = new List<string>();
        var membershipSources = new List<string>();

        if (Exists(db, standardRoles))
        {
            roleSources.Add($"SELECT CAST(RoleId AS NVARCHAR(56)) AS Id, RoleName AS Name FROM {standardRoles}");

            if (Exists(db, standardUsersInRoles))
            {
                membershipSources.Add(
                    $"""
                     SELECT CAST(ur.UserId AS NVARCHAR(56)) AS UserId, r.RoleName FROM {standardUsersInRoles} ur
                     JOIN {standardRoles} r ON r.RoleId = ur.RoleId
                     """);
            }
        }

        if (Exists(db, yafRoles))
        {
            roleSources.Add($"SELECT CAST(RoleId AS NVARCHAR(56)) AS Id, RoleName AS Name FROM {yafRoles}");

            if (Exists(db, yafRoleMembership))
            {
                membershipSources.Add(
                    $"""
                     SELECT CAST(rm.UserId AS NVARCHAR(56)) AS UserId, r.RoleName FROM {yafRoleMembership} rm
                     JOIN {yafRoles} r ON r.RoleId = rm.RoleId
                     """);
            }
        }

        ImportRoles(db, roleSources, membershipSources);
    }

    /// <summary>
    /// Imports the users of the providers (a user of both providers once).
    /// </summary>
    private static void ImportUsers(IDbConnection db, List<string> sources)
    {
        if (sources.Count == 0)
        {
            return;
        }

        var users = db.GetQuotedTableName<AspNetUsers>();
        var columns = string.Join(", ", UserColumns.Select(c => $"[{c}]"));

        // all users of the providers, with the names of the columns
        var all = string.Join(
            " UNION ALL ",
            sources.Select(source => $"SELECT * FROM ({source}) s ({columns})"));

        var distinctUsers = $"SELECT * FROM ({all}) a WHERE NOT EXISTS (SELECT 1 FROM {users} t WHERE t.Id = a.Id)";

        foreach (var column in UserColumns.Where(c => IsTextColumn(db, users, c)))
        {
            FitColumn(db, users, column, distinctUsers);
        }

        // the same user name twice (e.g. of two applications): the unique index is added later when the data allows it
        if (db.Scalar<int>($"SELECT COUNT(*) - COUNT(DISTINCT UserName) FROM ({distinctUsers}) d") > 0)
        {
            DropIndexes(db, users, nameof(AspNetUsers.UserName));
        }

        foreach (var source in sources)
        {
            db.ExecuteSql(
                $"""
                 INSERT INTO {users} ({columns})
                 SELECT * FROM ({source}) s ({columns})
                 WHERE NOT EXISTS (SELECT 1 FROM {users} t WHERE t.Id = s.Id)
                 """);
        }
    }

    /// <summary>
    /// Imports the roles (a name once) and the role memberships of the imported users.
    /// </summary>
    private static void ImportRoles(IDbConnection db, List<string> roleSources, List<string> membershipSources)
    {
        if (roleSources.Count == 0)
        {
            return;
        }

        var roles = db.GetQuotedTableName<AspNetRoles>();
        var users = db.GetQuotedTableName<AspNetUsers>();
        var userRoles = db.GetQuotedTableName<AspNetUserRoles>();

        var newRoles =
            $"""
             SELECT Id, Name FROM (
                 SELECT Id, Name, ROW_NUMBER() OVER (PARTITION BY Name ORDER BY Id) AS RowNumber
                 FROM ({string.Join(" UNION ALL ", roleSources)}) r
                 WHERE Name IS NOT NULL
                     AND NOT EXISTS (SELECT 1 FROM {roles} t WHERE t.Id = r.Id OR t.Name = r.Name)) n
             WHERE RowNumber = 1
             """;

        FitColumn(db, roles, nameof(AspNetRoles.Name), newRoles);

        db.ExecuteSql($"INSERT INTO {roles} (Id, Name) SELECT Id, Name FROM ({newRoles}) n");

        if (membershipSources.Count == 0)
        {
            return;
        }

        // the memberships of the imported users, a role of the same name in both providers is the same role
        db.ExecuteSql(
            $"""
             INSERT INTO {userRoles} (UserId, RoleId)
             SELECT DISTINCT m.UserId, r.Id
             FROM ({string.Join(" UNION ALL ", membershipSources)}) m
             JOIN {roles} r ON r.Name = m.RoleName
             WHERE EXISTS (SELECT 1 FROM {users} u WHERE u.Id = m.UserId)
                 AND NOT EXISTS (SELECT 1 FROM {userRoles} t WHERE t.UserId = m.UserId AND t.RoleId = r.Id)
             """);
    }

    /// <summary>
    /// Widens a text column (and allows NULL) when the imported values need it. The indexes of the column are
    /// created again (a unique one only when the values are unique).
    /// </summary>
    private static void FitColumn(IDbConnection db, string table, string column, string source)
    {
        var (length, nullable) = db.Single<(int Length, bool Nullable)>(
            $"""
             SELECT max_length / 2, is_nullable FROM sys.columns
             WHERE object_id = OBJECT_ID(N'{table}') AND name = '{column}'
             """);

        // MAX
        if (length <= 0)
        {
            length = int.MaxValue;
        }

        var needed = db.Scalar<int?>($"SELECT MAX(LEN([{column}] + N'x') - 1) FROM ({source}) s") ?? 0;
        var hasNull = !nullable && db.Scalar<int>($"SELECT COUNT(*) FROM ({source}) s WHERE [{column}] IS NULL") > 0;

        if (needed <= length && !hasNull)
        {
            return;
        }

        var indexes = DropIndexes(db, table, column);

        var newLength = Math.Max(length, needed);

        db.ExecuteSql(
            $"ALTER TABLE {table} ALTER COLUMN [{column}] NVARCHAR({(newLength > 4000 ? "MAX" : newLength.ToString())}) {(nullable || hasNull ? "NULL" : "NOT NULL")}");

        foreach (var (name, unique) in indexes)
        {
            if (newLength > 450)
            {
                // too long for an index key
                continue;
            }

            if (unique && db.Scalar<int>(
                    $"""
                     SELECT COUNT(*) FROM (
                         SELECT [{column}] FROM {table} UNION ALL SELECT [{column}] FROM ({source}) s) v
                     GROUP BY [{column}] HAVING COUNT(*) > 1
                     """) > 0)
            {
                continue;
            }

            db.ExecuteSql($"CREATE {(unique ? "UNIQUE " : string.Empty)}INDEX [{name}] ON {table} ([{column}])");
        }
    }

    /// <summary>
    /// Drops the indexes of a column.
    /// </summary>
    /// <returns>The names of the dropped indexes and if they were unique.</returns>
    private static List<(string Name, bool Unique)> DropIndexes(IDbConnection db, string table, string column)
    {
        var indexes = db.Select<(string Name, bool Unique)>(
            $"""
             SELECT i.name, i.is_unique FROM sys.indexes i
             JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
             JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
             WHERE i.object_id = OBJECT_ID(N'{table}') AND c.name = '{column}'
                 AND i.is_primary_key = 0 AND i.is_unique_constraint = 0
             """);

        foreach (var index in indexes)
        {
            db.ExecuteSql($"DROP INDEX [{index.Name}] ON {table}");
        }

        return indexes;
    }

    /// <summary>
    /// The value of a profile column of a user: the column of the old profile, or none (the gender is required).
    /// </summary>
    private static string ProfileValue(string userColumn, string profileColumn)
    {
        if (userColumn != nameof(AspNetUsers.Profile_Gender))
        {
            return profileColumn ?? "NULL";
        }

        return profileColumn == null ? "0" : $"ISNULL({profileColumn}, 0)";
    }

    /// <summary>
    /// The name of a table of an old version.
    /// </summary>
    private static string Table(string name, bool withQualifier) =>
        $"[{Config.DatabaseOwner}].[{(withQualifier ? Config.DatabaseObjectQualifier : string.Empty)}{name}]";

    private static bool Exists(IDbConnection db, string table) =>
        db.Scalar<int>($"SELECT CASE WHEN OBJECT_ID(N'{table}', N'U') IS NULL THEN 0 ELSE 1 END") == 1;

    private static bool ColumnExists(IDbConnection db, string table, string column) =>
        db.Scalar<int>($"SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'{table}') AND name = '{column}'") > 0;

    private static bool IsTextColumn(IDbConnection db, string table, string column) =>
        db.Scalar<int>(
            $"""
             SELECT COUNT(*) FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
             WHERE c.object_id = OBJECT_ID(N'{table}') AND c.name = '{column}' AND t.name IN ('nvarchar', 'varchar')
             """) > 0;
}
