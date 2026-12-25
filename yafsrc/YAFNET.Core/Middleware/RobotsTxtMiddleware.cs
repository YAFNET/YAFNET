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

namespace YAF.Core.Middleware;

using System.IO;
using System.Threading.Tasks;

/// <summary>
/// Middleware that serves <c>/robots.txt</c>: the file <c>robots.{environment}.txt</c> or <c>robots.txt</c> of the
/// resources folder, or a default that allows everything. The sample domain <c>https://www.mydomain.com</c> in the file
/// is replaced with the base URL of the forum.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="environmentName">The name of the environment (e.g. Production).</param>
/// <param name="boardInfo">The board info.</param>
/// <param name="boardFolders">The board folders.</param>
public class RobotsTxtMiddleware(
    RequestDelegate next,
    string environmentName,
    BoardInfo boardInfo,
    BoardFolders boardFolders)
{
    /// <summary>
    /// The default robots.txt content
    /// </summary>
    private const string Default = "User-Agent: *\nAllow: /";

    /// <summary>
    /// Writes the robots.txt for a <c>/robots.txt</c> request, otherwise calls the next middleware.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>A task that represents the processing of the request.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/robots.txt"))
        {
            var generalRobotsTxt = Path.Combine(boardInfo.WebRootPath,
                boardFolders.Resources, "robots.txt");
            var environmentRobotsTxt = Path.Combine(boardInfo.WebRootPath,
                boardFolders.Resources, $"robots.{environmentName}.txt");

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
                output = output.Replace("https://www.mydomain.com", $"{boardInfo.ForumBaseUrl}");
            }

            context.Response.ContentType = "text/plain";
            await context.Response.WriteAsync(output, context.RequestAborted);
        }
        else
        {
            await next(context);
        }
    }
}