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

using System;

using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

/// <summary>
/// The base class of the pages of the installation wizard. Once the forum is installed they redirect to the
/// forum index.
/// </summary>
public class InstallPage : PageModel, IHaveServiceLocator
{
    /// <summary>
    ///     Gets the install service.
    /// </summary>
    public InstallService InstallService => this.Get<InstallService>();

    /// <summary>
    /// Gets a value indicating whether the forum is installed.
    /// </summary>
    public bool IsForumInstalled => this.InstallService.IsForumInstalled;

    /// <summary>
    ///     Gets the service locator of the current request.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Initializes a new instance of the <see cref="InstallPage"/> class.
    /// </summary>
    protected InstallPage()
    {
    }

    /// <summary>
    /// After the installation the install steps can't be used anymore (they would put the forum into
    /// the install mode, create an admin, send e-mails, ...), only the last step (complete) of a running
    /// installation. An installation that was not completed (the finish button was not clicked, the step
    /// stays in the cache) is ended: all pages were sent to the install steps and anyone could create an admin.
    /// </summary>
    /// <param name="context">The context of the handler, its result is set to the redirect to the forum index.</param>
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (!this.IsInstalled())
        {
            return;
        }

        if (this.Get<IDataCache>().Get("Install") is not null && context.HandlerMethod?.Name == "Complete")
        {
            return;
        }

        this.Get<IDataCache>().Remove("Install");

        context.Result = this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
    }

    /// <summary>
    /// Checks if the forum is installed (a database that can't be used yet is not installed).
    /// </summary>
    /// <returns><see langword="true"/> if the forum is installed; <see langword="false"/> if not or the check failed.</returns>
    private bool IsInstalled()
    {
        try
        {
            return this.IsForumInstalled;
        }
        catch (Exception)
        {
            return false;
        }
    }
}