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

namespace YAF.Tests.UpgradeTests.Infrastructure;

using System.Data.Common;
using System.Net.Http.Json;
using System.Runtime.Caching;

using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using ServiceStack.OrmLite;

using YAF.Configuration;
using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Identity;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Core.Tasks;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;
using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// What the forum reads from its database after the upgrade.
/// </summary>
public record ForumState(
    int AppVersion,
    int DbVersion,
    List<string> Boards,
    List<int> Forums,
    List<string> Users,
    List<string> Topics,
    List<string> Messages,
    List<string> SchemaChanges,
    List<string> Errors);

/// <summary>
/// The current version of the forum on the ASP.NET Core test server, with the database of a test.
/// The first request upgrades the database (the middleware <c>InitializeDb</c>), like in a real update.
/// </summary>
public sealed class UpgradeHost : IAsyncDisposable
{
    private readonly string contentRoot;

    private UpgradeHost(WebApplication app, string contentRoot, RecordingMailService mails)
    {
        this.Mails = mails;
        this.App = app;
        this.contentRoot = contentRoot;
    }

    /// <summary>
    /// Gets the running application.
    /// </summary>
    public WebApplication App { get; }

    /// <summary>
    /// Gets the mails the forum sent.
    /// </summary>
    public RecordingMailService Mails { get; }

