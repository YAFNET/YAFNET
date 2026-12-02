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

namespace YAF.Tests.UpgradeTests;

using System.Net;
using System.Security.Cryptography;
using System.Text;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// The upgrade of a forum that used the ASP.NET membership provider (the aspnet_ tables) instead of the one of
/// YAF.NET: the 2.3.1.16 snapshot with its users and roles moved into the tables of ASP.NET membership.
/// </summary>
public partial class UpgradeTests
{
    [Test]
    [Description("The users and roles of the ASP.NET membership provider are imported, also the ones that don't fit the tables of a new install")]
    public async Task UpgradeFromAspNetMembershipProviderAsync()
    {
        var release = ForumRelease.Get("2.3.1.16");
        var seed = release.Seed;

        await using var database = await TestDatabase.RestoreAsync(release, DatabaseType.SqlServer);

        var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        var longName = new string('L', 60);
        var otherApplication = Guid.NewGuid();

        await database.ScalarAsync(
            $"""
             CREATE TABLE dbo.aspnet_Users (
                 ApplicationId UNIQUEIDENTIFIER NOT NULL, UserId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                 UserName NVARCHAR(256) NOT NULL, LoweredUserName NVARCHAR(256) NOT NULL, MobileAlias NVARCHAR(16) NULL,
                 IsAnonymous BIT NOT NULL DEFAULT 0, LastActivityDate DATETIME NOT NULL);
             CREATE TABLE dbo.aspnet_Membership (
                 ApplicationId UNIQUEIDENTIFIER NOT NULL, UserId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                 Password NVARCHAR(128) NOT NULL, PasswordFormat INT NOT NULL, PasswordSalt NVARCHAR(128) NOT NULL,
                 MobilePIN NVARCHAR(16) NULL, Email NVARCHAR(256) NULL, LoweredEmail NVARCHAR(256) NULL,
                 PasswordQuestion NVARCHAR(256) NULL, PasswordAnswer NVARCHAR(128) NULL, IsApproved BIT NOT NULL,
                 IsLockedOut BIT NOT NULL, CreateDate DATETIME NOT NULL, LastLoginDate DATETIME NOT NULL,
                 LastPasswordChangedDate DATETIME NOT NULL, LastLockoutDate DATETIME NOT NULL,
                 FailedPasswordAttemptCount INT NOT NULL, FailedPasswordAttemptWindowStart DATETIME NOT NULL,
                 FailedPasswordAnswerAttemptCount INT NOT NULL, FailedPasswordAnswerAttemptWindowStart DATETIME NOT NULL,
                 Comment NTEXT NULL);
             CREATE TABLE dbo.aspnet_Roles (
                 ApplicationId UNIQUEIDENTIFIER NOT NULL, RoleId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                 RoleName NVARCHAR(256) NOT NULL, LoweredRoleName NVARCHAR(256) NOT NULL, Description NVARCHAR(256) NULL);
             CREATE TABLE dbo.aspnet_UsersInRoles (
                 UserId UNIQUEIDENTIFIER NOT NULL, RoleId UNIQUEIDENTIFIER NOT NULL, PRIMARY KEY (UserId, RoleId));

             -- the users and roles of the forum, the passwords hashed by ASP.NET membership (SHA1 of salt and password)
             INSERT INTO dbo.aspnet_Users (ApplicationId, UserId, UserName, LoweredUserName, LastActivityDate)
             SELECT ApplicationID, CAST(UserID AS UNIQUEIDENTIFIER), Username, UsernameLwd, GETUTCDATE() FROM yaf_prov_Membership;
             INSERT INTO dbo.aspnet_Membership (ApplicationId, UserId, Password, PasswordFormat, PasswordSalt, Email,
                 LoweredEmail, IsApproved, IsLockedOut, CreateDate, LastLoginDate, LastPasswordChangedDate, LastLockoutDate,
                 FailedPasswordAttemptCount, FailedPasswordAttemptWindowStart, FailedPasswordAnswerAttemptCount,
                 FailedPasswordAnswerAttemptWindowStart)
             SELECT ApplicationID, CAST(UserID AS UNIQUEIDENTIFIER), '{StandardHash(seed.Password, salt)}', 1, '{salt}', Email,
                 EmailLwd, 1, 0, GETUTCDATE(), GETUTCDATE(), GETUTCDATE(), '1754-01-01', 0, '1754-01-01', 0, '1754-01-01'
             FROM yaf_prov_Membership;
             INSERT INTO dbo.aspnet_Roles (ApplicationId, RoleId, RoleName, LoweredRoleName)
             SELECT ApplicationID, RoleID, RoleName, RoleNameLwd FROM yaf_prov_Role;
             INSERT INTO dbo.aspnet_UsersInRoles (UserId, RoleId)
             SELECT CAST(UserID AS UNIQUEIDENTIFIER), RoleID FROM yaf_prov_RoleMembership;

             -- users that don't fit the tables of a new install: a long name without e-mail address and a SHA512 hash,
             -- the same name in two applications
             DECLARE @application UNIQUEIDENTIFIER = (SELECT TOP 1 ApplicationID FROM yaf_prov_Membership);
             DECLARE @users TABLE (ApplicationId UNIQUEIDENTIFIER, UserId UNIQUEIDENTIFIER, UserName NVARCHAR(256), Email NVARCHAR(256), Password NVARCHAR(128));
             INSERT INTO @users VALUES
                 (@application, NEWID(), '{longName}', NULL, REPLICATE('h', 88)),
                 (@application, NEWID(), 'Twin', 'twin1@example.com', REPLICATE('h', 28)),
                 ('{otherApplication}', NEWID(), 'Twin', 'twin2@example.com', REPLICATE('h', 28));
             INSERT INTO dbo.aspnet_Users (ApplicationId, UserId, UserName, LoweredUserName, LastActivityDate)
             SELECT ApplicationId, UserId, UserName, LOWER(UserName), GETUTCDATE() FROM @users;
             INSERT INTO dbo.aspnet_Membership (ApplicationId, UserId, Password, PasswordFormat, PasswordSalt, Email,
                 IsApproved, IsLockedOut, CreateDate, LastLoginDate, LastPasswordChangedDate, LastLockoutDate,
                 FailedPasswordAttemptCount, FailedPasswordAttemptWindowStart, FailedPasswordAnswerAttemptCount,
                 FailedPasswordAnswerAttemptWindowStart)
             SELECT ApplicationId, UserId, Password, 1, REPLICATE('s', 24), Email, 1, 0, GETUTCDATE(), GETUTCDATE(),
                 GETUTCDATE(), '1754-01-01', 0, '1754-01-01', 0, '1754-01-01'
             FROM @users;

             -- a role of the same name in the other application, the membership of a deleted user
             INSERT INTO dbo.aspnet_Roles (ApplicationId, RoleId, RoleName, LoweredRoleName)
             VALUES ('{otherApplication}', NEWID(), 'Administrators', 'administrators');
             INSERT INTO dbo.aspnet_UsersInRoles (UserId, RoleId)
             SELECT NEWID(), RoleID FROM yaf_prov_Role WHERE RoleName = 'Administrators';

             -- only the ASP.NET membership provider
             DROP TABLE yaf_prov_RoleMembership;
             DROP TABLE yaf_prov_Role;
             DROP TABLE yaf_prov_Profile;
             DROP TABLE yaf_prov_Membership;

             SELECT 0
             """);

        var eventLogBefore = Convert.ToInt32(
            await database.ScalarAsync("select coalesce(max([EventLogID]), 0) from [yaf_EventLog]"));

        await using var host = await UpgradeHost.StartAsync(database);

        using (var browser = host.CreateBrowser())
        {
            // the first request upgrades the database
            using var response = await browser.GetAsync("/");

            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, body.Length > 3000 ? body[..3000] : body);
        }

