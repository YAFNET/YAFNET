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
namespace YAF.Tests.UpgradeTests;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// The upgrade of versions without a snapshot: a snapshot whose tables are turned back to the ones of the old version.
/// </summary>
public partial class UpgradeTests
{
    /// <summary>
    /// The columns that were VARCHAR (not NVARCHAR) in 3.0 - 3.1.2, see Migration86.
    /// </summary>
    private readonly static (string Table, string Column)[] VarcharColumns =
    [
        ("BBCode", "DisplayJS"), ("BBCode", "EditJS"), ("BBCode", "DisplayCSS"), ("BBCode", "SearchRegex"),
        ("BBCode", "ReplaceRegex"), ("EventLog", "Description"), ("Medal", "Description"), ("Message", "Message"),
        ("MessageHistory", "Message"), ("PMessage", "Body"), ("ProfileCustom", "Value"), ("User", "Signature")
    ];

    /// <summary>
    /// The upgrade from YAF.NET 3.0.0 (version 80 of the database): the 3.2.19 snapshot without the changes of the
    /// versions between them.
    /// </summary>
    [TestCase(DatabaseType.SqlServer)]
    [TestCase(DatabaseType.Sqlite)]
    [TestCase(DatabaseType.MySql)]
    [TestCase(DatabaseType.PostgreSQL)]
    public Task UpgradeFrom300Async(DatabaseType databaseType) =>
        RunUpgradeAsync(
            "3.2.19",
            databaseType,
            TurnBackTo300Async,
            $"3.0.0-{databaseType}",
            async database =>
            {
                async Task<string[]> List(string sql) =>
                    [.. (await database.QueryAsync(sql)).Select(row => string.Join(" ", row))];

                (await List("select t.[TagName] from [yaf_TopicTag] tt join [yaf_Tag] t on t.[TagID] = tt.[TagID]"))
                    .Should().Equal("old tag");

                (await List("select [LanguageFile] from [yaf_User] where [Name] = 'UpgradeUser'"))
                    .Should().Equal("german-du.json");

                (await List("select [Name] from [yaf_AspNetRoles] where [Name] like 'Registered%'"))
                    .Should().Equal("Registered Users");

                // the admin keeps the role under its new name, the user without roles gets the ones of the groups
                (await List(
                        """
                        select distinct u.[UserName] from [yaf_AspNetUserRoles] ur
                        join [yaf_AspNetUsers] u on u.[Id] = ur.[UserId]
                        join [yaf_AspNetRoles] r on r.[Id] = ur.[RoleId]
                        where u.[UserName] = 'UpgradeUser' or r.[Name] = 'Registered Users'
                        order by u.[UserName]
                        """))
                    .Should().Equal("UpgradeAdmin", "UpgradeUser");
            });

    /// <summary>
    /// The flag 32 of the users was the daylight saving time before version 3.0.2 (81 of the database), now it is a
    /// disabled user: the upgrade removes it. A forum that was already upgraded with the flag gets its approved users
    /// back, a user that is not approved is really disabled there.
    /// </summary>
    [TestCase("2.2.4.15", DatabaseType.SqlServer, 0)]
    [TestCase("2.3.1.16", DatabaseType.SqlServer, 0)]
    [TestCase("3.2.19", DatabaseType.SqlServer, 32)]
    [TestCase("3.2.19", DatabaseType.Sqlite, 32)]
    [TestCase("3.2.19", DatabaseType.MySql, 32)]
    [TestCase("3.2.19", DatabaseType.PostgreSQL, 32)]
    public async Task UpgradeFromVersionWithDaylightSavingFlagAsync(string version, DatabaseType databaseType, int notApproved)
    {
        var release = ForumRelease.Get(version);

        await using var database = await TestDatabase.RestoreAsync(release, databaseType);

        await database.ScalarAsync($"update [yaf_User] set [Flags] = 34 where [Name] = '{release.Seed.UserName}'");
        await database.ScalarAsync($"update [yaf_User] set [Flags] = 32 where [Name] = '{release.Seed.AdminName}'");

        await UpgradeWithFirstRequestAsync(database);

        async Task<int> FlagsAsync(string name) =>
            Convert.ToInt32(await database.ScalarAsync($"select [Flags] & 34 from [yaf_User] where [Name] = '{name}'"));

        (await FlagsAsync(release.Seed.UserName)).Should().Be(2);
        (await FlagsAsync(release.Seed.AdminName)).Should().Be(notApproved);
    }

