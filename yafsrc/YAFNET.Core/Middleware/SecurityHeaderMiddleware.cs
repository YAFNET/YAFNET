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

using System.IO;

using YAF.Types.Objects;

namespace YAF.Core.Middleware;

using System;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

/// <summary>
/// Middleware that adds the security headers of the <see cref="BoardConfiguration"/> (<c>X-Frame-Options</c>,
/// <c>X-Content-Type-Options</c>, <c>Referrer-Policy</c> and <c>Content-Security-Policy</c>) to the responses of the
/// pages (not to requests of files with an extension).
/// </summary>
public class SecurityHeaderMiddleware
{
    /// <summary>
    /// The next middleware.
    /// </summary>
    private readonly RequestDelegate next;

    /// <summary>
    /// The board configuration
    /// </summary>
    private readonly BoardConfiguration boardConfig;

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityHeaderMiddleware"/> class.
    /// </summary>
    /// <param name="requestDelegate">The request delegate.</param>
    /// <param name="boardConfiguration">The board configuration.</param>
    /// <exception cref="ArgumentNullException">requestDelegate</exception>
    public SecurityHeaderMiddleware(RequestDelegate requestDelegate, BoardConfiguration boardConfiguration)
    {
        this.next = requestDelegate ?? throw new ArgumentNullException(nameof(requestDelegate));
        this.boardConfig = boardConfiguration;
    }

    /// <summary>
    /// Adds the security headers to the response of a page request and calls the next middleware. The content security
    /// policy is only added if it is configured, with the base address of the request appended.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>A task that represents the processing of the request.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        if (Path.GetExtension(context.Request.Path).IsSet())
        {
            return this.next.Invoke(context);
        }

        context.Response.Headers.Append("X-Frame-Options", this.boardConfig.XFrameOptions);

        context.Response.Headers.Append("X-Content-Type-Options", this.boardConfig.XContentTypeOptions);

        context.Response.Headers.Append("Referrer-Policy", this.boardConfig.ReferrerPolicy);

        var baseUrl = context.Request.BaseAuthority();

        if (this.boardConfig.ContentSecurityPolicy.IsNotSet())
        {
            return this.next.Invoke(context);
        }

        var csp = $"{this.boardConfig.ContentSecurityPolicy} {baseUrl};";
        context.Response.Headers.Append("Content-Security-Policy",
            new[] { csp });

        return this.next.Invoke(context);
    }
}

/// <summary>
/// Adds the <see cref="SecurityHeaderMiddleware"/> to the request pipeline.
/// </summary>
public static class SecurityHeaderMiddlewareExtension
{
    /// <summary>
    /// Uses the security header.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <param name="boardConfiguration">The board configuration.</param>
    /// <returns>The <paramref name="builder"/>.</returns>
    public static IApplicationBuilder UseSecurityHeader(this IApplicationBuilder builder,
        BoardConfiguration boardConfiguration)
    {
        return builder.UseMiddleware<SecurityHeaderMiddleware>(boardConfiguration);
    }
}