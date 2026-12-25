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
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// Middleware that blocks the requests from banned countries with <c>403 Forbidden</c> (only if the GeoIP country
/// database exists).
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="boardContext">Gets the current board context.</param>
/// <param name="geoIpCountryService">The geo ip country service.</param>
/// <param name="dataCache">The data cache.</param>
/// <param name="logger">The logger.</param>
/// <param name="bannedCountryRepository">Gets the banned country repository.</param>
public class CheckBannedCountries(
    RequestDelegate next,
    Func<BoardContext> boardContext,
    IGeoIpCountryService geoIpCountryService,
    IDataCache dataCache,
    ILogger<CheckBannedCountries> logger,
    Func<IRepository<BannedCountry>> bannedCountryRepository)
{
    /// <summary>
    /// Looks up the country of the client IP address and responds with <c>403 Forbidden</c> if the country is banned
    /// (logged if <see cref="BoardSettings.LogBannedIP"/> is on), otherwise calls the next middleware. If the banned
    /// countries can't be loaded or the country is unknown, the request is not blocked.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>A task that represents the processing of the request.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        if (!geoIpCountryService.DatabaseExists())
        {
            await next(context);

            return;
        }

        List<string> bannedCountries;

        try
        {
            bannedCountries = dataCache.GetOrSet(
                Constants.Cache.BannedCountry,
                () =>
                    {
                        var boardId = boardContext().PageBoardID;

                        return bannedCountryRepository().Get(x => x.BoardID == boardId)
                            .Select(x => x.Country.Trim()).ToList();
                    });
        }
        catch (Exception)
        {
            await next(context);

            return;
        }

        var ipAddress = context.GetUserRealIPAddress();

        var country = geoIpCountryService.GetCountry(ipAddress).CountryCode;

        if (country.IsNotSet())
        {
            await next(context);

            return;
        }

        // check for this user in the list...
        if (!bannedCountries.Exists(row => row.Equals(country, StringComparison.InvariantCultureIgnoreCase)))
        {
            await next(context);

            return;
        }

        if (boardContext().BoardSettings.LogBannedIP)
        {
            logger.Log(
                null,
                "Banned Country Blocked",
                $"""
                 Ending Response for Banned User with Country "{country}"
                 """,
                EventLogTypes.IpBanDetected);
        }

        context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
    }
}