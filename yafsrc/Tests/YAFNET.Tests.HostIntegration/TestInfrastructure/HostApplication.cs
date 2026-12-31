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

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Net;

using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using YAF.Configuration;
using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Identity;
using YAF.Core.Services;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Identity;

/// <summary>
/// What the forum knows about the current user.
/// </summary>
public record ForumIdentity(string IdentityName, string ForumUserName, bool IsGuest, bool IsAdmin, string UserStore);

/// <summary>
/// What the host application knows about the current user.
/// </summary>
public record HostAccount(string UserName, bool IsRegisteredUserByClaim);

/// <summary>
/// Who sets up ASP.NET Core Identity in the application.
/// </summary>
public enum HostIdentityMode
{
    /// <summary>
    /// The forum, like in the forum application.
    /// </summary>
    Forum,

    /// <summary>
    /// The host application, for the identity models of the forum. The accounts stay in the forum stores.
    /// </summary>
    HostWithForumTypes,

    /// <summary>
    /// The host application, for its own user and role types in its own EF Core database.
    /// The forum gets adapter stores.
    /// </summary>
    HostWithOwnTypes
}

/// <summary>
/// A web application that hosts the forum, and can manage the accounts with its own
/// ASP.NET Core Identity (its own stores, options and cookie).
/// </summary>
public sealed class HostApplication : IAsyncDisposable
{
    /// <summary>
    /// The name of the forum.
    /// </summary>
    public const string ForumName = "Host Integration Forum";

    /// <summary>
    /// The name of the admin user.
    /// </summary>
    public const string AdminName = "HostAdmin";

    /// <summary>
    /// The password of all users.
    /// </summary>
    public const string Password = "Host-Password-1234";

    /// <summary>
    /// The password length the host requires, different from the default of the forum.
    /// </summary>
    public const int RequiredPasswordLength = 14;

    private readonly string contentRoot;

    private HostApplication(WebApplication app, string contentRoot, HostDatabase database)
    {
        this.Database = database;
        this.App = app;
        this.contentRoot = contentRoot;
    }

    /// <summary>
    /// Gets the running application.
    /// </summary>
    public WebApplication App { get; }

    /// <summary>
    /// Gets the database of the forum: a SQLite file, or a database on a server.
    /// </summary>
    public HostDatabase Database { get; }

    /// <summary>
    /// The pauses before a query of the tests is tried again after "database is locked".
    /// </summary>
    private readonly static int[] BusyRetryDelays = [100, 300, 600, 1000];

    /// <summary>
    /// The connection of the tests to the database of the forum, open until the host is disposed.
    /// </summary>
    private DbConnection connection;

    /// <summary>
    /// Runs a read or a change of the tests in the database of the forum. The tests use one connection that stays
    /// open: when the last connection to the database closes, SQLite removes the WAL index and the next connection
    /// rebuilds it, while the other connections (also those of the forum) fail at once with "database is locked"
    /// (busy recovery, the busy timeout does not wait for it). A query that still finds the database locked is tried
    /// again, like the forum does (SqliteDbAccess).
    /// </summary>
    /// <param name="work">The work with the open connection.</param>
    /// <typeparam name="T">The result type.</typeparam>
    /// <returns>The result of the work.</returns>
    public T Query<T>(Func<DbConnection, T> work)
    {
        // the forum writes the event log in the background
        this.App.Services.FlushEventLog(TimeSpan.FromSeconds(10)).Should().BeTrue("the event log entries are written");

        lock (this.contentRoot)
        {
            if (this.connection is null)
            {
                // opened at the first query, after the start of the forum switched the database to the WAL mode
                // (that needs the database for itself)
                this.connection = this.Database.Open();
            }

            foreach (var delay in BusyRetryDelays)
            {
                try
                {
                    return work(this.connection);
                }
                catch (SQLiteException ex) when (SqliteHostProvider.IsLocked(ex))
                {
                    Thread.Sleep(delay);
                }
            }

            return work(this.connection);
        }
    }

    /// <summary>
    /// Runs a query in the database of the forum and returns the first value.
    /// </summary>
    /// <param name="sql">The query (written for SQLite, see <see cref="HostDatabase.Sql"/>).</param>
    /// <returns>The first value of the result, a date as the text that SQLite has (UTC).</returns>
    public object QueryValue(string sql)
    {
        return this.Query(connection =>
            {
                using var command = connection.CreateCommand();

                command.CommandText = this.Database.Sql(connection, sql);

                var value = command.ExecuteScalar();

                return value is DateTime date
                           ? date.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFFZ", CultureInfo.InvariantCulture)
                           : value;
            });
    }

