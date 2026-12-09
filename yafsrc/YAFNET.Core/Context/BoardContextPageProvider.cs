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

using System;

/// <summary>
/// Provides the <see cref="BoardContext"/> of the current request: one instance per request (kept in the items of
/// the HTTP context and disposed with the response), one global instance outside of a request.
/// </summary>
public class BoardContextPageProvider : IReadOnlyProvider<BoardContext>
{
    /// <summary>
    /// The key of the board context of a request in HttpContext.Items.
    /// </summary>
    public const string PageBoardContextName = "YAF.BoardContext";

    /// <summary>
    /// The instance that is used outside of a request.
    /// </summary>
    private BoardContext globalInstance;

    /// <summary>
    /// The parent scope of the request lifetime scopes of the contexts.
    /// </summary>
    private readonly ILifetimeScope lifetimeScope;

    /// <summary>
    /// The service that injects the properties of a new context.
    /// </summary>
    private readonly IInjectServices injectServices;

    private readonly IHttpContextAccessor httpContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="BoardContextPageProvider"/> class.
    /// </summary>
    /// <param name="lifetimeScope">
    /// The parent scope of the request lifetime scopes of the contexts.
    /// </param>
    /// <param name="injectServices">
    /// The service that injects the properties of a new context.
    /// </param>
    /// <param name="httpContextAccessor">The HTTP context accessor.</param>
    public BoardContextPageProvider(ILifetimeScope lifetimeScope, IInjectServices injectServices, IHttpContextAccessor httpContextAccessor)
    {
        this.lifetimeScope = lifetimeScope;
        this.injectServices = injectServices;
        this.httpContext = httpContextAccessor;
    }

    /// <summary>
    /// Gets the board context of the current request, created on the first access.
    /// </summary>
    public BoardContext Instance
    {
        get
        {
            if (this.httpContext.HttpContext == null)
            {
                return this.globalInstance ??= this.CreateContextInstance();
            }

            // TryGetValue: the items of a hub connection with long polling (a copy of the request) are a dictionary
            // that throws for a missing key
            if (this.httpContext.HttpContext.Items.TryGetValue(PageBoardContextName, out var item) && item is BoardContext context)
            {
                return context;
            }

            var pageInstance = this.CreateContextInstance();

            try
            {
                // make sure it's put back in the page...
                this.httpContext.HttpContext.Items[PageBoardContextName] = pageInstance;
            }
            catch (Exception)
            {
                // Ignore
            }

            // the instance owns the lifetime scope of this request, release it when the response completes
            this.httpContext.HttpContext.Response.RegisterForDispose(pageInstance);

            return pageInstance;
        }
    }

    /// <summary>
    /// Creates a board context with a new request lifetime scope and injects its properties.
    /// </summary>
    /// <returns>
    /// The new <see cref="BoardContext"/>.
    /// </returns>
    private BoardContext CreateContextInstance()
    {
        var lifetimeContainer = this.lifetimeScope.BeginLifetimeScope(MatchingScopeLifetimeTags.RequestLifetimeScopeTag);

        var instance = new BoardContext(lifetimeContainer);
        this.injectServices.Inject(instance);

        return instance;
    }
}