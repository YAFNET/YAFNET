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
/// <param name="raiseEvent">The event raiser.</param>
/// <param name="access">The database access.</param>
/// <param name="httpContextAccessor">The http context accessor.</param>
/// <param name="migration80">Gets the migration of the version 8.0 (only created when it is needed).</param>
/// <param name="membershipMigration">Gets the membership migration.</param>
/// <param name="migration81">Gets the migration of the version 8.1 (only created when it is needed).</param>
/// <param name="migration82">Gets the migration of the version 8.2 (only created when it is needed).</param>
/// <param name="aspNetUsersHelper">Gets the asp net users helper.</param>
/// <param name="aspNetRolesHelper">Gets the asp net roles helper.</param>
/// <param name="migration30">Gets the migration of the version 3.0 (only created when it is needed).</param>
/// <param name="dataCache">The data cache.</param>
/// <param name="boardInfo">The board info.</param>
/// <param name="currentBoardSettings">The current board settings.</param>
/// <param name="logger">The logger.</param>
/// <param name="aspNetRoleManager">Gets the asp net role manager.</param>
/// <param name="aspNetUsersManager">Gets the asp net users manager.</param>
/// <param name="migration84">Gets the migration of the version 8.4 (only created when it is needed).</param>
/// <param name="migration85">Gets the migration of the version 8.5 (only created when it is needed).</param>
/// <param name="migration86">Gets the migration of the version 8.6 (only created when it is needed).</param>
/// <param name="migration87">Gets the migration of the version 8.7 (only created when it is needed).</param>
/// <param name="dataImporter">Gets the data importer.</param>
/// <param name="boardFolders">The board folders.</param>
/// <param name="webHostEnvironment">The web host environment.</param>
/// <param name="registryRepository">The registry repository.</param>
/// <param name="userRepository">The user repository.</param>
/// <param name="topicRepository">The topic repository.</param>
/// <param name="boardRepository">The board repository.</param>
/// <param name="attachmentRepository">The attachment repository.</param>
/// <param name="messageRepository">The message repository.</param>
public class UpgradeService(
    IRaiseEvent raiseEvent,
    IDbAccess access,
    IHttpContextAccessor httpContextAccessor,
    Func<Migration80> migration80,
    Func<MembershipMigration> membershipMigration,
    Func<Migration81> migration81,
    Func<Migration82> migration82,
    Func<IAspNetUsersHelper> aspNetUsersHelper,
    Func<IAspNetRolesHelper> aspNetRolesHelper,
    Func<Migration30> migration30,
    IDataCache dataCache,
    BoardInfo boardInfo,
    CurrentBoardSettings currentBoardSettings,
    ILogger<UpgradeService> logger,
    Func<IAspNetRoleManager> aspNetRoleManager,
    Func<AspNetUsersManager> aspNetUsersManager,
    Func<Migration84> migration84,
    Func<Migration85> migration85,
    Func<Migration86> migration86,
    Func<Migration87> migration87,
    Func<IDataImporter> dataImporter,
    BoardFolders boardFolders,
    IWebHostEnvironment webHostEnvironment,
    IRepository<Registry> registryRepository,
    IRepository<User> userRepository,
    IRepository<Topic> topicRepository,
    IRepository<Board> boardRepository,
    IRepository<Attachment> attachmentRepository,
    IRepository<Message> messageRepository)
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
    /// Upgrades the database to the current version. The errors of single upgrade steps are logged at the end.
    /// </summary>
    /// <returns>
    /// Always <see langword="true"/>, a failed migration is thrown.
    /// </returns>
    public async Task<bool> UpgradeAsync()
    {
        this.CreateTablesIfNotExists();

        var prevVersion = registryRepository.GetDbVersion();

        // Check if BaseUrlMask is set and if not automatically write it
        if (!await registryRepository.ExistsAsync(r => r.Name == "baseurlmask"))
        {
            registryRepository.Save(
                "baseurlmask",
                httpContextAccessor.HttpContext?.Request.BaseUrl());
        }

        // 1.x: the passwords of the users, Migration81 drops the column before Migration30 creates the identity users
        var legacyPasswords = prevVersion < 30 && this.DbAccess.Execute(db => db.ColumnExists<User>("Password"))
                                  ? this.DbAccess.Execute(
                                      db => db.Dictionary<int, string>(
                                          $"SELECT UserID, Password FROM {db.GetDialect().QuoteTable<User>()}"))
                                  : [];

        // the errors of the upgrade steps, logged when the database is upgraded (the event log and the board
        // settings of an old database can not be read or written before)
        var errors = new List<Exception>();

        if (prevVersion < 80)
        {
            await migration80().MigrateDatabaseAsync(this.DbAccess);

            // Upgrade to ASP.NET Identity: the users and roles of the membership providers
            await membershipMigration().MigrateDatabaseAsync(this.DbAccess);

            this.MigrateAttachments(errors);

            // Delete old registry Settings
            registryRepository.DeleteLegacy();

            // update default points from 0 to 1
            await userRepository.UpdateOnlyAsync(() => new User { Points = 1 }, u => u.Points == 0);
        }

        if (prevVersion < 81)
        {
            await migration81().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 82)
        {
            await migration82().MigrateDatabaseAsync(this.DbAccess);
        }

        await this.MigratePre40Async(prevVersion);

        this.Migrate(prevVersion);

        // the user manager reads the board settings, so these steps run when the tables have all their columns
        await this.RenameRegisteredRoleAsync();

        if (prevVersion is >= 80 and <= 84)
        {
            var users = aspNetUsersHelper().GetAllUsers();

            foreach (var user in users)
            {
                var roles = await aspNetRolesHelper().GetRolesForUserAsync(user);

                // the user can be a member of another board, a login without a forum user gets its roles with the forum user
                var yafUser = await aspNetUsersHelper().GetUserFromProviderUserKeyAsync(user.Id, false);

                if (yafUser != null && roles.NullOrEmpty())
                {
                    // FIX initial roles (if any) for this user
                    await aspNetRolesHelper().SetupUserRolesAsync(yafUser.BoardID, user);
                }
            }
        }

        // 1.x: these steps use the models of the current version (the users and roles of ASP.NET Identity, the
        // boards, the topics), so they run when the tables have all their columns
        if (prevVersion < 30)
        {
            // the users of the forum tables (1.x before the membership provider) get an identity user
            var legacyMigration = migration30();

            legacyMigration.LegacyPasswords = legacyPasswords;

            await legacyMigration.MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 42)
        {
            // un-html encode all topic subject names...
            topicRepository.UnEncodeAllTopicsSubjects(HttpUtility.HtmlDecode);
        }

        await this.AddOrUpdateExtensionsAsync();

        await this.ForceMissingSearchIndexesAsync();

        dataCache.Remove(Constants.Cache.Version);

        registryRepository.Save("version", boardInfo.AppVersion.ToString());

        // the migrations read the board settings, the cached settings are the ones from before the upgrade
        currentBoardSettings.Reset();

        logger.ForumUpgraded(boardInfo.AppVersionName);

        errors.ForEach(error => logger.Log(null, this, error));

        return true;
    }

    /// <summary>
    /// Migrate DB to latest Version.
    /// </summary>
    /// <param name="prevVersion">The previous version.</param>
    private void Migrate(int prevVersion)
    {
        // the descriptions of the migrations fit into the migration table (MySQL)
        this.DbAccess.Execute(db => MigrationLogTable.Prepare(db));

        if (prevVersion < 1000)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1000));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1001)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1001));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1002)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1002));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1003)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1003));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1004)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1004));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1005)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1005));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1006)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1006));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1007)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1007));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1008)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1008));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1009)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1009));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1010)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1010));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1011)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1011));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 1012)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration1012));

            migrator.Run(throwIfError: true);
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
        var roles = aspNetRoleManager();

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

        var users = aspNetUsersManager();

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
            await migration84().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 85)
        {
            await migration85().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 86)
        {
            await migration86().MigrateDatabaseAsync(this.DbAccess);
        }

        // Execute before 87
        if (prevVersion < 89)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration89));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 87)
        {
            await migration87().MigrateDatabaseAsync(this.DbAccess);
        }

        if (prevVersion < 91)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration91));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 92)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration92));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 93)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration93));

            migrator.Run(throwIfError: true);
        }

        if (prevVersion < 94)
        {
            var migrator = new Migrator(this.DbAccess.Database, typeof(Migration94));

            migrator.Run(throwIfError: true);
        }
    }

    /// <summary>
    /// Forces a new search index for the boards that have none yet (the search index task creates it). It is a
    /// setting of the board: older versions saved it without a board, where it was never read.
    /// </summary>
    /// <returns>A Task representing the asynchronous operation.</returns>
    private async Task ForceMissingSearchIndexesAsync()
    {
        var registry = registryRepository;

        await registry.DeleteAsync(r => r.Name.ToLower() == "forceupdatesearchindex" && r.BoardID == null);

        var boardIds = await boardRepository.GetAllBoardIdsAsync();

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
        var boardIds = await boardRepository.GetAllBoardIdsAsync();

        // Upgrade all Boards
        foreach (var boardId in boardIds)
        {
            this.RaiseEvent.Raise(new ImportStaticDataEvent(boardId));

            // load default bbcode if available...
            await using (var stream = this.OpenResource(BbcodeImport))
            {
                if (stream != null)
                {
                    await dataImporter().BBCodeExtensionImportAsync(boardId, stream, true);
                }
            }

            // load default spam word if available...
            await using (var stream = this.OpenResource(SpamWordsImport))
            {
                if (stream != null)
                {
                    dataImporter().SpamWordsImport(boardId, stream);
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
        var fullFile = Path.Combine(boardInfo.WebRootPath, boardFolders.Resources, file);

        return File.Exists(fullFile) ? File.OpenRead(fullFile) : null;
    }

    /// <summary>
    /// Create missing tables
    /// </summary>
    private void CreateTablesIfNotExists()
    {
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Board>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Rank>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<User>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Category>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Forum>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Topic>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Message>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Thanks>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Buddy>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserAlbum>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserAlbumImage>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Active>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ActiveAccess>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Activity>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<AdminPageUserAccess>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Group>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<BannedIP>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<BannedName>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<BannedEmail>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<BannedUserAgent>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<BannedCountry>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<CheckEmail>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Poll>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Choice>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<PollVote>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<AccessMask>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ForumAccess>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<MessageHistory>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<MessageReported>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<MessageReportedAudit>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<PrivateMessage>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<WatchForum>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<WatchTopic>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Attachment>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserGroup>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserForum>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ReplaceWords>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<SpamWords>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Registry>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<EventLog>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<BBCode>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Medal>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<GroupMedal>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserMedal>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Achievement>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserAchievement>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Draft>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Bookmark>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserWarning>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<UserNote>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<CannedReply>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ModerationAction>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<SettingsVersion>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<SettingsChange>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<MailQueue>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ScheduledTopic>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<TopicEvent>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<EventAttendee>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<IgnoreUser>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<TopicReadTracking>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ForumReadTracking>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ReputationVote>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<Tag>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<TopicTag>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ProfileDefinition>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<ProfileCustom>());
        this.DbAccess.Execute(db => db.CreateTableIfNotExists<DeviceSubscription>());
    }

    /// <summary>
    /// Adds the attachments of the messages (of version 1.x and 2.x) as [attach] codes to the messages,
    /// and renames their files.
    /// </summary>
    /// <param name="errors">The files that could not be renamed, e.g. missing files.</param>
    private void MigrateAttachments(List<Exception> errors)
    {
        // attempt to run the migration code...
        var messages = attachmentRepository.GetMessageAttachments().DistinctBy(x => x.ID).ToList();

        if (messages.NullOrEmpty())
        {
            return;
        }

        messages.ForEach(
            message =>
                {
                    var attachments = attachmentRepository.Get(a => a.MessageID == message.ID);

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
                                    var webRootPath = webHostEnvironment.WebRootPath;

                                    var oldFilePath = Path.Combine(
                                        webRootPath,
                                        boardFolders.Uploads,
                                        $"{attach.MessageID}.{attach.FileName}.yafupload");

                                    var newFilePath = Path.Combine(
                                        webRootPath,
                                        boardFolders.Uploads,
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

                                attachmentRepository.Update(attach);
                            });

                    // Update Message
                    messageRepository.UpdateOnly(
                        () => new Message { MessageText = updatedMessage.ToString() },
                        m => m.ID == message.ID);
                });
    }
}