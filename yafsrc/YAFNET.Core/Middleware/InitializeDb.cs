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

using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace YAF.Core.Middleware;

using System;
using System.Threading;
using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// Middleware that makes sure the forum can run before a request is processed: installs the forum from the
/// configuration, redirects to the install wizard when the forum is not installed, shows the error page when the
/// database can't be reached or belongs to a newer version, and upgrades the database when it is older.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="boardContext">Gets the current board context.</param>
/// <param name="moduleManager">Gets the module manager.</param>
/// <param name="dataCache">The data cache.</param>
/// <param name="boardConfiguration">The board configuration.</param>
/// <param name="appConfiguration">The configuration of the application.</param>
/// <param name="dbAccess">Gets the database access.</param>
/// <param name="boardInfo">The board info.</param>
/// <param name="installServiceFactory">Gets the install service.</param>
/// <param name="logger">The logger.</param>
/// <param name="registryRepository">Gets the registry repository.</param>
public class InitializeDb(
    RequestDelegate next,
    Func<BoardContext> boardContext,
    Func<IModuleManager<IBaseForumModule>> moduleManager,
    IDataCache dataCache,
    BoardConfiguration boardConfiguration,
    IConfiguration appConfiguration,
    Func<IDbAccess> dbAccess,
    BoardInfo boardInfo,
    Func<InstallService> installServiceFactory,
    ILogger<InitializeDb> logger,
    Func<IRepository<Registry>> registryRepository)
{
    /// <summary>
    /// A board exists (checked once, a board is never removed again).
    /// The middleware is created once for the app.
    /// </summary>
    private volatile bool boardExists;

    /// <summary>
    /// The install from the configuration (section BoardConfiguration:Install) was done or is not configured.
    /// </summary>
    private volatile bool configurationInstallChecked;

    /// <summary>
    /// Only one request installs the forum from the configuration.
    /// </summary>
    private readonly static SemaphoreSlim ConfigurationInstallLock = new(1, 1);

    /// <summary>
    /// Only one request upgrades the database, the requests that arrive while it runs wait for it.
    /// </summary>
    private readonly static SemaphoreSlim UpgradeLock = new(1, 1);

    /// <summary>
    /// Initializes the forum modules, then checks the installation and the database (not for the install and error
    /// pages): redirects to the install wizard, to the error page or upgrades the database as needed, otherwise
    /// calls the next middleware.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// A task that represents the processing of the request.
    /// </returns>
    public async Task InvokeAsync(HttpContext context)
    {
        // init the modules and run them immediately...
        var baseModules = moduleManager();
        baseModules.GetAll().ForEach(module => module.Init());

        var response = context.Response;

        var path  = context.Request.Path.ToString();

        // the forum is installed with the values of the configuration on the first request, before anyone could
        // open the install wizard (also a request of the wizard installs it)
        if (!this.boardExists && !this.configurationInstallChecked && await this.InstallFromConfigurationAsync(context))
        {
            // the request starts again with the installed forum (the settings of the new board)
            response.Redirect(context.Request.GetEncodedPathAndQuery());
            return;
        }

        if (!path.Contains("/Install") && !path.Contains("/Error"))
        {
            if (dataCache.Get("Install") != null)
            {
                response.Redirect(boardConfiguration.Area.IsSet()
                    ? $"/{boardConfiguration.Area}/Install/Install"
                    : "/Install/Install");

                return;
            }

            if (appConfiguration.GetConnectionString("DefaultConnection") == null)
            {
                // attempt to create a connection string...
                response.Redirect(boardConfiguration.Area.IsSet() ? $"/{boardConfiguration.Area}/Install/Install"
                    : "/Install/Install");

                return;
            }

            // attempt to init the db...
            if (!dbAccess().TestConnection(out var errorString))
            {
                // unable to connect to the DB...
                context.Session.SetString("StartupException", errorString);

                response.Redirect(ForumPages.Error.GetPageName());
                return;
            }

            // step 2: validate the database version...
            var versionType = registryRepository().ValidateVersion(dataCache, boardInfo.AppVersion);

            switch (versionType)
            {
                case DbVersionType.Upgrade:
                    // Run Auto Upgrade
                    await this.UpgradeAsync(context);
                    break;
                case DbVersionType.NewInstall:
                    // fake the board settings
                    boardContext().BoardSettings = new BoardSettings();
                    response.Redirect(boardConfiguration.Area.IsSet()
                        ? $"/{boardConfiguration.Area}/Install/Install"
                        : "/Install/Install");
                    return;
                case DbVersionType.Newer:
                    // the pages failed with sql errors of missing or changed columns, an upgrade can't be undone
                    context.Session.SetString(
                        "StartupException",
                        $"The database belongs to a newer version of YAF.NET (database version {registryRepository().GetCurrentVersion(dataCache)}, this YAF.NET {boardInfo.AppVersionName} needs version {boardInfo.AppVersion}). This version can't use it: run the forum with the version the database was upgraded to, or restore a backup of the database from before the upgrade.");

                    response.Redirect(ForumPages.Error.GetPageName());
                    return;
            }

            // an install that stopped after the database was initialized (no board yet): the pages failed with
            // "No data for board ID: 1", the install is continued
            if (!this.boardExists)
            {
                if (!installServiceFactory().IsForumInstalled)
                {
                    boardContext().BoardSettings = new BoardSettings();
                    response.Redirect(boardConfiguration.Area.IsSet()
                        ? $"/{boardConfiguration.Area}/Install/Install"
                        : "/Install/Install");
                    return;
                }

                this.boardExists = true;
            }
        }

        await next(context);
    }

    /// <summary>
    /// Upgrades the database. Only one request does it: the upgrade of a big forum takes minutes, a second one at the
    /// same time (another visitor, a reload of the page) fails with deadlocks or changes the tables twice.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>A task that represents the upgrade.</returns>
    private async Task UpgradeAsync(HttpContext context)
    {
        await UpgradeLock.WaitAsync(context.RequestAborted);

        try
        {
            // upgraded by the request that had the lock before (the cached version can be the old one)
            dataCache.Remove(Constants.Cache.Version);

            if (registryRepository().ValidateVersion(dataCache, boardInfo.AppVersion)
                != DbVersionType.Upgrade)
            {
                return;
            }

            // from the scope of the request: the upgrade uses the identity services of the request
            // (e.g. the role manager), the services of the middleware are the ones of the application
            await boardContext().ServiceLocator.Get<UpgradeService>().UpgradeAsync();
        }
        finally
        {
            UpgradeLock.Release();
        }
    }

    /// <summary>
    /// Installs the forum with the values of the configuration section <see cref="InstallConfiguration.SectionName"/>
    /// (appsettings.json, user secrets or environment variables), when they are set and no forum is installed.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns><see langword="true"/> if the forum was installed by this request.</returns>
    private async Task<bool> InstallFromConfigurationAsync(HttpContext context)
    {
        var configuration = appConfiguration.GetSection(InstallConfiguration.SectionName)
            .Get<InstallConfiguration>();

        if (configuration is not { IsSet: true })
        {
            // the install wizard installs the forum
            this.configurationInstallChecked = true;
            return false;
        }

        // without a database the request shows the error (the next request tries again)
        if (appConfiguration.GetConnectionString("DefaultConnection") == null
            || !dbAccess().TestConnection(out _))
        {
            return false;
        }

        await ConfigurationInstallLock.WaitAsync(context.RequestAborted);

        try
        {
            // installed by a request that waited for the lock before
            if (this.configurationInstallChecked)
            {
                return false;
            }

            // from the scope of the request: the admin is created with the user manager of the request
            var installService = boardContext().ServiceLocator.Get<InstallService>();

            if (installService.IsForumInstalled)
            {
                this.configurationInstallChecked = true;
                return false;
            }

            // fake the board settings
            boardContext().BoardSettings = new BoardSettings();

            var (result, message) =
                await installService.InstallFromConfigurationAsync(configuration, context.Request.BaseUrl());

            // the install is tried once, after an error the wizard is shown
            this.configurationInstallChecked = true;

            if (result)
            {
                logger.LogInformation(
                    "The forum was installed with the values of the configuration section {Section}, the admin is {AdminUserName}.",
                    InstallConfiguration.SectionName,
                    configuration.AdminUserName);

                return true;
            }

            logger.LogError(
                "The forum could not be installed with the values of the configuration section {Section}: {Message} The install wizard is shown.",
                InstallConfiguration.SectionName,
                message);

            return false;
        }
        finally
        {
            ConfigurationInstallLock.Release();
        }
    }
}