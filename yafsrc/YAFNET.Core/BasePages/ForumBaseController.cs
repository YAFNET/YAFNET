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

namespace YAF.Core.BasePages;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;

/// <summary>
/// The base class of the MVC controllers of the forum (the api of the scripts).
/// </summary>
public abstract class ForumBaseController : Controller, IHaveServiceLocator, IHaveLocalization
{
    /// <summary>
    /// The Unicode Encoder
    /// </summary>
    private readonly UnicodeEncoder unicodeEncoder;

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumBaseController"/> class.
    /// </summary>
    protected ForumBaseController()
    {
        this.Get<IInjectServices>().Inject(this);

        // set the BoardContext ForumPage...
        BoardContext.Current.CurrentForumController = this;

        this.unicodeEncoder = new UnicodeEncoder();
    }

    /// <summary>
    ///   Gets the localization (the texts of the current language).
    /// </summary>
    public ILocalization Localization => this.Get<ILocalization>();

    /// <summary>
    ///   Gets the board context of the current request (<see cref="BoardContext.Current"/>).
    /// </summary>
    public BoardContext PageBoardContext => BoardContext.Current;

    /// <summary>
    ///   Gets the service locator of the current request.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Called before the action is executed: a suspended user can't change anything
    /// (the forum pages send the user to the info page, the actions are denied here).
    /// </summary>
    /// <param name="context">The action executing context.</param>
    /// <param name="next">The next filter or the action.</param>
    /// <returns>A task that completes when the action (or the denial) is done.</returns>
    public async override Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var method = context.HttpContext.Request.Method;

        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && this.PageBoardContext.IsSuspendedNow)
        {
            context.Result = this.StatusCode(StatusCodes.Status403Forbidden);
            return;
        }

        await next();
    }

    /// <summary>
    /// Encodes a string against XSS (HTML encoding of the unsafe characters).
    /// </summary>
    /// <param name="data">The value to encode.</param>
    /// <returns>The encoded string, or <see langword="null"/> if <paramref name="data"/> is not a string.</returns>
    public string HtmlEncode(object data)
    {
        return data is not string ? null : this.unicodeEncoder.XSSEncode(data.ToString());
    }
}