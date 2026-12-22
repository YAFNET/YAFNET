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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using YAF.Core.Logger;
using YAF.Core.Migrations;

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

using YAF.Core.Identity;
using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
///     Upgrades the database of an older version: creates missing tables, runs the migrations, updates the
///     BB code extensions and spam words and saves the new version.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="UpgradeService"/> class.
/// </remarks>
/// <param name="serviceLocator">
/// The service locator.
/// </param>
/// <param name="raiseEvent">
/// The event raiser.
/// </param>
/// <param name="access">
/// The database access.
/// </param>
public class UpgradeService(IServiceLocator serviceLocator, IRaiseEvent raiseEvent, IDbAccess access) : IHaveServiceLocator
{
    /// <summary>
    ///     The BBCode extensions import xml file.
    /// </summary>
    private const string BbcodeImport = "BBCodeExtensions.xml";

    /// <summary>
    ///     The Spam Words list import xml file.
    /// </summary>
    private const string SpamWordsImport = "SpamWords.xml";

    /// <summary>
    ///     Gets or sets the event raiser.
    /// </summary>
    public IRaiseEvent RaiseEvent { get; set; } = raiseEvent;

    /// <summary>
    /// Gets or sets the database access.
    /// </summary>
    /// <value>
    /// The database access.
    /// </value>
    public IDbAccess DbAccess { get; set; } = access;

    /// <summary>
    ///     Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; } = serviceLocator;

    /// <summary>
    /// Upgrades the database to the current version. The errors of single upgrade steps are logged at the end.
    /// </summary>
    /// <returns>
    /// Always <see langword="true"/>, a failed migration is thrown.
    /// </returns>
    public async Task<bool> UpgradeAsync()
    {
        this.CreateTablesIfNotExists();

        var prevVersion = this.GetRepository<Registry>().GetDbVersion();

        // Check if BaseUrlMask is set and if not automatically write it
        if (!await this.GetRepository<Registry>().ExistsAsync(r => r.Name == "baseurlmask"))
        {
            this.GetRepository<Registry>().Save(
                "baseurlmask",
                this.Get<IHttpContextAccessor>().HttpContext?.Request.BaseUrl());
        }

        // 1.x: the passwords of the users, Migration81 drops the column before Migration30 creates the identity users
        var legacyPasswords = prevVersion < 30 && this.DbAccess.Execute(db => db.Connection.ColumnExists<User>("Password"))
                                  ? this.DbAccess.Execute(
                                      db => db.Connection.Dictionary<int, string>(
                                          $"SELECT UserID, Password FROM {db.Connection.GetQuotedTableName<User>()}"))
                                  : [];

        // the errors of the upgrade steps, logged when the database is upgraded (the event log and the board
        // settings of an old database can not be read or written before)
        var errors = new List<Exception>();

        if (prevVersion < 80)
        {
            await this.Get<Migration80>().MigrateDatabaseAsync(this.DbAccess);

            // Upgrade to ASP.NET Identity: the users and roles of the membership providers
            await this.Get<MembershipMigration>().MigrateDatabaseAsync(this.DbAccess);

            this.MigrateAttachments(errors);

            // Delete old registry Settings
            this.GetRepository<Registry>().DeleteLegacy();

            // update default points from 0 to 1
            await this.GetRepository<User>().UpdateOnlyAsync(() => new User { Points = 1 }, u => u.Points == 0);
        }

        if (prevVersion < 81)
        {
            await this.Get<Migration81>().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 82)
        {
            await this.Get<Migration82>().MigrateDatabaseAsync(this.DbAccess);
        }

        await this.RenameRegisteredRoleAsync();

        if (prevVersion is >= 80 and <= 84)
        {
            var users = this.Get<IAspNetUsersHelper>().GetAllUsers();

            foreach (var user in users)
            {
                var roles = await this.Get<IAspNetRolesHelper>().GetRolesForUserAsync(user);

                var yafUser = await this.Get<IAspNetUsersHelper>().GetUserFromProviderUserKeyAsync(user.Id);

                if (roles.NullOrEmpty())
                {
                    // FIX initial roles (if any) for this user
                    await this.Get<IAspNetRolesHelper>().SetupUserRolesAsync(yafUser.BoardID, user);
                }
            }
        }

        await this.MigratePre40Async(prevVersion);

        this.Migrate(prevVersion);

        // 1.x: these steps use the models of the current version (the users and roles of ASP.NET Identity, the
        // boards, the topics), so they run when the tables have all their columns
        if (prevVersion < 30)
        {
            // the users of the forum tables (1.x before the membership provider) get an identity user
            var migration30 = this.Get<Migration30>();

            migration30.LegacyPasswords = legacyPasswords;

            await migration30.MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 42)
        {
            // un-html encode all topic subject names...
            this.GetRepository<Topic>().UnEncodeAllTopicsSubjects(HttpUtility.HtmlDecode);
        }

        await this.AddOrUpdateExtensionsAsync();

        await this.ForceMissingSearchIndexesAsync();

        this.Get<IDataCache>().Remove(Constants.Cache.Version);

        this.GetRepository<Registry>().Save("version", this.Get<BoardInfo>().AppVersion.ToString());

        // the migrations read the board settings, the cached settings are the ones from before the upgrade
        this.Get<CurrentBoardSettings>().Reset();

        this.Get<ILogger<UpgradeService>>().ForumUpgraded(this.Get<BoardInfo>().AppVersionName);

        errors.ForEach(error => this.Get<ILogger<UpgradeService>>().Log(null, this, error));

        return true;
    }