    /// <summary>
    /// The columns the versions between 1.9.1 and 2.2 added, removed or made longer (each one is only in some of them).
    /// </summary>
    [Test]
    public async Task ColumnsOfVersionsBetweenReleasesAsync()
    {
        await using var database = await TestDatabase.RestoreAsync(ForumRelease.Get("2.2.4.15"), DatabaseType.SqlServer);

        (string Table, string Column)[] added =
        [
            ("ActiveAccess", "LastActive"), ("ActiveAccess", "IsGuestX"), ("BBCode", "UseModule"), ("BBCode", "ModuleClass"),
            ("MessageReportedAudit", "ReportedNumber"), ("MessageReportedAudit", "ReportText"), ("Forum", "ThemeURL")
        ];

        foreach (var (table, column) in added)
        {
            await DropDefaultAsync(database, table, column);
            await database.ScalarAsync($"alter table [yaf_{table}] drop column [{column}]");
        }

        await database.ScalarAsync(
            """
            delete from [yaf_ActiveAccess];
            alter table [yaf_Board] add [BoardUID] uniqueidentifier null;
            alter table [yaf_TopicReadTracking] add [TrackingID] int null;
            alter table [yaf_MessageHistory] add [MessageHistoryID] int not null constraint [DF_yaf_MessageHistory_MessageHistoryID] default (0);
            alter table [yaf_Message] alter column [ExternalMessageId] nvarchar(50) null;
            alter table [yaf_MessageHistory] alter column [IP] nvarchar(15) not null;
            alter table [yaf_User] alter column [SuspendedReason] ntext null;
            """);

        await DropDefaultAsync(database, "User", "Culture");
        await database.ScalarAsync("alter table [yaf_User] alter column [Culture] varchar(5) null");
        await database.ScalarAsync("delete from [yaf_EventLog]; alter table [yaf_EventLog] alter column [UserID] int not null");

        await UpgradeWithFirstRequestAsync(database);

        foreach (var (table, column) in added)
        {
            (await ColumnAsync(database, table, column)).Should().NotBeNull($"the upgrade adds {table}.{column}");
        }

        (await ColumnAsync(database, "Board", "BoardUID")).Should().BeNull();
        (await ColumnAsync(database, "TopicReadTracking", "TrackingID")).Should().BeNull();
        (await ColumnAsync(database, "MessageHistory", "MessageHistoryID")).Should().BeNull();
        (await ColumnAsync(database, "Message", "ExternalMessageId")).Should().Be("nvarchar 255 YES");
        (await ColumnAsync(database, "MessageHistory", "IP")).Should().Be("nvarchar 39 NO");
        (await ColumnAsync(database, "User", "SuspendedReason")).Should().Be("nvarchar -1 YES");
        (await ColumnAsync(database, "User", "Culture")).Should().Be("nvarchar 10 YES");
        (await ColumnAsync(database, "EventLog", "UserID")).Should().Be("int  YES");
    }

