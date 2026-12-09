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

using System.Web;

namespace YAF.Core.Services;

using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using YAF.Types.Objects;

/// <summary>
/// Gets information about IP addresses: the location (the IP locator service of the board settings) and the reports
/// and blacklist of AbuseIPDB.
/// </summary>
public class IpInfoService : IIpInfoService, IHaveServiceLocator
{
    /// <summary>
    /// The fixed address of the public AbuseIPDB api, it does not depend on the environment.
    /// </summary>
#pragma warning disable S1075
    private readonly static Uri AbuseIpDbEndpoint = new("https://api.abuseipdb.com/api/v2/");
#pragma warning restore S1075

    /// <summary>
    /// Initializes a new instance of the <see cref="IpInfoService"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public IpInfoService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets the location of an IP address from the IP locator service of the board settings. A status other than
    /// OK is logged.
    /// </summary>
    /// <param name="ipAddress">
    ///     The IP Address.
    /// </param>
    /// <returns>
    /// The location, or <see langword="null"/> if the service is off, fails or doesn't know the address.
    /// </returns>
    public async Task<IpLocator> GetUserIpLocatorAsync(string ipAddress)
    {
        if (ipAddress.IsNotSet())
        {
            return null;
        }

        var userIpLocator = await this.GetDataAsync(ipAddress);

        if (userIpLocator == null)
        {
            return null;
        }

        if (userIpLocator.StatusCode.Equals("OK"))
        {
            return userIpLocator;
        }

        this.Get<ILogger<IpInfoService>>().Log(
            null,
            this,
            $"Geolocation Service reports: {userIpLocator.StatusMessage}",
            EventLogTypes.Information);

        return null;
    }

    /// <summary>
    /// Gets the AbuseIpDb.com black list.
    /// </summary>
    /// <param name="apiKey">The API key.</param>
    /// <param name="confidenceMinimum">The confidence minimum.</param>
    /// <param name="limit">The limit.</param>
    /// <param name="cancellationToken">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>The blacklist.</returns>
    public async Task<AbuseIpDbBlackList> GetAbuseIpDbBlackListAsync(string apiKey, int confidenceMinimum = 55, int limit = 10, CancellationToken cancellationToken = default)
    {
        var blackListUri = new Uri(AbuseIpDbEndpoint, $"blacklist?confidenceMinimum={confidenceMinimum}&limit={limit}");

        var httpClient = this.Get<IHttpClientFactory>().CreateClient();

        httpClient.DefaultRequestHeaders.Add("Key", apiKey);
        httpClient.DefaultRequestHeaders.Add("Accept", "application/json");

        var data = await httpClient.GetFromJsonAsync<AbuseIpDbBlackList>(blackListUri, cancellationToken);

        return data;
    }

    /// <summary>
    /// Gets the AbuseIPDB report of an IP address.
    /// </summary>
    /// <param name="ipAddress">The ip address.</param>
    /// <param name="apiKey">The API key.</param>
    /// <param name="maxAgeInDays">The maxAgeInDays parameter determines how far back in time we go to fetch reports.
    /// The default is 30.</param>
    /// <param name="cancellationToken">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>The report, or <see langword="null"/> if <paramref name="ipAddress"/> is empty.</returns>
    public async Task<AbuseIpDbReport> CheckAbuseIpdDbAsync(string ipAddress, string apiKey, int maxAgeInDays = 30, CancellationToken cancellationToken = default)
    {
        if (ipAddress.IsNotSet())
        {
            return null;
        }

        var checkUri = new Uri(AbuseIpDbEndpoint, $"check?ipAddress={HttpUtility.UrlEncode(ipAddress)}&maxAgeInDays={maxAgeInDays}");

        var httpClient = this.Get<IHttpClientFactory>().CreateClient();

        httpClient.DefaultRequestHeaders.Add("Key", apiKey);
        httpClient.DefaultRequestHeaders.Add("Accept", "application/json");


        return await httpClient.GetFromJsonAsync<AbuseIpDbReport>(checkUri, cancellationToken);
    }

    /// <summary>
    /// Gets the location of an IP address from the IP locator service of the board settings.
    /// </summary>
    /// <param name="ip">
    /// The IP Address.
    /// </param>
    /// <returns>
    /// The location, or <see langword="null"/> if the service is off or the request failed.
    /// </returns>
    private async Task<IpLocator> GetDataAsync(string ip)
    {
        if (this.Get<BoardSettings>().IPLocatorUrlPath.IsNotSet())
        {
            return null;
        }

        if (!this.Get<BoardSettings>().EnableIPInfoService)
        {
            return null;
        }

        try
        {
            var url = $"{this.Get<BoardSettings>().IPLocatorUrlPath}&format=json";
            var path = string.Format(url, IPHelper.GetIpAddressAsString(ip));

            var client = this.Get<IHttpClientFactory>().CreateClient();

            return await client.GetFromJsonAsync<IpLocator>(path);
        }
        catch (Exception)
        {
            return null;
        }
    }
}