    /// <summary>
    /// Gets the names of the users in the identity database of the host.
    /// </summary>
    public IList<string> HostUserNames => this.ReadHostDatabase(db => [.. db.Users.Select(u => u.UserName)]);

    /// <summary>
    /// Gets the names of the roles in the identity database of the host.
    /// </summary>
    public IList<string> HostRoleNames => this.ReadHostDatabase(db => [.. db.Roles.Select(r => r.Name)]);

    /// <summary>
    /// The country the IP locator of the host (/host/iplocator) finds for every address.
    /// </summary>
    public const string IpLocatorCountry = "AT";

    /// <summary>
    /// The city the IP locator of the host (/host/iplocator) finds for every address.
    /// </summary>
    public const string IpLocatorCity = "Graz";

    /// <summary>
    /// The API key that the StopForumSpam service of the host (/add.php) refuses; it accepts every other key.
    /// </summary>
    public const string RefusedStopForumSpamKey = "refused-key";

    /// <summary>
    /// The API key with which the connection to the StopForumSpam service of the host (/add.php) breaks off.
    /// </summary>
    public const string BrokenStopForumSpamKey = "broken-key";

    /// <summary>
    /// The API key that the AbuseIPDB blacklist of the host (/api/v2/blacklist) refuses; it answers every other key.
    /// </summary>
    public const string RefusedAbuseIpDbKey = "refused-abuse-key";

    /// <summary>
    /// The newest release of the forum on GitHub, as the host answers it.
    /// </summary>
    public const string LatestVersion = "4.99.0";

    /// <summary>
    /// The page of the host application outside of the forum.
    /// </summary>
    public const string SitePage = "/site";

    /// <summary>
    /// A page of the host application that fails with an <see cref="InvalidOperationException"/>.
    /// </summary>
    public const string ThrowPage = "/host/throw";

    /// <summary>
    /// The message of the error of <see cref="ThrowPage"/>.
    /// </summary>
    public const string ThrowMessage = "The test page failed on purpose";

    /// <summary>
    /// The header the middleware of the host adds to the forum requests.
    /// </summary>
    public const string ForumRequestHeader = "X-Host-Forum-Request";