    /// <summary>
    /// Migrate DB to latest Version.
    /// </summary>
    /// <param name="prevVersion">The previous version.</param>
    private void Migrate(int prevVersion)
    {
        // the descriptions of the migrations fit into the migration table (MySQL)
        this.DbAccess.Execute(dbCommand => MigrationLogTable.Prepare(dbCommand.Connection));

        if (prevVersion < 1000)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1000));

            migrator.Run();
        }

        if (prevVersion < 1001)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1001));

            migrator.Run();
        }

        if (prevVersion < 1002)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1002));

            migrator.Run();
        }

        if (prevVersion < 1003)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1003));

            migrator.Run();
        }

        if (prevVersion < 1004)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1004));

            migrator.Run();
        }

        if (prevVersion < 1005)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1005));

            migrator.Run();
        }

        if (prevVersion < 1006)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1006));

            migrator.Run();
        }

        if (prevVersion < 1007)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1007));

            migrator.Run();
        }

        if (prevVersion < 1008)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1008));

            migrator.Run();
        }

        if (prevVersion < 1009)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration1009));

            migrator.Run();
        }
    }

    /// <summary>
    /// Renames the "Registered" role (of older versions and boards created with the admin page) to
    /// "Registered Users", the name of the member group. If both roles exist the members are moved
    /// to "Registered Users" and "Registered" is deleted.
    /// </summary>
    /// <returns>A Task representing the asynchronous operation.</returns>
    private async Task RenameRegisteredRoleAsync()
    {
        var roles = this.Get<IAspNetRoleManager>();

        var registeredRole = await roles.FindByRoleNameAsync("Registered");

        if (registeredRole == null)
        {
            return;
        }

        var registeredUsersRole = await roles.FindByRoleNameAsync("Registered Users");

        if (registeredUsersRole == null)
        {
            await roles.RenameRoleAsync(registeredRole, "Registered Users");

            return;
        }

        var users = this.Get<AspNetUsersManager>();

        foreach (var user in await users.GetUsersInRoleAsync(registeredRole.Name))
        {
            if (!await users.IsInRoleAsync(user, registeredUsersRole.Name))
            {
                await users.AddToRoleAsync(user, registeredUsersRole.Name);
            }

            await users.RemoveFromRoleAsync(user, registeredRole.Name);
        }

        await roles.DeleteRoleAsync(registeredRole);
    }

    /// <summary>
    /// Run all pre YAF.NET 4.0.0 DB Migrations
    /// </summary>
    /// <param name="prevVersion">The previous version.</param>
    /// <returns>A Task representing the asynchronous operation.</returns>
    private async Task MigratePre40Async(int prevVersion)
    {
        if (prevVersion < 84)
        {
            await this.Get<Migration84>().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 85)
        {
            await this.Get<Migration85>().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 86)
        {
            await this.Get<Migration86>().MigrateDatabaseAsync(this.DbAccess);
        }

        // Execute before 87
        if (prevVersion < 89)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration89));

            migrator.Run();
        }

        if (prevVersion < 87)
        {
            await this.Get<Migration87>().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 91)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration91));

            migrator.Run();
        }

        if (prevVersion < 92)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration92));

            migrator.Run();
        }

        if (prevVersion < 93)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration93));

            migrator.Run();
        }

        if (prevVersion < 94)
        {
            var migrator = new Migrator(this.DbAccess.ResolveDbFactory(), typeof(Migration94));

            migrator.Run();
        }
    }

    /// <summary>
    /// Forces a new search index for the boards that have none yet (the search index task creates it). It is a
    /// setting of the board: older versions saved it without a board, where it was never read.
    /// </summary>
    /// <returns>A Task representing the asynchronous operation.</returns>
    private async Task ForceMissingSearchIndexesAsync()
    {
        var registry = this.GetRepository<Registry>();

        await registry.DeleteAsync(r => r.Name.ToLower() == "forceupdatesearchindex" && r.BoardID == null);

        var boardIds = await this.GetRepository<Board>().GetAllBoardIdsAsync();

        boardIds.Where(
            boardId => !registry.List(boardId).Exists(
                r => r.Name.Equals("lastsearchindexupdated", StringComparison.OrdinalIgnoreCase)
                     && r.Value.IsSet())).ForEach(
            boardId => registry.Save("forceupdatesearchindex", "1", boardId));
    }

    /// <summary>
    ///    Add or Update BBCode Extensions and Spam Words
    /// </summary>
    private async Task AddOrUpdateExtensionsAsync()
    {
        // get all boards...
        var boardIds = await this.GetRepository<Board>().GetAllBoardIdsAsync();

        // Upgrade all Boards
        foreach (var boardId in boardIds)
        {
            this.Get<IRaiseEvent>().Raise(new ImportStaticDataEvent(boardId));

            // load default bbcode if available...
            await using (var stream = this.OpenResource(BbcodeImport))
            {
                if (stream != null)
                {
                    await this.Get<IDataImporter>().BBCodeExtensionImportAsync(boardId, stream, true);
                }
            }

            // load default spam word if available...
            await using (var stream = this.OpenResource(SpamWordsImport))
            {
                if (stream != null)
                {
                    this.Get<IDataImporter>().SpamWordsImport(boardId, stream);
                }
            }
        }
    }

    /// <summary>
    /// Opens a file of the resources folder.
    /// </summary>
    /// <param name="file">The file name.</param>
    /// <returns>The stream, or <see langword="null"/> if the file does not exist.</returns>
    private FileStream OpenResource(string file)
    {
        var fullFile = Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Resources, file);

        return File.Exists(fullFile) ? File.OpenRead(fullFile) : null;
    }

    /// <summary>
    /// Create missing tables
    /// </summary>
    private void CreateTablesIfNotExists()
    {
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Board>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Rank>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<User>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Category>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Forum>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Topic>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Message>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Thanks>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Buddy>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserAlbum>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserAlbumImage>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Active>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ActiveAccess>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Activity>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<AdminPageUserAccess>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Group>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<BannedIP>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<BannedName>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<BannedEmail>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<BannedUserAgent>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<BannedCountry>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<CheckEmail>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Poll>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Choice>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<PollVote>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<AccessMask>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ForumAccess>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<MessageHistory>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<MessageReported>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<MessageReportedAudit>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<PrivateMessage>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<WatchForum>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<WatchTopic>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Attachment>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserGroup>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserForum>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ReplaceWords>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<SpamWords>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Registry>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<EventLog>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<BBCode>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Medal>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<GroupMedal>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserMedal>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Achievement>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserAchievement>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Draft>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Bookmark>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserWarning>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<UserNote>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<CannedReply>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ModerationAction>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<SettingsVersion>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<SettingsChange>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<MailQueue>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ScheduledTopic>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<TopicEvent>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<EventAttendee>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<IgnoreUser>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<TopicReadTracking>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ForumReadTracking>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ReputationVote>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<Tag>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<TopicTag>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ProfileDefinition>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<ProfileCustom>());
        this.DbAccess.Execute(db => db.Connection.CreateTableIfNotExists<DeviceSubscription>());
    }

    /// <summary>
    /// Adds the attachments of the messages (of version 1.x and 2.x) as [attach] codes to the messages,
    /// and renames their files.
    /// </summary>
    /// <param name="errors">The files that could not be renamed, e.g. missing files.</param>
    private void MigrateAttachments(List<Exception> errors)
    {
        // attempt to run the migration code...
        var messages = this.GetRepository<Attachment>().GetMessageAttachments().DistinctBy(x => x.ID).ToList();

        if (messages.NullOrEmpty())
        {
            return;
        }

        messages.ForEach(
            message =>
                {
                    var attachments = this.GetRepository<Attachment>().Get(a => a.MessageID == message.ID);

                    var updatedMessage = new StringBuilder();

                    updatedMessage.Append(message.MessageText);

                    attachments.ForEach(
                        attach =>
                            {
                                updatedMessage.AppendFormat(" [ATTACH]{0}[/Attach] ", attach.ID);

                                attach.UserID = message.UserID;

                                // Rename filename
                                if (attach.FileData == null)
                                {
                                    var webRootPath = this.Get<IWebHostEnvironment>().WebRootPath;

                                    var oldFilePath = Path.Combine(
                                        webRootPath,
                                        this.Get<BoardFolders>().Uploads,
                                        $"{attach.MessageID}.{attach.FileName}.yafupload");

                                    var newFilePath = Path.Combine(
                                        webRootPath,
                                        this.Get<BoardFolders>().Uploads,
                                        $"u{message.UserID}-{attach.ID}.{attach.FileName}.yafupload");

                                    try
                                    {
                                        File.Move(oldFilePath, newFilePath);
                                    }
                                    catch (Exception ex)
                                    {
                                        errors.Add(ex);
                                    }
                                }

                                attach.MessageID = 0;

                                this.GetRepository<Attachment>().Update(attach);
                            });

                    // Update Message
                    this.GetRepository<Message>().UpdateOnly(
                        () => new Message { MessageText = updatedMessage.ToString() },
                        m => m.ID == message.ID);
                });
    }
}