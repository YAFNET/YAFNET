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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.HostIntegration;

using Microsoft.Extensions.DependencyInjection;

using YAF.Types.Constants;
using YAF.Types.Interfaces;

/// <summary>
/// The middleware of the bans: a request from a banned IP address (mask with a * per part) or with a banned user
/// agent (regular expression) or without a user agent is refused (403), the other requests are answered.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Requests_Of_Banned_Addresses_And_User_Agents_Are_Refused()
    {
        var cache = this.Host.App.Services.GetRequiredService<IDataCache>();

        // the middleware caches the lists
        void ClearCache()
        {
            cache.Remove(Constants.Cache.BannedIP);
            cache.Remove(Constants.Cache.BannedUserAgent);
        }

        this.Scalar(
            """
            insert into yaf_BannedIP (BoardID, Mask, Since, Reason) values (1, '198.51.100.*', '2026-12-01 10:00:00', 'Middleware test');
            insert into yaf_BannedUserAgent (BoardID, UserAgent) values (1, 'TestBot');
            select 1
            """);

        ClearCache();

        try
        {
            async Task<HttpStatusCode> StatusAsync(IPAddress address, string userAgent)
            {
                using var browser = this.Host.CreateBrowser(address);

                browser.DefaultRequestHeaders.UserAgent.Clear();

                if (userAgent is not null)
                {
                    browser.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
                }

                using var response = await browser.GetAsync("/");

                return response.StatusCode;
            }

            var banned = IPAddress.Parse("198.51.100.9");
            var allowed = IPAddress.Parse("192.0.2.200");
            const string Browser = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";

            (await StatusAsync(banned, Browser)).Should().Be(HttpStatusCode.Forbidden, "the address is banned");
            (await StatusAsync(allowed, "Mozilla/5.0 (compatible; TestBot/1.0)")).Should().Be(HttpStatusCode.Forbidden, "the user agent is banned");
            (await StatusAsync(allowed, "Mozilla/5.0 (compatible; testbot/1.0)")).Should().Be(HttpStatusCode.Forbidden, "the user agent is compared without case");
            (await StatusAsync(allowed, null)).Should().Be(HttpStatusCode.Forbidden, "a request without a user agent is refused");
            (await StatusAsync(allowed, Browser)).Should().Be(HttpStatusCode.OK, "the other requests are answered");
        }
        finally
        {
            this.Scalar(
                "delete from yaf_BannedIP where Mask = '198.51.100.*'; delete from yaf_BannedUserAgent where UserAgent = 'TestBot'; select 1");

            ClearCache();
        }
    }
}