    /// <summary>
    /// Builds and starts the host application, without installing the forum.
    /// </summary>
    /// <param name="mode">Who sets up identity.</param>
    /// <param name="areaScoped">
    /// True if the application has its own pipeline (routing, authentication, static files) and the forum
    /// middlewares only run for the forum requests (<c>UseYafCoreForArea</c>), false for <c>UseYafCore</c>.
    /// </param>
    /// <param name="configureContainer">Registrations of the test that replace forum services.</param>
    /// <param name="configuration">Configuration values of the test, they replace the values of the host.</param>
    /// <param name="productionErrors">
    /// True for the error handling of the published forum (the error page of the forum, like Program.cs outside of
    /// development), false for the developer exception page with the details of an error.
    /// </param>
    /// <param name="area">
    /// The area of the forum pages, like in the package YAFNET.RazorPages (/Forums/...), null for a forum in the root.
    /// </param>
    /// <param name="hostViews">
    /// True if the application has its own frame of the forum pages (the views of this test project, see
    /// Areas/Forums/Pages/Shared/_SiteLayout.cshtml).
    /// </param>
    /// <param name="hostOutputCache">
    /// True if the own pipeline of the application (see <paramref name="areaScoped"/>) uses the output cache.
    /// </param>
    public async static Task<HostApplication> StartAsync(
        HostIdentityMode mode,
        bool areaScoped = false,
        Action<ContainerBuilder> configureContainer = null,
        IDictionary<string, string> configuration = null,
        bool productionErrors = false,
        string area = null,
        bool hostViews = false,
        bool hostOutputCache = false)
    {
        DeleteOldContentRoots();

        var contentRoot = Directory.CreateTempSubdirectory(ContentRootPrefix).FullName;

        var database = new HostDatabase(contentRoot);

        database.Create();

        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                // the forum pages, view components and controllers are application parts of the forum assembly
                ApplicationName = "YAF",
                ContentRootPath = contentRoot,
                WebRootPath = CreateWebRoot(contentRoot),
                EnvironmentName = Environments.Development
            });

        builder.WebHost.UseTestServer();

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    database.ForumConnectionString,
                ["BoardConfiguration:BoardID"] = "1",
                ["BoardConfiguration:CategoryID"] = "0",
                ["BoardConfiguration:ConnectionProviderName"] = HostDatabase.ProviderName,
                ["BoardConfiguration:DatabaseObjectQualifier"] = "yaf_",
                ["BoardConfiguration:DatabaseOwner"] = "dbo",
                ["BoardConfiguration:SqlCommandTimeout"] = "99999",
                ["BoardConfiguration:URLRewritingMode"] = "Unicode",
                ["BoardConfiguration:AllowLoginAndLogoff"] = "true",
                ["BoardConfiguration:UseHttpsRedirection"] = "false",
                ["BoardConfiguration:UseRateLimiter"] = "true",
                // all requests of the tests come from the same address
                ["BoardConfiguration:RateLimiterPermitLimit"] = "1000",
                ["BoardConfiguration:HostManagesAccounts"] = (mode != HostIdentityMode.Forum).ToString(),
                ["BoardConfiguration:Area"] = area
            });

        if (configuration != null)
        {
            builder.Configuration.AddInMemoryCollection(configuration);
        }

        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

        builder.Host.ConfigureYafLogging();

        builder.Host.ConfigureContainer<ContainerBuilder>(
            containerBuilder =>
            {
                containerBuilder.RegisterYafModules();

                // the data provider of the forum application is loaded too and registers its own factory
                containerBuilder.RegisterInstance(HostDatabase.Factory).As<DbProviderFactory>().ExternallyOwned();

                configureContainer?.Invoke(containerBuilder);
            });

        switch (mode)
        {
            case HostIdentityMode.HostWithForumTypes:
                // the host owns the sign-in: its options and its cookie, the accounts stay in the forum stores
                builder.Services.AddIdentity<AspNetUsers, AspNetRoles>(ConfigureHostIdentity)
                    .AddDefaultTokenProviders();

                break;

            case HostIdentityMode.HostWithOwnTypes:
                builder.Services.AddDbContext<HostDbContext>(
                    options => options.UseSqlite($"Data Source={Path.Combine(contentRoot, "host.db")}"));

                builder.Services.AddIdentity<HostUser, HostRole>(ConfigureHostIdentity)
                    .AddEntityFrameworkStores<HostDbContext>()
                    .AddDefaultTokenProviders();

                // the forum reads and writes the users and roles of the host through its own models
                builder.Services.AddScoped<IUserStore<AspNetUsers>, ForumUserStoreAdapter>();
                builder.Services.AddScoped<IRoleStore<AspNetRoles>, ForumRoleStoreAdapter>();

                break;
        }

        if (mode != HostIdentityMode.Forum)
        {
            builder.Services.ConfigureApplicationCookie(options => options.LoginPath = "/host/login");
        }

        var pages = builder.Services.AddRazorPages(options => options.Conventions.AddPageRoute("/SiteMap", "Sitemap.xml"));

        if (hostViews)
        {
            pages.AddApplicationPart(typeof(HostApplication).Assembly);
        }

        if (area != null)
        {
            builder.Services.AddSingleton<IPageRouteModelProvider>(new AreaPageRouteModelProvider(area));

            // the partial views and dialogs are next to the pages, in the package they are in the area too
            builder.Services.Configure<RazorViewEngineOptions>(
                options => options.AreaPageViewLocationFormats.Add("/Pages/{1}/{0}.cshtml"));
        }

        builder.Services.AddYafCore(builder.Configuration, $"/{area}", useHostIdentity: mode != HostIdentityMode.Forum);

        WebApplication app = null;

        // the requests of the forum to other servers (IP locator, spam services...) go to the test server: the
        // tests never depend on the internet and the host answers them (e.g. /host/iplocator); the forum refuses
        // requests without a user agent
        builder.Services.ConfigureHttpClientDefaults(
            http => http.ConfigurePrimaryHttpMessageHandler(() => app.GetTestServer().CreateHandler())
                .ConfigureHttpClient(client => client.DefaultRequestHeaders.UserAgent.ParseAdd("YAF.Tests.HostIntegration")));

        app = builder.Build();

        if (mode == HostIdentityMode.HostWithOwnTypes)
        {
            using var scope = app.Services.CreateScope();

            await scope.ServiceProvider.GetRequiredService<HostDbContext>().Database.EnsureCreatedAsync();
        }

        if (productionErrors)
        {
            app.UseExceptionHandler("/Error");
        }
        else
        {
            app.UseDeveloperExceptionPage();
        }

        app.RegisterAutofac();

        // the push service of a browser, it does not know any device (before the middlewares of the forum, they refuse
        // the encrypted content)
        app.MapWhen(
            context => context.Request.Path.StartsWithSegments("/fcm/send"),
            push => push.Run(
                context =>
                {
                    context.Response.StatusCode = StatusCodes.Status410Gone;

                    return Task.CompletedTask;
                }));

        if (areaScoped)
        {
            // the pipeline of the host, the forum middlewares only for the forum requests and the test endpoints
            // of the host, which use the forum services
            app.UseStaticFiles();
            app.UseRouting();

            if (hostOutputCache)
            {
                app.UseOutputCache();
            }

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseYafCoreForArea(
                BoardContext.Current.ServiceLocator,
                context => YafRequestMatcher.IsYafRequest(context, area)
                           || context.Request.Path.StartsWithSegments("/host"),
                forum => forum.Use(
                    (context, next) =>
                    {
                        // a middleware of the host for the forum requests, it has the session of the forum
                        context.Response.Headers[ForumRequestHeader] = context.Session.IsAvailable.ToString();

                        return next(context);
                    }));
        }
        else
        {
            // like the Program.cs of the forum
            app.UseHealthChecks("/health");

            app.UseYafCore(BoardContext.Current.ServiceLocator);
        }

        // a page of the host, the culture is the one of the host
        app.MapGet(SitePage, () => Results.Text(CultureInfo.CurrentUICulture.Name));

        // a request that fails with an error (GET and POST)
        app.MapMethods(
            ThrowPage,
            [HttpMethods.Get, HttpMethods.Post],
            new Func<IResult>(() => throw new InvalidOperationException(ThrowMessage)));

        app.MapRazorPages();

        app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
        app.MapControllers();

        app.MapYafHubs();

        if (mode == HostIdentityMode.HostWithOwnTypes)
        {
            MapHostEndpoints(
                app,
                (name, email) => new HostUser { UserName = name, Email = email, EmailConfirmed = true, IsApproved = true },
                name => new HostRole { Name = name });
        }
        else
        {
            MapHostEndpoints(
                app,
                (name, email) => new AspNetUsers { UserName = name, Email = email, EmailConfirmed = true, IsApproved = true },
                name => new AspNetRoles(name));
        }

        await app.StartAsync();

        return new HostApplication(app, contentRoot, database);
    }

    /// <summary>
    /// Creates a client that keeps its cookies, like a browser.
    /// </summary>
    /// <param name="remoteAddress">The address of the client, the test server has none.</param>
    public HttpClient CreateBrowser(IPAddress remoteAddress = null)
    {
        var server = this.App.GetTestServer();

        var handler = remoteAddress is null
                          ? server.CreateHandler()
                          : server.CreateHandler(context => context.Connection.RemoteIpAddress = remoteAddress);

        var client = new HttpClient(new CookieHandler(handler))
        {
            BaseAddress = new Uri("https://localhost/")
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36");

        return client;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        // only stopped: disposing the container disposes the database provider factory,
        // which is shared by all applications of the process
        await this.App.StopAsync();

        lock (this.contentRoot)
        {
            this.connection?.Dispose();
            this.connection = null;
        }

        SQLiteConnection.ClearAllPools();
        SqliteConnection.ClearAllPools();

        try
        {
            Directory.Delete(this.contentRoot, true);
        }
        catch (IOException)
        {
            // the database file can still be locked
        }
    }

    /// <summary>
    /// The pages of the host application on the identity managers of its user and role types:
    /// installing the forum, registering and signing in.
    /// </summary>
    private static void MapHostEndpoints<TUser, TRole>(
        WebApplication app,
        Func<string, string, TUser> newUser,
        Func<string, TRole> newRole)
        where TUser : class
        where TRole : class
    {
        // the path contains "/Install", so the forum does not redirect it to its install wizard
        app.MapPost(
            "/host/Install",
            async (HttpContext httpContext) =>
            {
                // there are no board settings before the board is created
                BoardContext.Current.BoardSettings = new BoardSettings();

                // the identity options of the forum read the board settings
                var users = httpContext.RequestServices.GetRequiredService<UserManager<TUser>>();
                var roles = httpContext.RequestServices.GetRequiredService<RoleManager<TRole>>();

                var installService = BoardContext.Current.Get<InstallService>();

                installService.InitializeDatabase();

                ThrowIfFailed(await users.CreateAsync(newUser(AdminName, "hostadmin@example.com"), Password));
                ThrowIfFailed(await roles.CreateAsync(newRole("Administrators")));
                ThrowIfFailed(await roles.CreateAsync(newRole("Registered Users")));
                ThrowIfFailed(await users.AddToRoleAsync(await users.FindByNameAsync(AdminName), "Administrators"));

                var admin = await BoardContext.Current.Get<AspNetUsersManager>().FindByNameAsync(AdminName);

                await installService.InitializeForumAsync(
                    Guid.NewGuid(),
                    ForumName,
                    "A forum inside of a host application",
                    "en-US",
                    "forum@example.com",
                    "YAFLogo.svg",
                    "https://localhost",
                    admin.UserName,
                    admin.Email,
                    admin.Id);

                return Results.Ok();
            });

        // what the forum knows about the current user
        app.MapGet(
            "/host/whoami",
            () =>
            {
                var context = BoardContext.Current;

                // loads the user of the page
                var forumUser = context.PageUser;

                return Results.Ok(
                    new ForumIdentity(
                        context.MembershipUser?.UserName,
                        forumUser.Name,
                        context.IsGuest,
                        context.IsAdmin,
                        context.Get<IUserStore<AspNetUsers>>().GetType().Name));
            });

        // the report of a spammer to StopForumSpam.com (it answers with a text that contains "success")
        app.MapGet(
            "/add.php",
            (string api_key, HttpContext context) =>
            {
                if (api_key == BrokenStopForumSpamKey)
                {
                    context.Abort();
                }

                return Results.Text(api_key == RefusedStopForumSpamKey ? "error: invalid api key" : "success");
            });

        // the blacklist of AbuseIPDB.com: a new address, an address that is no address, a refused key
        app.MapGet(
            "/api/v2/blacklist",
            (HttpRequest request) => request.Headers["Key"] == RefusedAbuseIpDbKey
                                         ? Results.Unauthorized()
                                         : Results.Json(
                                             new
                                             {
                                                 meta = new { generatedAt = "2026-12-05T10:00:00+00:00" },
                                                 data = new[]
                                                 {
                                                     new { ipAddress = "192.0.2.201", abuseConfidenceScore = 100, lastReportedAt = "2026-12-05T09:00:00+00:00" },
                                                     new { ipAddress = "no address", abuseConfidenceScore = 90, lastReportedAt = "2026-12-05T09:00:00+00:00" }
                                                 }
                                             }));

        // an IP locator (the format of ipinfodb.com) that knows every address
        app.MapGet(
            "/host/iplocator",
            (string ip) => Results.Json(
                new Dictionary<string, string>
                {
                    ["statusCode"] = "OK", ["ipAddress"] = ip, ["countryCode"] = IpLocatorCountry, ["cityName"] = IpLocatorCity
                }));

        // the releases of the forum on GitHub (the admin dashboard looks for a newer version)
        app.MapGet(
            "/repos/YAFNET/YAFNET/releases",
            () => Results.Json(
                new[]
                {
                    new
                    {
                        tag_name = $"v{LatestVersion}",
                        published_at = new DateTime(2030, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                        html_url = "https://example.com/releases",
                        assets = new[] { "Sqlite", "SqliteData", "SqlServer", "MySql", "PostgreSQL" }.Select(package =>
                            new
                            {
                                name = $"YAF.{package}-v{LatestVersion}.zip",
                                browser_download_url = $"https://example.com/YAF.{package}-v{LatestVersion}.zip"
                            })
                    }
                }));

        // the culture of a request with the forum middlewares
        app.MapGet("/host/culture", () => Results.Text(CultureInfo.CurrentUICulture.Name));

        // what the host knows about the current user
        app.MapGet(
            "/host/account",
            async (HttpContext httpContext, UserManager<TUser> users) =>
            {
                var user = await users.GetUserAsync(httpContext.User);

                return Results.Ok(
                    new HostAccount(
                        user == null ? null : await users.GetUserNameAsync(user),
                        httpContext.User.IsInRole("Registered Users")));
            });

        app.MapPost(
            "/host/register",
            async (string name, UserManager<TUser> users) =>
            {
                ThrowIfFailed(await users.CreateAsync(newUser(name, $"{name.ToLowerInvariant()}@example.com"), Password));

                // like the forum page for registering: the roles of the groups for new users, then the forum user
                var user = await BoardContext.Current.Get<AspNetUsersManager>().FindByNameAsync(name);
                var boardId = BoardContext.Current.PageBoardID;
                var rolesHelper = BoardContext.Current.Get<IAspNetRolesHelper>();

                await rolesHelper.SetupUserRolesAsync(boardId, user);

                var forumUserId = await rolesHelper.CreateForumUserAsync(user, name, boardId);

                return forumUserId.HasValue ? Results.Ok(forumUserId) : Results.Problem("No forum user was created.");
            });

        app.MapPost(
            "/host/login",
            async (string name, string password, SignInManager<TUser> signInManager) =>
                (await signInManager.PasswordSignInAsync(name, password ?? Password, false, false)).Succeeded
                    ? Results.Ok()
                    : Results.Unauthorized());
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }

    private List<string> ReadHostDatabase(Func<HostDbContext, List<string>> read)
    {
        using var scope = this.App.Services.CreateScope();

        var db = scope.ServiceProvider.GetService<HostDbContext>();

        return db == null ? [] : read(db);
    }

    private static void ConfigureHostIdentity(IdentityOptions options)
    {
        options.Password.RequiredLength = RequiredPasswordLength;
        options.User.RequireUniqueEmail = true;
    }

    /// <summary>
    /// The start of the names of the content roots in the temp folder.
    /// </summary>
    private const string ContentRootPrefix = "yaf-host-";

    /// <summary>
    /// Deletes the content roots of the earlier test runs: the files the forum keeps open (the database and the
    /// search index) are only closed at the end of the test process, after the content root could be deleted.
    /// </summary>
    private static void DeleteOldContentRoots()
    {
        foreach (var folder in new DirectoryInfo(Path.GetTempPath()).EnumerateDirectories($"{ContentRootPrefix}*"))
        {
            // a content root of a test run at the same time is newer
            if (folder.LastWriteTimeUtc > DateTime.UtcNow.AddDays(-1))
            {
                continue;
            }

            try
            {
                folder.Delete(true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // still in use
            }
        }
    }

    /// <summary>
    /// The folder of the wwwroot of the forum with the uploads of a running forum: it starts empty in the wwwroot of
    /// the host.
    /// </summary>
    private const string UploadsFolder = "uploads";

    /// <summary>
    /// The folder of the search index in the wwwroot up to 4.2.1 (now App_Data/Search_Data in the content root): one
    /// that is left in the wwwroot of the forum is not copied.
    /// </summary>
    private const string OldSearchIndexFolder = "Search_Data";

    /// <summary>
    /// Creates the wwwroot of the host in its content root: a copy of the wwwroot of the forum without its data,
    /// the forum writes uploads, languages and images into its wwwroot, never into the one of the repository.
    /// </summary>
    /// <param name="contentRoot">The content root of the host.</param>
    private static string CreateWebRoot(string contentRoot)
    {
        var source = FindWebRoot();
        var webRoot = Path.Combine(contentRoot, "wwwroot");

        CopyFolder(source, webRoot, true);

        return webRoot;
    }

    private static void CopyFolder(string source, string target, bool isWebRoot)
    {
        Directory.CreateDirectory(target);

        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        }

        foreach (var folder in Directory.EnumerateDirectories(source))
        {
            var name = Path.GetFileName(folder);

            if (isWebRoot && name.Equals(OldSearchIndexFolder, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (isWebRoot && name.Equals(UploadsFolder, StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(Path.Combine(target, name));

                continue;
            }

            CopyFolder(folder, Path.Combine(target, name), false);
        }
    }

    /// <summary>
    /// Finds the wwwroot folder of the forum (languages, resources and static files).
    /// </summary>
    private static string FindWebRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            var webRoot = Path.Combine(directory.FullName, "YetAnotherForum.NET", "wwwroot");

            if (Directory.Exists(webRoot))
            {
                return webRoot;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The wwwroot folder of YetAnotherForum.NET was not found.");
    }

    /// <summary>
    /// Stores and sends cookies, the test server handler does not.
    /// </summary>
    private sealed class CookieHandler(HttpMessageHandler innerHandler) : DelegatingHandler(innerHandler)
    {
        private readonly CookieContainer cookies = new();

        async override protected Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var header = this.cookies.GetCookieHeader(request.RequestUri);

            if (header.Length > 0)
            {
                request.Headers.Add("Cookie", header);
            }

            var response = await base.SendAsync(request, cancellationToken);

            if (response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                foreach (var value in values)
                {
                    this.cookies.SetCookies(request.RequestUri, value);
                }
            }

            return response;
        }
    }
}