    /// <summary>
    /// Builds and starts the forum for a database.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="prepareWebRoot">Called with the web root before the forum starts, e.g. to add uploaded files.</param>
    public async static Task<UpgradeHost> StartAsync(TestDatabase database, Func<string, Task> prepareWebRoot = null)
    {
        ClearProcessCache();

        var contentRoot = Directory.CreateTempSubdirectory("yaf-upgrade-").FullName;
        var webRoot = CreateWebRoot(contentRoot);

        if (prepareWebRoot != null)
        {
            await prepareWebRoot(webRoot);
        }

        var mails = new RecordingMailService();

        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                // the forum pages, view components and controllers are application parts of the forum assembly
                ApplicationName = "YAF",
                ContentRootPath = contentRoot,
                WebRootPath = webRoot,
                EnvironmentName = Environments.Development
            });

        builder.WebHost.UseTestServer();

        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string>
            {
                ["ConnectionStrings:DefaultConnection"] = database.ConnectionString,
                ["BoardConfiguration:BoardID"] = "1",
                ["BoardConfiguration:CategoryID"] = "0",
                ["BoardConfiguration:ConnectionProviderName"] = database.ProviderName,
                ["BoardConfiguration:DatabaseObjectQualifier"] = "yaf_",
                ["BoardConfiguration:DatabaseOwner"] = "dbo",
                ["BoardConfiguration:SqlCommandTimeout"] = "99999",
                ["BoardConfiguration:URLRewritingMode"] = "Unicode",
                ["BoardConfiguration:AllowLoginAndLogoff"] = "true",
                ["BoardConfiguration:UseHttpsRedirection"] = "false",
                // no LegacyMembershipHash settings: the default ones verify the passwords of 2.x
                ["BoardConfiguration:UseRateLimiter"] = "false"
            });

        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

        builder.Host.ConfigureYafLogging();

        builder.Host.ConfigureContainer<ContainerBuilder>(
            containerBuilder =>
            {
                containerBuilder.RegisterYafModules();

                // all data providers of the test project are loaded and register their factory, the last one wins
                containerBuilder.RegisterInstance(database.Factory).As<DbProviderFactory>().ExternallyOwned();

                containerBuilder.RegisterInstance(mails).As<IMailService>();
            });

        builder.Services.AddRazorPages(options => options.Conventions.AddPageRoute("/SiteMap", "Sitemap.xml"));

        builder.Services.AddYafCore(builder.Configuration, "/");

        var app = builder.Build();

        app.UseDeveloperExceptionPage();

        app.RegisterAutofac();

        app.UseYafCore(BoardContext.Current.ServiceLocator);

        app.MapRazorPages();
        app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
        app.MapControllers();
        app.MapYafHubs();

        MapTestEndpoints(app);

        await app.StartAsync();

        return new UpgradeHost(app, contentRoot, mails);
    }

    /// <summary>
    /// Creates a client that keeps its cookies, like a browser.
    /// </summary>
    public HttpClient CreateBrowser()
    {
        var client = new HttpClient(new CookieHandler(this.App.GetTestServer().CreateHandler()))
        {
            BaseAddress = new Uri("https://localhost/")
        };

        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36");

        return client;
    }

    /// <summary>
    /// Reads what the forum knows after the upgrade.
    /// </summary>
    /// <param name="eventLogAfter">Only the errors of the event log with a higher id (written by the upgrade).</param>
    public async Task<ForumState> GetStateAsync(int eventLogAfter)
    {
        using var browser = this.CreateBrowser();

        return await browser.GetFromJsonAsync<ForumState>($"/upgrade-test/state?eventLogAfter={eventLogAfter}");
    }

    /// <summary>
    /// Saves the current (cached) board settings, like the background tasks of the forum.
    /// </summary>
    public async Task SaveSettingsAsync()
    {
        using var browser = this.CreateBrowser();
        using var response = await browser.PostAsync("/upgrade-test/save-settings", null);

        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// The name of the signed in user, or null for a guest.
    /// </summary>
    public static async Task<string> WhoAmIAsync(HttpClient browser)
    {
        var name = await browser.GetStringAsync("/upgrade-test/whoami");

        return name.Length == 0 ? null : name;
    }

    /// <summary>
    /// Installs the forum into the empty database (a new install of the current version).
    /// </summary>
    public async Task InstallAsync()
    {
        using var browser = this.CreateBrowser();

        using var response = await browser.PostAsync("/upgrade-test/Install", null);

        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Signs in with the user name and password (the password hasher of the forum).
    /// </summary>
    public async Task<bool> CanSignInAsync(string name, string password)
    {
        using var browser = this.CreateBrowser();

        using var response = await browser.PostAsync(
            $"/upgrade-test/login?name={Uri.EscapeDataString(name)}&password={Uri.EscapeDataString(password)}",
            null);

        return response.StatusCode == HttpStatusCode.OK;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        // only stopped: disposing the container disposes the database provider factory,
        // which is shared by all applications of the process
        await this.App.StopAsync();

        // the background tasks are kept by the process, they would run with the database of the next test
        var tasks = BoardContext.Current.Get<ITaskModuleManager>();
        var runs = new List<Task>();

        foreach (var name in tasks.GetTaskManagerInstances())
        {
            if (tasks.TryGetTask(name, out var task))
            {
                task.Dispose();

                if (task is IntermittentBackgroundTask backgroundTask)
                {
                    runs.Add(backgroundTask.WaitForCurrentRunAsync());
                }
            }

            tasks.TryRemoveTask(name);
        }

        // a run that is in progress still uses the database, which is deleted next: its error would be written into the
        // event log of the next test
        await Task.WhenAll(runs).WaitAsync(TimeSpan.FromMinutes(1));

        try
        {
            // the links first: never the folders of the forum they link to
            var webRoot = Path.Combine(this.contentRoot, "wwwroot");

            if (Directory.Exists(webRoot))
            {
                foreach (var link in Directory.GetDirectories(webRoot)
                             .Where(d => new DirectoryInfo(d).Attributes.HasFlag(FileAttributes.ReparsePoint)))
                {
                    Directory.Delete(link, false);
                }
            }

            Directory.Delete(this.contentRoot, true);
        }
        catch (IOException)
        {
            // a file can still be locked
        }
    }

    /// <summary>
    /// The forum caches in the cache of the process (e.g. the database version and the board settings),
    /// the next application of the test process has another database.
    /// </summary>
    private static void ClearProcessCache()
    {
        foreach (var key in MemoryCache.Default.Select(item => item.Key).ToList())
        {
            MemoryCache.Default.Remove(key);
        }
    }

    private static void MapTestEndpoints(WebApplication app)
    {
        // the path contains "/Install", so the forum does not redirect it to its install wizard
        app.MapPost(
            "/upgrade-test/Install",
            async (HttpContext httpContext) =>
            {
                // there are no board settings before the board is created
                BoardContext.Current.BoardSettings = new BoardSettings();

                var installService = BoardContext.Current.Get<InstallService>();

                installService.InitializeDatabase();

                var users = httpContext.RequestServices.GetRequiredService<UserManager<AspNetUsers>>();

                var result = await users.CreateAsync(
                    new AspNetUsers
                    {
                        UserName = SeedData.AdminName,
                        Email = SeedData.AdminEmail,
                        EmailConfirmed = true,
                        IsApproved = true
                    },
                    SeedData.Password);

                if (!result.Succeeded)
                {
                    return Results.Problem(string.Join(", ", result.Errors.Select(e => e.Description)));
                }

                var admin = await BoardContext.Current.Get<AspNetUsersManager>().FindByNameAsync(SeedData.AdminName);

                await installService.InitializeForumAsync(
                    Guid.NewGuid(),
                    SeedData.ForumName,
                    "A new install of the current version",
                    "en-US",
                    "forum@example.com",
                    "YAFLogo.svg",
                    "https://localhost",
                    admin.UserName,
                    admin.Email,
                    admin.Id);

                return Results.Ok();
            });

        app.MapGet(
            "/upgrade-test/state",
            (int eventLogAfter) =>
            {
                var context = BoardContext.Current;

                // the forum writes the event log in the background
                app.Services.FlushEventLog(TimeSpan.FromSeconds(10));

                var errors = context.GetRepository<EventLog>()
                    .Get(e => e.ID > eventLogAfter)
                    .Where(e => e.Type is 0 or 3)
                    .Select(e => $"#{e.ID} {e.Source}: {e.Description}")
                    .ToList();

                var schema = context.Get<IDbAccess>().Execute(
                    db => db.Connection.GetSchemaDiff(
                        new SchemaDiffOptions { IgnoreTables = ["__EFMigrationsHistory"] },
                        [.. ModelTypes]));

                return Results.Ok(
                    new ForumState(
                        context.Get<BoardInfo>().AppVersion,
                        context.GetRepository<Registry>().GetDbVersion(),
                        [.. context.GetRepository<Board>().Get(b => true).Select(b => b.Name)],
                        [.. context.GetRepository<Forum>().Get(f => true).Select(f => f.ID).Order()],
                        [.. context.GetRepository<User>().Get(u => true).Select(u => u.Name)],
                        [.. context.GetRepository<Topic>().Get(t => true).Select(t => t.TopicName)],
                        [.. context.GetRepository<Message>().Get(m => true).Select(m => m.MessageText)],
                        [.. schema.Changes.Select(c => $"{c.Type}: {c.Description}")],
                        errors));
            });

        app.MapPost(
            "/upgrade-test/save-settings",
            () =>
            {
                BoardContext.Current.Get<BoardSettingsService>().SaveRegistry(BoardContext.Current.BoardSettings);

                return Results.Ok();
            });

        app.MapGet(
            "/upgrade-test/whoami",
            () => Results.Text(BoardContext.Current.IsGuest ? string.Empty : BoardContext.Current.PageUser.Name));

        app.MapPost(
            "/upgrade-test/login",
            async (string name, string password, SignInManager<AspNetUsers> signInManager) =>
                (await signInManager.PasswordSignInAsync(name, password, false, false)).Succeeded
                    ? Results.Ok()
                    : Results.Unauthorized());
    }

    /// <summary>
    /// The tables of the forum: the models of YAF.Types.
    /// </summary>
    private static IEnumerable<Type> ModelTypes =>
        typeof(Board).Assembly.GetTypes().Where(
            t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
                 && typeof(IEntity).IsAssignableFrom(t)
                 && t.Namespace is "YAF.Types.Models" or "YAF.Types.Models.Identity");

    /// <summary>
    /// The web root of the test: links to the folders of the wwwroot of the forum (languages, resources and static
    /// files), and its own folder for the uploads, which must not end up in the wwwroot of the forum. A search index
    /// that is left there from 4.2.1 or older (now App_Data/Search_Data in the content root) is not linked, the forum
    /// would move it.
    /// </summary>
    private static string CreateWebRoot(string contentRoot)
    {
        var source = FindWebRoot();
        var webRoot = Path.Combine(contentRoot, "wwwroot");

        Directory.CreateDirectory(webRoot);

        foreach (var folder in Directory.GetDirectories(source))
        {
            var name = Path.GetFileName(folder);

            if (name is "Search_Data")
            {
                continue;
            }

            if (name is "uploads")
            {
                Directory.CreateDirectory(Path.Combine(webRoot, name));
                continue;
            }

            LinkFolder(Path.Combine(webRoot, name), folder);
        }

        foreach (var file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(webRoot, Path.GetFileName(file)));
        }

        return webRoot;
    }

    /// <summary>
    /// Links a folder: a junction on Windows (no admin rights needed), a symbolic link elsewhere.
    /// Deleting the web root deletes the link, not the folder.
    /// </summary>
    private static void LinkFolder(string link, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }

        using var process = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            })!;

        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new IOException($"The junction {link} could not be created: {process.StandardError.ReadToEnd()}");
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
            var header = this.cookies.GetCookieHeader(request.RequestUri!);

            if (header.Length > 0)
            {
                request.Headers.Add("Cookie", header);
            }

            var response = await base.SendAsync(request, cancellationToken);

            if (response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                foreach (var value in values)
                {
                    this.cookies.SetCookies(request.RequestUri!, value);
                }
            }

            return response;
        }
    }
}
