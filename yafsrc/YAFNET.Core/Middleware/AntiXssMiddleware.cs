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

namespace YAF.Core.Middleware;

using System;
using System.IO;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;

/// <summary>
/// Rejects requests with dangerous markup (cross-site scripting) in the path, the query string or the body with
/// <c>400 Bad Request</c>. The body of the API, profile, admin and album image requests is not checked.
/// By https://www.loginradius.com/blog/async/anti-xss-middleware-asp-core/
/// </summary>
public class AntiXssMiddleware
{
    /// <summary>
    /// The status code of a rejected request.
    /// </summary>
    private const int StatusCode = (int)HttpStatusCode.BadRequest;

    /// <summary>
    /// The next middleware.
    /// </summary>
    private readonly RequestDelegate next;

    /// <summary>
    /// The error response that is sent for a rejected request.
    /// </summary>
    private ErrorResponse error;

    /// <summary>
    /// Initializes a new instance of the <see cref="AntiXssMiddleware" /> class.
    /// </summary>
    /// <param name="requestDelegate">The request delegate.</param>
    /// <exception cref="System.ArgumentNullException">requestDelegate</exception>
    public AntiXssMiddleware(RequestDelegate requestDelegate)
    {
        this.next = requestDelegate ?? throw new ArgumentNullException(nameof(requestDelegate));
    }

    /// <summary>
    /// Checks the path, the query string and (except for the pages that may post markup) the body of the request
    /// and responds with an error if one of them is dangerous, otherwise calls the next middleware.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>A task that represents the processing of the request.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        // Check XSS in URL
        if (context.Request.Path.Value.IsSet())
        {
            var url = context.Request.Path.Value;

            if (CrossSiteScriptingValidation.IsDangerousString(url, out _))
            {
                await this.RespondWithAnErrorAsync(context).ConfigureAwait(false);
                return;
            }
        }

        // Check XSS in query string
        if (context.Request.QueryString.Value.IsSet())
        {
            var queryString = WebUtility.UrlDecode(context.Request.QueryString.Value);

            if (CrossSiteScriptingValidation.IsDangerousString(queryString, out _))
            {
                await this.RespondWithAnErrorAsync(context).ConfigureAwait(false);
                return;
            }
        }

        // pages that may post markup (editors, templates, uploads), their body is not checked
        // and not read into memory (file uploads)
        var path = context.Request.Path.Value;

        if (path != null && (path.Contains("/api") || path.Contains("/Profile/") || path.Contains("/Admin/")
                             || path.Contains("/EditAlbumImages/")))
        {
            await this.next(context).ConfigureAwait(false);
            return;
        }

        // Check XSS in request content
        var originalBody = context.Request.Body;
        try
        {
            var content = await ReadRequestBodyAsync(context);

            if (CrossSiteScriptingValidation.IsDangerousString(content, out _))
            {
                await this.RespondWithAnErrorAsync(context).ConfigureAwait(false);
                return;
            }

            await this.next(context).ConfigureAwait(false);
        }
        finally
        {
            context.Request.Body = originalBody;
        }
    }

    /// <summary>
    /// Reads the request body as UTF-8 text. The body is buffered in memory and rewound, so the next middleware
    /// can read it again.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The content of the request body.</returns>
    private async static Task<string> ReadRequestBodyAsync(HttpContext context)
    {
        var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer, context.RequestAborted);
        context.Request.Body = buffer;
        buffer.Position = 0;

        var encoding = Encoding.UTF8;

        var requestContent = await new StreamReader(buffer, encoding).ReadToEndAsync(context.RequestAborted);
        context.Request.Body.Position = 0;

        return requestContent;
    }

    /// <summary>
    /// Responds with <c>400 Bad Request</c> and an <see cref="ErrorResponse"/> as JSON.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>A task that represents the writing of the response.</returns>
    private Task RespondWithAnErrorAsync(HttpContext context)
    {
        context.Response.Clear();
        context.Response.Headers.AddHeaders();
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.StatusCode = StatusCode;

        this.error ??= new ErrorResponse { Description = "Error from AntiXssMiddleware", ErrorCode = StatusCode };

        return context.Response.WriteAsync(this.error.ToJson(), context.RequestAborted);
    }
}

/// <summary>
/// Adds the <see cref="AntiXssMiddleware"/> to the request pipeline.
/// </summary>
public static class AntiXssMiddlewareExtension
{
    /// <summary>
    /// Uses the anti XSS middleware.
    /// </summary>
    /// <param name="builder">The builder.</param>
    /// <returns>The <paramref name="builder"/>.</returns>
    public static IApplicationBuilder UseAntiXssMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AntiXssMiddleware>();
    }
}

/// <summary>
/// The JSON response of a request that the <see cref="AntiXssMiddleware"/> rejected.
/// </summary>
public class ErrorResponse
{
    /// <summary>
    /// Gets or sets the error code.
    /// </summary>
    /// <value>The error code.</value>
    public int ErrorCode { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    /// <value>The description.</value>
    public string Description { get; set; }
}