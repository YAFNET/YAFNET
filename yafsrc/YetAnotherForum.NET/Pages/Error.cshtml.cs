/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace YAF.Pages;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;

using YAF.Core.Context;

using YAF.Types.Extensions;

/// <summary>
/// The error page: the errors of the forum and the status codes without a page (e.g. 404, 403 or the 429 of
/// the rate limiter) are executed again on it.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
// a failed post is executed again on this page, it only shows the error and changes nothing
#pragma warning disable S4502
[IgnoreAntiforgeryToken]
#pragma warning restore S4502
// the page of a request the rate limiter refused (429) is executed again with the same limit: it was refused too
// and the browser showed its own empty error page
[DisableRateLimiting]
public class ErrorModel : ForumPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ErrorModel"/> class.
    /// </summary>
    /// <param name="logger">
    /// The logger.
    /// </param>
    public ErrorModel(ILogger<ErrorModel> logger)
        : base("Error", ForumPages.Error)
    {
    }

    /// <summary>
    /// Gets or sets the status code of the error (500 for an error of the forum).
    /// </summary>
    public int ErrorCode { get; set; }

    /// <summary>
    /// Gets or sets the icon of the error.
    /// </summary>
    public string Icon { get; set; } = "triangle-exclamation";

    /// <summary>
    /// Gets or sets the heading of the error.
    /// </summary>
    public string Title { get; set; } = "Forum Error";

    /// <summary>
    /// Gets or sets the error message.
    /// </summary>
    /// <value>The error message.</value>
    public string ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the stack trace of the error, only for host admins.
    /// </summary>
    public string ErrorDescription { get; set; }

    /// <summary>
    /// Gets or sets the address of the request that failed, to try it again (only a GET request).
    /// </summary>
    public string RetryUrl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the hint to contact the administrator is shown.
    /// </summary>
    public bool ShowContactHint { get; set; }

    /// <summary>
    /// The on get.
    /// </summary>
    public IActionResult OnGet()
    {
        return this.ShowError();
    }

    /// <summary>
    /// Called when [post].
    /// </summary>
    /// <returns>IActionResult.</returns>
    public IActionResult OnPost()
    {
        return this.ShowError();
    }

    /// <summary>
    /// Gets a localized text, the error can be in the board context itself: then the English text is used.
    /// </summary>
    /// <param name="tag">The tag of the text in the INFO section.</param>
    /// <param name="english">The English text.</param>
    public string InfoText(string tag, string english)
    {
        try
        {
            var text = this.GetText("INFO", tag);

            return text.IsSet() ? text : english;
        }
        catch (Exception)
        {
            return english;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the current user is a host admin (the error can be in the board context
    /// itself: then the details are not shown).
    /// </summary>
    private static bool IsHostAdmin()
    {
        try
        {
            return BoardContext.Current?.PageUser?.UserFlags.IsHostAdmin == true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Shows the error.
    /// </summary>
    /// <returns>IActionResult.</returns>
    private PageResult ShowError()
    {
        // the request that failed, when the status code is executed again on this page (with the same method)
        var reExecute = this.HttpContext.Features.Get<IStatusCodeReExecuteFeature>();

        if (reExecute is not null && HttpMethods.IsGet(this.Request.Method))
        {
            this.RetryUrl = $"{reExecute.OriginalPathBase}{reExecute.OriginalPath}{reExecute.OriginalQueryString}";
        }

        this.ErrorCode = this.Response.StatusCode;

        // an error of the startup (no connection to the database, a database of a newer version): the middleware
        // redirects here with the message, it was never shown
        var startupException = this.HttpContext.Session.GetString("StartupException");

        if (startupException.IsSet())
        {
            this.HttpContext.Session.Remove("StartupException");

            this.ErrorCode = StatusCodes.Status500InternalServerError;
            this.ErrorMessage = startupException;
            this.RetryUrl = null;

            return this.Page();
        }

        switch (this.Response.StatusCode)
        {
            case StatusCodes.Status404NotFound:
                this.Icon = "compass";
                this.Title = this.InfoText("404_HEADER", "Page not found");
                this.ErrorMessage = this.InfoText("404_TITLE", "Oops! The page you're looking for doesn't exist.");
                this.RetryUrl = null;

                return this.Page();
            case StatusCodes.Status403Forbidden:
                this.Icon = "lock";
                this.Title = this.InfoText("TITLE_ACCESSDENIED", "Access Denied");
                this.ErrorMessage = this.InfoText("ACCESSDENIED", "You tried to enter an area where you didn't have access.");
                this.RetryUrl = null;

                return this.Page();
            case StatusCodes.Status429TooManyRequests:
                this.Icon = "hourglass-half";
                this.Title = this.InfoText("429_HEADER", "Too many requests");
                this.ErrorMessage = this.InfoText(
                    "429_TITLE",
                    "You sent too many requests in a short time. Please wait a minute and try again.");

                return this.Page();
        }

        this.ShowContactHint = true;

        var exceptionHandlerPathFeature =
            this.HttpContext.Features.Get<IExceptionHandlerPathFeature>();

        if (exceptionHandlerPathFeature is null)
        {
            // another status code without a page (e.g. 400 or 405), or the page was opened directly
            if (this.ErrorCode < 400)
            {
                this.ErrorCode = StatusCodes.Status500InternalServerError;
            }

            this.ErrorMessage = "Something went wrong while processing your request.";

            return this.Page();
        }

        this.ErrorCode = StatusCodes.Status500InternalServerError;
        this.RetryUrl = HttpMethods.IsGet(this.Request.Method) ? exceptionHandlerPathFeature.Path : null;

        var error = exceptionHandlerPathFeature.Error;

        this.Get<ILogger<ErrorModel>>().Error(error, error.Message);

        // the message and the stack trace show internals (paths, sql, settings): only the host admins see
        // them, the others a general message (the error is in the event log)
        if (!IsHostAdmin())
        {
            this.ErrorMessage = "Something went wrong while processing your request.";

            return this.Page();
        }

        this.ErrorMessage = error.Message;
        this.ErrorDescription = error.StackTrace;

        return this.Page();
    }
}