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

using System.Threading.Tasks;

using YAF.Core.Migrations;

namespace YAF.Core.Services;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

using System;
using System.IO;
using System.Linq;

using YAF.Configuration;
using YAF.Core.Context;
using YAF.Core.Helpers;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
///     Installs the forum: creates the database tables and views, the first board with its admin and the
///     default BB code extensions and spam words.
/// </summary>
/// <param name="raiseEvent">The event raiser.</param>
/// <param name="access">The database access.</param>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="httpContextAccessor">The http context accessor.</param>
/// <param name="boardSettingsService">The board settings service.</param>
/// <param name="boardInfo">The board info.</param>
/// <param name="webHostEnvironment">The web host environment.</param>
/// <param name="boardFolders">The board folders.</param>
/// <param name="dataImporter">Gets the data importer.</param>
/// <param name="aspNetUsersHelper">Gets the asp net users helper.</param>
/// <param name="aspNetRolesHelper">Gets the asp net roles helper.</param>
/// <param name="boardRepository">The board repository.</param>
/// <param name="registryRepository">The registry repository.</param>
public class InstallService(
    IRaiseEvent raiseEvent,
    IDbAccess access,
    BoardContext boardContext,
    IHttpContextAccessor httpContextAccessor,
    BoardSettingsService boardSettingsService,
    BoardInfo boardInfo,
    IWebHostEnvironment webHostEnvironment,
    BoardFolders boardFolders,
    Func<IDataImporter> dataImporter,
    Func<IAspNetUsersHelper> aspNetUsersHelper,
    Func<IAspNetRolesHelper> aspNetRolesHelper,
    IRepository<Board> boardRepository,
    IRepository<Registry> registryRepository)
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
    ///     Gets a value indicating whether the forum is installed (the board table exists and has a board).
    /// </summary>
    public bool IsForumInstalled => boardRepository.TableExists() && boardRepository.Exists(b => b.ID > 0);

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
    /// Creates the first board: saves the registry settings, creates the board with its admin, the uploads folder
    /// and adds the BB code extensions and spam words.
    /// </summary>
    /// <param name="applicationId">
    /// The application Id.
    /// </param>
    /// <param name="forumName">
    /// The forum name.
    /// </param>
    /// <param name="forumDescription">
    /// Description of the board.
    /// </param>
    /// <param name="culture">
    /// The culture of the board (its language file is the language of the board, English if there is none).
    /// </param>
    /// <param name="forumEmail">
    /// The forum email.
    /// </param>
    /// <param name="forumLogo">
    /// The forum Logo.
    /// </param>
    /// <param name="forumBaseUrlMask">
    /// The forum base URL mask.
    /// </param>
    /// <param name="adminUserName">
    /// The admin username.
    /// </param>
    /// <param name="adminEmail">
    /// The admin email.
    /// </param>
    /// <param name="adminProviderUserKey">
    /// The id of the ASP.NET Identity user of the admin.
    /// </param>
    /// <returns>A task that completes when the board is created.</returns>
    public async Task InitializeForumAsync(
        Guid applicationId,
        string forumName,
        string forumDescription,
        string culture,
        string forumEmail,
        string forumLogo,
        string forumBaseUrlMask,
        string adminUserName,
        string adminEmail,
        string adminProviderUserKey)
    {
        ArgumentNullException.ThrowIfNull(forumName);
        ArgumentNullException.ThrowIfNull(forumEmail);
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(forumLogo);
        ArgumentNullException.ThrowIfNull(forumBaseUrlMask);
        ArgumentNullException.ThrowIfNull(adminUserName);
        ArgumentNullException.ThrowIfNull(adminEmail);
        ArgumentNullException.ThrowIfNull(adminProviderUserKey);

        var cult = StaticDataHelper.Cultures();

        var languageFromCulture = cult
            .FirstOrDefault(c => c.CultureTag == culture);

        var langFile = languageFromCulture != null ? languageFromCulture.CultureFile : "english.json";

        // -- initialize required 'registry' settings
        registryRepository.Save("applicationid", applicationId.ToString());

        if (forumEmail.IsSet())
        {
            registryRepository.Save("forumemail", forumEmail);
        }

        registryRepository.Save("forumlogo", forumLogo);
        registryRepository.Save("baseurlmask", forumBaseUrlMask);

        var boardId = await boardRepository.CreateAsync(
            forumName,
            forumDescription,
            forumEmail,
            culture,
            langFile,
            adminUserName,
            adminEmail,
            adminProviderUserKey,
            true,
            string.Empty,
            httpContextAccessor.HttpContext.GetUserRealIPAddress());

        // reload the board settings...
        boardContext.BoardSettings = boardSettingsService.LoadBoardSettings(boardId, null);

        this.CreateUploadsFolder();

        await this.AddExtensionsAsync(boardId);
    }

    /// <summary>
    /// Tests the connection to the database.
    /// </summary>
    /// <param name="exceptionMessage">
    /// The message of the error if the connection failed.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the connection works.
    /// </returns>
    public bool TestDatabaseConnection(out string exceptionMessage)
    {
        return this.DbAccess.TestConnection(out exceptionMessage);
    }

    /// <summary>
    /// Initializes or upgrades the database: runs the migrations, creates the views again and saves the version.
    /// </summary>
    /// <returns>
    /// Always <see langword="true"/>, an error is thrown.
    /// </returns>
    public bool InitializeDatabase()
    {
        // the descriptions of the migrations fit into the migration table (MySQL)
        this.DbAccess.Execute(db => MigrationLogTable.Prepare(db));

        var migrator = new Migrator(this.DbAccess.Database, typeof(Migration01));

        migrator.Run(throwIfError: true);

        // the views of a database that was already initialized (an install that is continued) are created again:
        // SQLite, MySQL and PostgreSQL failed with "view already exists" and the install could not be finished
        this.DbAccess.Execute(
            db =>
            {
                db.DropView<VAccess>();
                db.DropView<VAccessFull>();
                db.DropView<VaccessGroup>();
                db.DropView<VaccessNull>();
                db.DropView<VaccessUser>();

                return true;
            });

        // Create views
        this.DbAccess.Execute(db => this.DbAccess.Information.CreateViews(this.DbAccess, db));

        this.DbAccess.Execute(db => this.DbAccess.Information.CreateIndexViews(this.DbAccess, db));

        registryRepository.Save("version", boardInfo.AppVersion.ToString());

        return true;
    }

    /// <summary>
    /// Creates the uploads folder if not exist.
    /// </summary>
    private void CreateUploadsFolder()
    {
        var uploadFolder = Path.Combine(
            webHostEnvironment.WebRootPath,
            boardFolders.Uploads);

        if (!Directory.Exists(uploadFolder))
        {
            Directory.CreateDirectory(uploadFolder);
        }
    }

    /// <summary>
    ///    Add the BBCode Extensions and Spam Words to the new board.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    private async Task AddExtensionsAsync(int boardId)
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

    /// <summary>
    /// Creates the admin user (with the roles) and the forum, the last step of the install wizard.
    /// </summary>
    /// <param name="forumName">Name of the forum.</param>
    /// <param name="forumDescription">Description of the board.</param>
    /// <param name="culture">The culture.</param>
    /// <param name="forumEmail">The forum email address.</param>
    /// <param name="forumBaseUrlMask">The forum base URL mask.</param>
    /// <param name="userName">Name of the admin.</param>
    /// <param name="adminEmail">The admin email.</param>
    /// <param name="password">The password of the admin.</param>
    /// <returns>If the forum was created, otherwise the message why not.</returns>
    public async Task<(bool Result, string Message)> CreateForumAsync(
        string forumName,
        string forumDescription,
        string culture,
        string forumEmail,
        string forumBaseUrlMask,
        string userName,
        string adminEmail,
        string password)
    {
        var applicationId = Guid.NewGuid();

        // fake the board settings
        boardContext.BoardSettings ??= new BoardSettings();

        // create the admin user...
        AspNetUsers user = new() {
            Id = Guid.NewGuid().ToString(),
            ApplicationId = applicationId,
            UserName = userName,
            LoweredUserName = userName.ToLower(),
            Email = adminEmail,
            LoweredEmail = adminEmail.ToLower(),
            IsApproved = true,

            // the admin entered the address in the wizard (sign-ins that require a confirmed account refused the admin)
            EmailConfirmed = true
        };

        var result = await aspNetUsersHelper().CreateUserAsync(user, password);

        if (!result.Succeeded)
        {
            return (false, result.Errors.FirstOrDefault()?.Description);
        }

        try
        {
            // add administrators and registered if they don't already exist...
            if (!await aspNetRolesHelper().RoleNameExistsAsync("Administrators"))
            {
                await aspNetRolesHelper().CreateRoleAsync("Administrators");
            }

            if (!await aspNetRolesHelper().RoleNameExistsAsync("Registered Users"))
            {
                await aspNetRolesHelper().CreateRoleAsync("Registered Users");
            }

            if (!await aspNetUsersHelper().IsUserInRoleAsync(user, "Administrators"))
            {
                aspNetRolesHelper().AddUserToRole(user, "Administrators");
            }

            // init forum...
            await this.InitializeForumAsync(
                applicationId,
                forumName,
                forumDescription,
                culture,
                forumEmail,
                "YAFLogo.svg",
                forumBaseUrlMask,
                user.UserName,
                user.Email,
                user.Id);
        }
        catch (Exception x)
        {
            return (false, x.Message);
        }

        return (true, string.Empty);
    }

    /// <summary>
    /// Installs the forum with the values of the configuration (section <see cref="InstallConfiguration.SectionName"/>),
    /// like the install wizard: the database is initialized, the admin and the forum are created.
    /// </summary>
    /// <param name="configuration">The values of the configuration.</param>
    /// <param name="requestBaseUrl">The address of the request (the forum address when none is configured).</param>
    /// <returns>If the forum was installed, otherwise the message why not.</returns>
    public async Task<(bool Result, string Message)> InstallFromConfigurationAsync(
        InstallConfiguration configuration,
        string requestBaseUrl)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var baseUrl = configuration.ForumBaseUrlMask.IsSet() ? configuration.ForumBaseUrlMask : requestBaseUrl;

        // the same check as the wizard (the configuration has the password once)
        var check = InstallHelper.CheckCreateForum(
            configuration.ForumName,
            configuration.ForumEmail,
            baseUrl,
            configuration.AdminUserName,
            configuration.AdminEmail,
            configuration.AdminPassword,
            configuration.AdminPassword);

        if (check is not null)
        {
            return (false,
                       $"A value is missing in the configuration section {InstallConfiguration.SectionName} (ForumName, ForumEmail, AdminUserName, AdminEmail and AdminPassword are needed).");
        }

        var culture = configuration.Culture.IsSet() ? configuration.Culture : "en-US";

        if (StaticDataHelper.Cultures().All(c => c.CultureTag != culture))
        {
            return (false, $"The culture {culture} of the configuration section {InstallConfiguration.SectionName} is unknown.");
        }

        this.InitializeDatabase();

        return await this.CreateForumAsync(
                   configuration.ForumName,
                   configuration.ForumDescription,
                   culture,
                   configuration.ForumEmail,
                   baseUrl,
                   configuration.AdminUserName,
                   configuration.AdminEmail,
                   configuration.AdminPassword);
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
}