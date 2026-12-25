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

using Microsoft.Extensions.Logging;

namespace YAF.Core.Middleware;

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using YAF.Core.Logger;
using YAF.Types.Models;

/// <summary>
/// Middleware that blocks the requests of banned user agents, and requests without a user agent, with
/// <c>403 Forbidden</c>.
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="boardContext">Gets the current board context.</param>
/// <param name="dataCache">The data cache.</param>
/// <param name="logger">The logger.</param>
/// <param name="bannedUserAgentRepository">Gets the banned user agent repository.</param>
public class CheckBannedUserAgents(
    RequestDelegate next,
    Func<BoardContext> boardContext,
    IDataCache dataCache,
    ILogger<CheckBannedUserAgents> logger,
    Func<IRepository<BannedUserAgent>> bannedUserAgentRepository)
{
    /// <summary>
    /// Responds with <c>403 Forbidden</c> if the request has no user agent or its user agent matches a banned
    /// pattern (logged if <see cref="BoardSettings.LogBannedIP"/> is on), otherwise calls the next middleware.
    /// If the banned user agents can't be loaded, the request is not blocked.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <returns>
    /// A task that represents the processing of the request.
    /// </returns>
    public async Task InvokeAsync(HttpContext context)
    {
        List<string> bannedUserAgents;

        try
        {
            bannedUserAgents = dataCache.GetOrSet(
                Constants.Cache.BannedUserAgent,
                () =>
                    {
                        var boardId = boardContext().PageBoardID;

                        return bannedUserAgentRepository().Get(x => x.BoardID == boardId)
                            .Select(x => x.UserAgent.Trim()).ToList();
                    });
        }
        catch (Exception)
        {
            await next(context);

            return;
        }

        var userAgent = context.Request.Headers.UserAgent.ToString();

        if (userAgent.IsNotSet())
        {
            context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
            return;
        }

        // check for this user in the list...
        if (bannedUserAgents == null || !bannedUserAgents.Exists(row => MachUserAgent(userAgent, row)))
        {
            await next(context);

            return;
        }

        if (boardContext().BoardSettings.LogBannedIP)
        {
            logger.Log(
                null,
                "Banned UserAgent Blocked",
                $"""
                 Ending Response for User with UserAgent "{userAgent}"
                 """,
                EventLogTypes.IpBanDetected);
        }

        context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
    }

    /// <summary>
    /// Matches the user agent with a banned pattern (a regular expression, case is ignored).
    /// </summary>
    /// <param name="userAgent">The user agent.</param>
    /// <param name="pattern">The pattern.</param>
    /// <returns><see langword="true"/> if the user agent matches; <see langword="false"/> if not, or if the pattern is invalid or too slow (logged).</returns>
    private bool MachUserAgent(string userAgent, string pattern)
    {
        try
        {
            return Regex.Match(userAgent, pattern, RegexOptions.IgnoreCase, Constants.RegexTimeout).Success;
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            // an invalid or too slow pattern must not break every request
            logger.BannedUserAgentPatternInvalid(ex, pattern);

            return false;
        }
    }
}