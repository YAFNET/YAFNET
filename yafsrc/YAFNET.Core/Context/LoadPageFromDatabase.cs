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

namespace YAF.Core.Context;

using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;

using Microsoft.AspNetCore.Routing;

using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// Loads the page data of the request from the database (<see cref="InitPageLoadEvent"/>): the permissions, the
/// forum user (the guest user if the user can't be loaded), the category, forum, topic and message of the page.
/// It also updates the active user (the page the user looks at) and creates a missing forum user.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerContext, null, typeof(IHandleEvent<InitPageLoadEvent>))]
public class LoadPageFromDatabase : IHandleEvent<InitPageLoadEvent>, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoadPageFromDatabase"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="dataCache">The data cache.</param>
    /// <param name="endpointSources">The endpoint sources.</param>
    public LoadPageFromDatabase(
        IServiceLocator serviceLocator, ILogger<LoadPageFromDatabase> logger, IDataCache dataCache, IEnumerable<EndpointDataSource> endpointSources)
    {
        this.ServiceLocator = serviceLocator;
        this.Logger = logger;
        this.DataCache = dataCache;
        this.EndpointSources = endpointSources
            .SelectMany(es => es.Endpoints).Where(x => x.DisplayName != null)
            .Select(x => x.DisplayName.Replace("Page: ", "")).OrderByDescending(x => x);
    }

    /// <summary>
    /// Gets or sets the display names of the page endpoints (without the prefix <c>Page: </c>), used to find
    /// the forum page of the request path.
    /// </summary>
    /// <value>The display names of the page endpoints.</value>
    public IEnumerable<string> EndpointSources { get; set; }

    /// <summary>
    /// Gets or sets the logger.
    /// </summary>
    /// <value>
    /// The logger.
    /// </value>
    public ILogger Logger { get; set; }

    /// <summary>
    /// Gets or sets the data cache.
    /// </summary>
    public IDataCache DataCache { get; set; }

    /// <summary>
    ///   Gets the order of the handler: after the request information and query values (10).
    /// </summary>
    public int Order => 1000;

    /// <summary>
    ///   Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Loads the page data into <paramref name="event"/>. A failure is logged and thrown again, the page can't be
    /// shown without the page data.
    /// </summary>
    /// <param name="event">
    ///     The event that collects the page data.
    /// </param>
    public void Handle(InitPageLoadEvent @event)
    {
        try
        {
            string userKey = null;

            var context = this.Get<IHttpContextAccessor>().HttpContext;

            var ipAddress = context.GetUserRealIPAddress();

            if (BoardContext.Current.MembershipUser != null)
            {
                userKey = BoardContext.Current.MembershipUser.Id;
            }

            var tries = 0;
            Tuple<PageLoad, User, Category, Forum, Topic, Message> pageRow;

            var path = context!.Request.Path.ToString();

            string forumPage;

            try
            {
                if (!path.Equals("/"))
                {
                    // the url of a page can differ from its name (e.g. /topic/1/name is the page Posts)
                    var routedPage = context.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>()?.ViewEnginePath;

                    var endpointPath = this.EndpointSources.Where(path.Contains).ToList();

                    try
                    {
                        var pageSource = endpointPath.Count != 0 ? endpointPath[0] : path;

                        forumPage = (routedPage.IsSet() ? routedPage : pageSource).ToPageName().ToString();
                    }
                    catch (Exception)
                    {
                        forumPage = string.Empty;
                    }
                }
                else
                {
                    forumPage = string.Empty;
                }
            }
            catch (Exception)
            {
                forumPage = string.Empty;
            }

            var referer = context!.Request.Headers.Referer.ToString();

            var country = string.Empty;

            if (this.Get<IGeoIpCountryService>().DatabaseExists())
            {
                country = this.Get<IGeoIpCountryService>().GetCountry(ipAddress).CountryCode;
            }

            do
            {
                pageRow = this.Get<DataBroker>().GetPageLoad(
                    context.Session.Id,
                    BoardContext.Current.PageBoardID,
                    userKey,
                    ipAddress,
                    path.Truncate(500),
                    referer.Truncate(500),
                    country,
                    forumPage,
                    @event.UserRequestData.Browser.Truncate(50),
                    @event.UserRequestData.Platform.Truncate(50),
                    @event.UserRequestData.UserAgent.Truncate(300),
                    @event.PageQueryData.CategoryID,
                    @event.PageQueryData.ForumID,
                    @event.PageQueryData.TopicID,
                    @event.PageQueryData.MessageID,
                    @event.UserRequestData.IsSearchEngine,
                    @event.UserRequestData.DontTrack
                    || this.IsFirstGuestRequest(context, userKey, @event.UserRequestData.IsSearchEngine),
                    IsBackgroundRequest(context));

                // if the user doesn't exist create the user...
                if (userKey != null && pageRow == null && !this.Get<IAspNetRolesHelper>().DidCreateForumUser(
                        BoardContext.Current.MembershipUser,
                        BoardContext.Current.PageBoardID))
                {
                    throw new ArgumentException("Failed to create new user.");
                }

                if (pageRow is not null && pageRow.Item1 == null)
                {
                    if (pageRow.Item2 != null)
                    {
                        // FIX user roles ?!
                        this.Get<IAspNetRolesHelper>().SetupUserRolesAsync(
                            BoardContext.Current.PageBoardID,
                            BoardContext.Current.MembershipUser).GetAwaiter().GetResult();

                        this.Get<IAspNetRolesHelper>().DidCreateForumUser(
                            BoardContext.Current.MembershipUser,
                            BoardContext.Current.PageBoardID);
                    }

                    pageRow = null;
                }

#pragma warning disable S2583 // Conditionally executed code should be reachable
                if (tries++ < 2)
                {
                    continue;
                }
#pragma warning restore S2583 // Conditionally executed code should be reachable

                if (userKey != null && pageRow == null)
                {
                    // probably no permissions, use guest user instead...
                    userKey = null;
                    continue;
                }

                // fail...
                break;
            } while (pageRow == null);

            // add all loaded page data into our data dictionary...
            @event.PageLoadData = pageRow ?? throw new ArgumentException("Unable to find the Guest User!");

            // update Query Data
            @event.PageQueryData.CategoryID = pageRow.Item3?.ID ?? 0;

            // add all loaded page data into our data dictionary...
            if (pageRow.Item4 != null)
            {
                @event.PageQueryData.ForumID = pageRow.Item4.ID;
            }

            if (pageRow.Item5 != null)
            {
                @event.PageQueryData.TopicID = pageRow.Item5.ID;
            }

            const string cookieName = "YAF-Theme";

            // Set theme mode
            if (context.Request.Cookies[cookieName] != null &&
                context.Request.Cookies[cookieName].IsSet() &&
                (context.Request.Cookies[cookieName] == "dark" ||
                 context.Request.Cookies[cookieName] == "auto"))
            {
                pageRow.Item2.DarkMode = true;
            }
            else
            {
                pageRow.Item2.DarkMode = false;
            }

            // clear active users list
            if (@event.PageLoadData.Item1.ActiveUpdate)
            {
                // purge the cache if something has changed...
                this.DataCache.Remove(Constants.Cache.UsersOnlineStatus);
            }
        }

        catch (Exception x)
        {
            // log the exception...
            this.Logger.Error(
                x,
                $"Failure Initializing User/Page (URL: {this.Get<IHttpContextAccessor>().HttpContext.Request.GetDisplayUrl()}).");

            // re-throw the exception: the page can't be shown without the page data
            // (a redirect can't be returned from here, the page would continue with missing data)
            throw;
        }
    }

    /// <summary>
    /// A guest is an active user from the second request on, when the browser sends the session cookie back: a bot
    /// that keeps no cookies (e.g. a headless browser behind changing proxy addresses) would start a new session
    /// with every request and fill the active users with guests that are no visitors. Signed in users and search
    /// engines (they are found by the browser and the address) are tracked from the first request.
    /// </summary>
    /// <param name="context">The context of the request.</param>
    /// <param name="userKey">The key of the signed in user, null for a guest.</param>
    /// <param name="isCrawler">Whether the request comes from a search engine crawler.</param>
    /// <returns><see langword="true"/> if the request is the first request of a guest (no session cookie).</returns>
    private bool IsFirstGuestRequest(HttpContext context, string userKey, bool isCrawler)
    {
        if (userKey != null || isCrawler)
        {
            return false;
        }

        var cookieName = this.Get<IOptions<SessionOptions>>().Value.Cookie.Name;

        return !context.Request.Cookies.ContainsKey(cookieName);
    }

    /// <summary>
    /// A request that is no page (e.g. the api: the hover card of a user name, a thank you) or a GET request of a
    /// named page handler is a request of the script of an open page (e.g. the refresh of the forums of the board
    /// index, load more, a dialog): it is no visit, the active users keep the page they look at.
    /// </summary>
    /// <param name="context">The context of the request.</param>
    /// <returns><see langword="true"/> if the request is a background request of a page.</returns>
    private static bool IsBackgroundRequest(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>() is null)
        {
            return true;
        }

        if (!HttpMethods.IsGet(context.Request.Method))
        {
            return false;
        }

        var handler = context.GetRouteValue("handler")?.ToString();

        return handler.IsSet() || context.Request.Query["handler"].ToString().IsSet();
    }
}