    /// <summary>
    /// The flags of the first versions were columns of their own, all of them are kept. The profiles are moved to the
    /// identity users.
    /// </summary>
    [TestCase("0.9.9")]
    [TestCase("1.0.2")]
    public async Task FlagsAndProfilesOfTheFirstVersionsAsync(string version)
    {
        await using var database = await TestDatabase.RestoreAsync(ForumRelease.Get(version), DatabaseType.SqlServer);

        await UpgradeWithFirstRequestAsync(database);

        async Task<string[]> List(string sql) =>
            [.. (await database.QueryAsync(sql)).Select(row => string.Join(" ", row))];

        // admin 1 (with upload 64 and download 128, see Migration82), guest 2, start 4, moderator 8
        (await List("select [Name], [Flags] from [yaf_Group] order by [GroupID]"))
            .Should().Equal("Administration 193", "Guest 2", "Member 4", "Moderators 8");

        (await List("select [Name], [Flags] & 511 from [yaf_AccessMask] order by [AccessMaskID]")).Should().Equal(
            "Admin Access Mask 511",
            "Moderator Access Mask 487",
            "Member Access Mask 423",
            "Read Only Access Mask 1");

        (await List("select [Name], [Flags] from [yaf_Rank] order by [RankID]"))
            .Should().Equal("Administration 0", "Guest 0", "Newbie 3", "Member 2", "Advanced Member 2");

        // locked 1, hidden 2 (all forums of an old version, see Migration1005), test 4, moderated 8
        (await List("select [Name], [Flags] from [yaf_Forum] order by [ForumID]"))
            .Should().Equal("Test Forum 6", "Moderated Forum 11");

        (await List("select [Topic], [Flags] & 1 from [yaf_Topic] order by [TopicID]"))
            .Should().Equal("Topic from the old version 0", "Locked & old topic 1", "Waiting topic 0");

        // approved (16), the format (1, 2, 4), not deleted (8) or reported (128)
        (await List("select [Flags] & ~7 from [yaf_Message] order by [MessageID]")).Should().Equal("16", "16", "16", "0");

        // host admin 1, approved 2, guest 4
        (await List("select [Name], [Flags] from [yaf_User] order by [Name]")).Should().Equal(
            "Guest 6",
            "NoMailUser 2",
            "SecondLogin 2",
            "UpgradeAdmin 3",
            "UpgradeUser 2",
            "WaitingUser 0");

        // the users with an e-mail address get an account, two users with the same address share it
        (await List(
                """
                select u.[Name], a.[UserName], a.[EmailConfirmed], a.[IsApproved] from [yaf_User] u
                join [yaf_AspNetUsers] a on a.[Id] = u.[ProviderUserKey] order by u.[Name]
                """))
            .Select(user => user.Split(' ')[0] + " " + user.Split(' ')[1]).Should().Equal(
                "SecondLogin UpgradeUser",
                "UpgradeAdmin UpgradeAdmin",
                "UpgradeUser UpgradeUser",
                "WaitingUser WaitingUser");

        (await List(
                """
                select [Profile_RealName], [Profile_Occupation], [Profile_Location], [Profile_Homepage], [Profile_Interests],
                [Profile_Blog], [Profile_Gender] from [yaf_AspNetUsers] where [UserName] = 'UpgradeUser'
                """))
            .Should().Equal(
                "Real Name Occupation Location https://example.com/home Interests https://example.com/blog 1");

        (await List("select [Body] from [yaf_PrivateMessage]"))
            .Should().ContainSingle().Which.Should().Contain("A private message before the upgrade.");

        // a setting can be longer than the 400 characters of the first versions
        (await ColumnAsync(database, "Registry", "Value")).Should().Be("nvarchar -1 YES");
    }

