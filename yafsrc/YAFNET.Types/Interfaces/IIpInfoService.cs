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

namespace YAF.Types.Interfaces;

using System.Threading;
using System.Threading.Tasks;

using YAF.Types.Objects;

/// <summary>
/// Gets information about IP addresses (location, AbuseIPDB reports).
/// </summary>
public interface IIpInfoService
{
    /// <summary>
    /// Gets the location of the IP address from the IP locator service of the board settings.
    /// </summary>
    /// <param name="ipAddress">
    ///     The IP Address.
    /// </param>
    /// <returns>
    /// The location, or <c>null</c> if the service is disabled, failed or returned an error.
    /// </returns>
    Task<IpLocator> GetUserIpLocatorAsync(string ipAddress);

    /// <summary>
    /// Gets the AbuseIpDb.com black list.
    /// </summary>
    /// <param name="apiKey">The API key.</param>
    /// <param name="confidenceMinimum">The minimum abuse confidence score (0-100) of the listed IP addresses.</param>
    /// <param name="limit">The maximum number of IP addresses.</param>
    /// <param name="cancellationToken">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>The black list.</returns>
    Task<AbuseIpDbBlackList> GetAbuseIpDbBlackListAsync(string apiKey, int confidenceMinimum = 55, int limit = 10,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the AbuseIpDb.com report of an IP address.
    /// </summary>
    /// <param name="ipAddress">The ip address.</param>
    /// <param name="apiKey">The API key.</param>
    /// <param name="maxAgeInDays">The maxAgeInDays parameter determines how far back in time we go to fetch reports.
    /// The default is 30.</param>
    /// <param name="cancellationToken">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>The report, or <c>null</c> if <paramref name="ipAddress"/> is empty.</returns>
    Task<AbuseIpDbReport> CheckAbuseIpdDbAsync(string ipAddress, string apiKey, int maxAgeInDays = 30,
        CancellationToken cancellationToken = default);
}