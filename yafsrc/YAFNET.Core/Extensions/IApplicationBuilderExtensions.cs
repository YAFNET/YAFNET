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

using System;
using System.IO;

using Autofac.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

using UAParser.Extensions;

using YAF.Core.Middleware;
using YAF.Core.Plugins;
using YAF.Core.Services;
using YAF.Types;
using YAF.Types.Objects;

namespace YAF.Core.Extensions;

/// <summary>
/// Extensions for the <see cref="IApplicationBuilder"/>.
/// </summary>
public static class IApplicationBuilderExtensions
{
    /// <param name="app">The application.</param>
    extension(IApplicationBuilder app)
    {
        /// <summary>
        /// Stores the Autofac root container of the application in <see cref="GlobalContainer"/> and sets the
        /// service locator of <see cref="ServiceLocatorAccess"/>.
        /// </summary>
        public void RegisterAutofac()
        {
            GlobalContainer.AutoFacContainer = app.ApplicationServices.GetAutofacRoot();

            ServiceLocatorAccess.CurrentServiceProvider = GlobalContainer.AutoFacContainer.Resolve<IServiceLocator>();
        }

        /// <summary>
        /// Adds the middlewares of the forum to the pipeline of a forum application: forwarded headers, security
        /// headers, response compression, static files, session, database initialization, the checks of banned
        /// IPs, user agents and countries, the url rewriting, routing, request localization, authentication,
        /// authorization, the error pages and the rate limiter.
        /// </summary>
        /// <param name="serviceLocator">The service locator.</param>
        public void UseYafCore(IServiceLocator serviceLocator)
        {
            // first: the client address of requests of trusted reverse proxies (only their forwarded headers are used)
            app.UseForwardedHeaders(
                ForwardedHeadersHelper.CreateOptions(serviceLocator.Get<BoardConfiguration>().TrustedProxies));

            app.UseAntiXssMiddleware();

            app.UseSecurityHeader(serviceLocator.Get<BoardConfiguration>());

            // before the static files, so the css and js files are compressed too
            app.UseResponseCompression();

            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    // files with a version (asp-append-version) get a new url when they change,
                    // all others (fonts and images from the css, uploaded images) only a week, so updates are loaded
                    ctx.Context.Response.Headers.CacheControl = ctx.Context.Request.Query.ContainsKey("v")
                        ? "public, max-age=31536000, immutable"
                        : "public, max-age=604800";

                    // an svg file opened on its own is a page of the forum: no scripts and no other files in it
                    // (uploaded logos are sanitized too), the same for the mail templates of the uploaded themes
                    if (ctx.File.Name.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)
                        || (ctx.File.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase)
                            && ctx.Context.Request.Path.StartsWithSegments("/css/themes", StringComparison.OrdinalIgnoreCase)))
                    {
                        // the inline styles are the colors of the image (logos of Illustrator use a style
                        // element), scripts stay blocked
#pragma warning disable S7039
                        ctx.Context.Response.Headers.ContentSecurityPolicy =
                            "default-src 'none'; style-src 'unsafe-inline'; img-src data:; sandbox";
#pragma warning restore S7039
                        ctx.Context.Response.Headers.XContentTypeOptions = "nosniff";
                    }
                }
            });

            UsePluginStaticFiles(app);

            app.UseSession();

            if (serviceLocator.Get<BoardConfiguration>().UseHttpsRedirection)
            {
                app.UseHttpsRedirection();
            }

            // not critical, a critical client hint makes chromium browsers request every first page twice,
            // the platform version is only needed for the (os) info of the active users.
            app.UseUserAgentClientHints(critical: false);

            SetConfig(serviceLocator.Get<BoardConfiguration>());

            WriteSearchIndexOnStop(app);

            app.UseMiddleware<InitializeDb>();

            // the commands of a request use one database connection
            app.UseMiddleware<RequestDbConnection>();

            app.Use(
                (httpContext, nextMiddleware) =>
                {
                    // app init notification...
                    serviceLocator.Get<IRaiseEvent>().RaiseIsolated(new HttpContextInitEvent(httpContext), null);

                    return nextMiddleware();
                });

            app.UseMiddleware<CheckBannedIps>();
            app.UseMiddleware<CheckBannedUserAgents>();
            app.UseMiddleware<CheckBannedCountries>();

            // search engines and bots get a session only for the request (when it is turned on)
            app.UseMiddleware<CrawlerSession>();

            // Redirect the old urls to the short urls, and rewrite /category/{id}/{name} to /Index?c={id}
            app.UseRewriter(CategoryRouteHelper.AddCategoryRules(
                new RewriteOptions().Add(new LegacyUrlRedirectRule(serviceLocator.Get<BoardConfiguration>().Area)),
                serviceLocator.Get<BoardConfiguration>().Area,
                serviceLocator.Get<IOptions<RouteOptions>>().Value));

            app.UseRouting();

            app.UseOutputCache();

            var localizationOptions = app.ApplicationServices.GetService<IOptions<RequestLocalizationOptions>>().Value;
            app.UseRequestLocalization(localizationOptions);

            app.UseResponseCaching();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseStatusCodePagesWithReExecute(GetErrorPath(serviceLocator.Get<BoardConfiguration>().Area));

            if (Config.UseRateLimiter)
            {
                app.UseRateLimiter();
            }
        }

        /// <summary>
        /// Uses the yaf core inside of a host application with its own pipeline (e.g. a CMS like Umbraco): the
        /// forum middlewares only run for the forum requests (see <see cref="YafRequestMatcher"/>), all other
        /// requests of the host application are not changed.
        /// </summary>
        /// <remarks>
        /// Call it after <c>UseRouting</c>, <c>UseAuthentication</c> and <c>UseAuthorization</c> of the host
        /// application, which also adds the static files, the forwarded headers (the trusted proxies of the board
        /// configuration are not used) and the https redirection. The forum languages are only used for the forum
        /// requests, the request localization of the host application is kept.
        /// </remarks>
        /// <param name="serviceLocator">The service locator.</param>
        /// <param name="isForumRequest">
        /// Returns true for a forum request, the default is <see cref="YafRequestMatcher.IsYafRequest"/>
        /// with the area of the board configuration.
        /// </param>
        /// <param name="configureForumRequests">
        /// Adds middlewares of the application for the forum requests (e.g. to create the forum user of a signed in
        /// account): they run after the install check, with the session, before the forum loads the user of the page.
        /// </param>
        public void UseYafCoreForArea(
            IServiceLocator serviceLocator,
            Func<HttpContext, bool> isForumRequest = null,
            Action<IApplicationBuilder> configureForumRequests = null)
        {
            var boardConfiguration = serviceLocator.Get<BoardConfiguration>();
            var area = boardConfiguration.Area;

            SetConfig(boardConfiguration);

            WriteSearchIndexOnStop(app);

            UsePluginStaticFiles(app);

            isForumRequest ??= context => YafRequestMatcher.IsYafRequest(context, area);

            // Redirect the old urls to the short urls, and rewrite /category/{id}/{name} to /Index?c={id};
            // after the routing of the host the rewriter routes the changed path again
            var rewriteOptions = CategoryRouteHelper.AddCategoryRules(
                new RewriteOptions().Add(new LegacyUrlRedirectRule(area)),
                area,
                serviceLocator.Get<IOptions<RouteOptions>>().Value);

            if (area.IsSet())
            {
                app.UseWhen(
                    context => YafRequestMatcher.IsForumPath(context.Request.Path, area),
                    forum =>
                    {
                        KeepRoutes(app, forum);

                        forum.UseRewriter(rewriteOptions);
                    });
            }
            else
            {
                app.UseRewriter(rewriteOptions);
            }

            var localizationOptions = RequestLocalizationHelper.SetForumCultures(new RequestLocalizationOptions());

            app.UseWhen(
                isForumRequest,
                forum =>
                {
                    KeepRoutes(app, forum);

                    forum.UseAntiXssMiddleware();

                    forum.UseSecurityHeader(boardConfiguration);

                    forum.UseResponseCompression();

                    forum.UseSession();

                    forum.UseUserAgentClientHints(critical: false);

                    forum.UseMiddleware<InitializeDb>();

                    // the commands of a request use one database connection
                    forum.UseMiddleware<RequestDbConnection>();

                    configureForumRequests?.Invoke(forum);

                    forum.Use(
                        (httpContext, nextMiddleware) =>
                        {
                            // app init notification...
                            serviceLocator.Get<IRaiseEvent>().RaiseIsolated(new HttpContextInitEvent(httpContext), null);

                            return nextMiddleware();
                        });

                    forum.UseMiddleware<CheckBannedIps>();
                    forum.UseMiddleware<CheckBannedUserAgents>();
                    forum.UseMiddleware<CheckBannedCountries>();

                    forum.UseMiddleware<CrawlerSession>();

                    // a host application with the output cache handles the cached responses of the forum already,
                    // a second output cache middleware is an error
                    forum.UseWhen(
                        context => context.Features.Get<IOutputCacheFeature>() is null,
                        cache => cache.UseOutputCache());

                    // the forum languages only for the forum
                    forum.UseRequestLocalization(localizationOptions);

                    forum.UseResponseCaching();

                    forum.UseStatusCodePagesWithReExecute(GetErrorPath(area));

                    if (Config.UseRateLimiter)
                    {
                        forum.UseRateLimiter();
                    }
                });
        }

        /// <summary>
        /// Serves the <c>/robots.txt</c> requests with the <see cref="RobotsTxtMiddleware"/>.
        /// </summary>
        /// <param name="env">The web host environment (its name is passed to the middleware).</param>
        /// <returns>The application builder.</returns>
        public IApplicationBuilder UseRobotsTxt(IWebHostEnvironment env
        )
        {
            return app.MapWhen(ctx => ctx.Request.Path.StartsWithSegments("/robots.txt"), b =>
                b.UseMiddleware<RobotsTxtMiddleware>(env.EnvironmentName));
        }
    }

    /// <summary>
    /// Lets the middlewares of a branch (<c>UseWhen</c>) that execute a request again with an other path (the url
    /// rewriting, the error page) find the endpoints of the application. <see cref="WebApplication"/> removes its
    /// routes from the branches, the changed path was not routed then and the page was not found.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <param name="branch">The builder of the branch.</param>
    private static void KeepRoutes(IApplicationBuilder app, IApplicationBuilder branch)
    {
        // the key is internal in ASP.NET Core (RerouteHelper.GlobalRouteBuilderKey)
        const string routeBuilderKey = "__GlobalEndpointRouteBuilder";

        if (app.Properties.TryGetValue(routeBuilderKey, out var routeBuilder))
        {
            branch.Properties[routeBuilderKey] = routeBuilder;
        }
    }

    /// <summary>
    /// Gets the path of the error page: below the area of the forum, if it has one.
    /// </summary>
    /// <param name="area">The area of the forum, can be empty.</param>
    /// <returns>The path.</returns>
    private static string GetErrorPath(string area)
    {
        return area.IsSet() ? $"/{area}/error" : "/error";
    }

    /// <summary>
    /// When the application stops, waits (at most 10 seconds) until the search index changes of the last requests
    /// are written: the background worker writes them after the request. When it has stopped, the shared searchers
    /// of the index are closed.
    /// </summary>
    /// <param name="app">The application builder.</param>
    private static void WriteSearchIndexOnStop(IApplicationBuilder app)
    {
        var lifetime = app.ApplicationServices.GetService<IHostApplicationLifetime>();

        lifetime?.ApplicationStopping.Register(() => Search.WaitForPendingWrites(TimeSpan.FromSeconds(10)));
        lifetime?.ApplicationStopped.Register(Search.CloseSearchers);
    }

    /// <summary>
    /// Serves the static files of the plugins: the wwwroot folder next to a plugin assembly at /plugins/{name}/.
    /// </summary>
    /// <param name="app">The application builder.</param>
    private static void UsePluginStaticFiles(IApplicationBuilder app)
    {
        foreach (var plugin in ForumPlugins.Plugins.Where(p => Directory.Exists(p.WebRootFolder)))
        {
            app.UseStaticFiles(
                new StaticFileOptions
                {
                    FileProvider = new PhysicalFileProvider(plugin.WebRootFolder),
                    RequestPath = $"/plugins/{plugin.Name}",
                    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl =
                                                   ctx.Context.Request.Query.ContainsKey("v")
                                                       ? "public, max-age=31536000, immutable"
                                                       : "public, max-age=604800"
                });
        }
    }

    /// <summary>
    /// Sets the static configuration of the forum.
    /// </summary>
    /// <param name="boardConfiguration">The board configuration.</param>
    private static void SetConfig(BoardConfiguration boardConfiguration)
    {
        // Database Connection String
        Config.DatabaseObjectQualifier = boardConfiguration.DatabaseObjectQualifier;
        Config.SqlCommandTimeout = boardConfiguration.SqlCommandTimeout;
        Config.DatabaseOwner = boardConfiguration.DatabaseOwner;
        Config.BoardID = boardConfiguration.BoardID;
        Config.CategoryID = boardConfiguration.CategoryID;
        Config.UrlRewritingMode = boardConfiguration.UrlRewritingMode;

        // Legacy Settings
        Config.LegacyMembershipHashAlgorithmType =
            boardConfiguration.LegacyMembershipHashAlgorithmType;
        Config.LegacyMembershipHashCase = boardConfiguration.LegacyMembershipHashCase;
        Config.LegacyMembershipHashHex = boardConfiguration.LegacyMembershipHashHex;
        Config.UseRateLimiter = boardConfiguration.UseRateLimiter;
    }
}