    private async static Task TurnBackTo300Async(TestDatabase database)
    {
        // the columns and tables of the versions 81 - 93
        var flag = database.Type switch
        {
            DatabaseType.SqlServer => "bit not null default 0",
            DatabaseType.PostgreSQL => "boolean not null default false",
            DatabaseType.MySql => "tinyint(1) not null default 0",
            _ => "integer not null default 0"
        };

        await DropDefaultAsync(database, "Category", "Flags");
        await DropDefaultAsync(database, "ProfileDefinition", "ShowOnRegisterPage");

        string[] statements =
        [
            "alter table [yaf_Category] drop column [Flags]",
            "alter table [yaf_ProfileDefinition] drop column [ShowOnRegisterPage]",
            "alter table [yaf_Active] drop column [UserAgent]",
            $"alter table [yaf_User] add [DarkMode] {flag}",
            $"alter table [yaf_ActiveAccess] add [UploadAccess] {flag}",
            $"alter table [yaf_ActiveAccess] add [DownloadAccess] {flag}",
            "create table [yaf_FavoriteTopic] ([ID] int not null)",
            "drop table [yaf_PrivateMessage]",
            // the table had no primary key
            "drop table [yaf_TopicTag]",
            """
            create table [yaf_TopicTag] ([TagID] int not null, [TopicID] int not null,
            constraint [FK_yaf_TopicTag_yaf_Tag_TagID] foreign key ([TagID]) references [yaf_Tag] ([TagID]),
            constraint [FK_yaf_TopicTag_yaf_Topic_TopicID] foreign key ([TopicID]) references [yaf_Topic] ([TopicID]))
            """,
            "create index [idx_topictag_topicid] on [yaf_TopicTag] ([TopicID])",
            "insert into [yaf_Tag] ([TagName], [BoardID]) values ('old tag', 1)",
            "insert into [yaf_TopicTag] ([TagID], [TopicID]) select max([TagID]), (select min([TopicID]) from [yaf_Topic]) from [yaf_Tag]",
            // both names of the role of the members with a member, a user without roles
            "delete from [yaf_AspNetUserRoles]",
            "delete from [yaf_AspNetRoles] where [Name] in ('Registered', 'Registered Users')",
            "insert into [yaf_AspNetRoles] ([Id], [Name]) values ('300-1', 'Registered'), ('300-2', 'Registered Users')",
            "insert into [yaf_AspNetUserRoles] ([UserId], [RoleId]) select [Id], '300-1' from [yaf_AspNetUsers] where [UserName] = 'UpgradeAdmin'",
            "update [yaf_User] set [LanguageFile] = 'german-du.xml' where [Name] = 'UpgradeUser'",
            "update [yaf_Registry] set [Value] = '80' where [Name] = 'version'"
        ];

        foreach (var statement in statements)
        {
            await database.ScalarAsync(statement);
        }

        switch (database.Type)
        {
            case DatabaseType.SqlServer:
                foreach (var (table, column) in VarcharColumns)
                {
                    await database.ScalarAsync($"alter table [yaf_{table}] alter column [{column}] varchar(max) null");
                }

                break;
            case DatabaseType.Sqlite:
                // the same tag twice
                await database.ScalarAsync(
                    "insert into [yaf_TopicTag] ([TagID], [TopicID]) select [TagID], [TopicID] from [yaf_TopicTag]");

                await database.ScalarAsync(
                    "pragma writable_schema = on;"
                    + string.Concat(
                        VarcharColumns.Select(
                            c => $"update sqlite_master set sql = replace(sql, '\"{c.Column}\" NVARCHAR(1000000)', '\"{c.Column}\" VARCHAR(1000000)') where type = 'table' and name = 'yaf_{c.Table}';"))
                    + "pragma writable_schema = reset;");

                break;
        }
    }

    /// <summary>
    /// Deletes the default of a column, SQL Server does not delete or change the column with it.
    /// </summary>
    private async static Task DropDefaultAsync(TestDatabase database, string table, string column)
    {
        if (database.Type != DatabaseType.SqlServer)
        {
            return;
        }

        var name = await database.ScalarAsync(
            $"""
             select d.name from sys.default_constraints d
             join sys.columns c on c.object_id = d.parent_object_id and c.column_id = d.parent_column_id
             where d.parent_object_id = object_id('yaf_{table}') and c.name = '{column}'
             """);

        if (name != null)
        {
            await database.ScalarAsync($"alter table [yaf_{table}] drop constraint [{name}]");
        }
    }

    /// <summary>
    /// Gets the type, the length and if NULL is allowed of a column (SQL Server), null without the column.
    /// </summary>
    private async static Task<string> ColumnAsync(TestDatabase database, string table, string column)
    {
        return (string)await database.ScalarAsync(
            $"""
             select concat(DATA_TYPE, ' ', CHARACTER_MAXIMUM_LENGTH, ' ', IS_NULLABLE) from INFORMATION_SCHEMA.COLUMNS
             where TABLE_NAME = 'yaf_{table}' and COLUMN_NAME = '{column}'
             """);
    }
}
