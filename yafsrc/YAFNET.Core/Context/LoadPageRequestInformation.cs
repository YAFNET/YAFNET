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

using YAF.Types.Attributes;

/// <summary>
/// Adds the request information to the page data (<see cref="InitPageLoadEvent"/>): browser, platform, user agent,
/// whether the request comes from a search engine and whether it is not tracked in the active users.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerContext, null, typeof(IHandleEvent<InitPageLoadEvent>))]
public class LoadPageRequestInformation : IHandleEvent<InitPageLoadEvent>, IHaveServiceLocator
{
    /// <summary>
    /// The client information of the user agent parser.
    /// </summary>
    private readonly IUAParserOutput userAgentParser;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadPageRequestInformation"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="accessor">
    /// The HTTP context accessor.
    /// </param>
    /// <param name="parser">
    /// The user agent parser.
    /// </param>
    public LoadPageRequestInformation(
        IServiceLocator serviceLocator,
        IHttpContextAccessor accessor,
        IUserAgentParser parser)
    {
        this.ServiceLocator = serviceLocator;

        if (accessor?.HttpContext != null)
        {
            this.HttpRequestBase = accessor.HttpContext.Request;
        }

        this.userAgentParser = parser.ClientInfo;
    }

    /// <summary>
    /// Gets or sets the current HTTP request.
    /// </summary>
    public HttpRequest HttpRequestBase { get; set; }

    /// <summary>
    ///   Gets the order of the handler: before the page data is loaded from the database (1000).
    /// </summary>
    public int Order => 10;

    /// <summary>
    ///   Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Adds the request information to the user request data of <paramref name="event"/> and sets the variable
    /// <c>DontTrack</c> of the board context (crawlers are not tracked if the board doesn't show them in the active users).
    /// </summary>
    /// <param name="event">The event that collects the page data.</param>
    public void Handle(InitPageLoadEvent @event)
    {
        if (this.userAgentParser == null)
        {
            return;
        }

        var browser = $"{this.userAgentParser.Browser.Family} {this.userAgentParser.Browser.Version}";
        var platform = this.userAgentParser.OS.ToString();

        var userAgent = this.HttpRequestBase != null ? this.HttpRequestBase.Headers.UserAgent.ToString() : string.Empty;

        var isSearchEngine = UserAgentHelper.SearchEngineSpiderName(userAgent);

        var doNotTrack = !this.Get<BoardSettings>().ShowCrawlersInActiveList && isSearchEngine;

        @event.UserRequestData.DontTrack = doNotTrack;
        @event.UserRequestData.UserAgent = userAgent;
        @event.UserRequestData.IsSearchEngine = isSearchEngine;
        @event.UserRequestData.Browser = browser;
        @event.UserRequestData.Platform = platform;

        BoardContext.Current.Vars["DontTrack"] = doNotTrack;
    }
}