        var state = await host.GetStateAsync(eventLogBefore);

        state.Errors.Should().BeEmpty("the upgrade writes no errors into the event log");
        state.DbVersion.Should().Be(state.AppVersion);

        // all users, also the ones that don't fit the tables of a new install
        (await database.QueryAsync("select UserName, Email from yaf_AspNetUsers"))
            .Select(row => $"{row[0]}:{row[1] as string}")
            .Should().BeEquivalentTo(
                $"{seed.AdminName}:upgradeadmin@example.com",
                $"{seed.UserName}:upgradeuser@example.com",
                $"{longName}:",
                "Twin:twin1@example.com",
                "Twin:twin2@example.com");

        Convert.ToInt32(await database.ScalarAsync(
                "select max_length / 2 from sys.columns where object_id = object_id('yaf_AspNetUsers') and name = 'PasswordHash'"))
            .Should().BeGreaterThanOrEqualTo(88 + 24 + 3, "the SHA512 hash with its salt is kept");

        // a role name once, the memberships of the users of the forum (not the one of the deleted user)
        (await database.QueryAsync(
                """
                select u.UserName, r.Name from yaf_AspNetUserRoles ur
                join yaf_AspNetUsers u on u.Id = ur.UserId join yaf_AspNetRoles r on r.Id = ur.RoleId
                """))
            .Select(row => $"{row[0]}:{row[1]}")
            .Should().BeEquivalentTo($"{seed.AdminName}:Administrators", $"{seed.UserName}:Registered Users");

        Convert.ToInt32(await database.ScalarAsync("select count(*) from yaf_AspNetRoles where Name = 'Administrators'"))
            .Should().Be(1);

        // the forum works, the users sign in with the passwords of ASP.NET membership
        await AdminSignsInAndPostsAsync(host, database, seed, state.Forums[0]);
        await UserRepliesToOldTopicAsync(host, database, seed);
        await GuestRegistersAsync(host);

        (await host.GetStateAsync(eventLogBefore)).Errors.Should().BeEmpty("the pages write no errors into the event log");
    }

    /// <summary>
    /// The hash of a password of ASP.NET membership (SHA1, base64): the salt before the password (UTF-16).
    /// </summary>
    private static string StandardHash(string password, string salt) =>
        Convert.ToBase64String(SHA1.HashData([.. Convert.FromBase64String(salt), .. Encoding.Unicode.GetBytes(password)]));
}
