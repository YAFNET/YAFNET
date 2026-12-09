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

using System;

namespace YAF.Core.Middleware;

using System.IO;
using System.Threading.Tasks;

/// <summary>
/// Middleware that serves <c>/robots.txt</c>: the file <c>robots.{environment}.txt</c> or <c>robots.txt</c> of the
/// resources folder, or a default that allows everything. The sample domain <c>https://www.mydomain.com</c> in the file
/// is replaced with the base URL of the forum.
/// </summary>
public class RobotsTxtMiddleware : IHaveServiceLocator
{
    /// <summary>
    /// The default robots.txt content
    /// </summary>
    private const string Default = "User-Agent: *\nAllow: /";

    /// <summary>
    /// The name of the hosting environment (e.g. <c>Development</c>).
    /// </summary>
    private readonly string environmentName;

    /// <summary>
    /// The next middleware.
    /// </summary>
    private readonly RequestDelegate next;

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="RobotsTxtMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next middleware.</param>
    /// <param name="environmentName">Name of the environment.</param>
    /// <param name="serviceLocator">The service locator.</param>
    public RobotsTxtMiddleware(RequestDelegate next,
        string environmentName,
        IServiceLocator serviceLocator)
    {
        this.next = next;
        this.environmentName = environmentName;
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Writes the robots.txt for a <c>/robots.txt</c> request, otherwise calls the next middleware.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>A task that represents the processing of the request.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/robots.txt"))
        {
            var generalRobotsTxt = Path.Combine(BoardContext.Current.Get<BoardInfo>().WebRootPath,
                BoardContext.Current.Get<BoardFolders>().Resources, "robots.txt");
            var environmentRobotsTxt = Path.Combine(BoardContext.Current.Get<BoardInfo>().WebRootPath,
                BoardContext.Current.Get<BoardFolders>().Resources, $"robots.{this.environmentName}.txt");

            string output;

            // try environment first
            if (File.Exists(environmentRobotsTxt))
            {
                output = await File.ReadAllTextAsync(environmentRobotsTxt, context.RequestAborted);
            }
            // then robots.txt
            else if (File.Exists(generalRobotsTxt))
            {
                output = await File.ReadAllTextAsync(generalRobotsTxt, context.RequestAborted);
            }
            // then just a general default
            else
            {
                output = Default;
            }

            // replace default sitemap url
            if (output.Contains("https://www.mydomain.com/", StringComparison.CurrentCultureIgnoreCase))
            {
                output = output.Replace("https://www.mydomain.com", $"{this.Get<BoardInfo>().ForumBaseUrl}");
            }

            context.Response.ContentType = "text/plain";
            await context.Response.WriteAsync(output, context.RequestAborted);
        }
        else
        {
            await this.next(context);
        }
    }
}