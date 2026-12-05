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
namespace YAF.Tests.HostIntegration;

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Banned IPs: a ban is deleted (logged with the setting), an unknown ban is refused, the search is cleared,
/// the import of the AbuseIPDB blacklist without an API key imports nothing.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Deletes_A_Banned_Ip_And_Clears_The_Search()
    {
        const string Page = "/Admin/BannedIps";

        this.Scalar("insert into yaf_BannedIP (BoardID, Mask, Since, Reason) values (1, '203.0.113.77', '2026-12-01 10:00:00', 'Lifted later'); select 1");

        var ban = this.Scalar("select ID from yaf_BannedIP where Mask = '203.0.113.77'");
        var bans = this.Scalar("select count(*) from yaf_BannedIP");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LogBannedIP"] = "true" });

        try
        {
            var form = await AntiforgeryAsync(admin, Page);

            async Task<HttpResponseMessage> PostAsync(string handler, Dictionary<string, string> values = null)
            {
                var content = new Dictionary<string, string>(form);

                values?.ToList().ForEach(v => content[v.Key] = v.Value);

                return await admin.PostAsync($"{Page}/1/{handler}", new FormUrlEncodedContent(content));
            }

            // the search is cleared, the import without an api key
            using (var cleared = await PostAsync("Clear", new Dictionary<string, string> { ["SearchInput"] = "198.51" }))
            {
                cleared.StatusCode.Should().Be(HttpStatusCode.OK);
                (await cleared.Content.ReadAsStringAsync()).Should().Contain("203.0.113.77", "all bans are shown");
            }

            using (var imported = await PostAsync("ImportMostRecent"))
            {
                imported.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            this.Scalar("select count(*) from yaf_BannedIP").Should().Be(bans, "nothing is imported without an api key");

            // deleted, an unknown ban
            using (var deleted = await PostAsync($"Delete?id={ban}"))
            {
                (await deleted.Content.ReadAsStringAsync()).Should().Contain("203.0.113.77");
            }

            this.Scalar($"select count(*) from yaf_BannedIP where ID = {ban}").Should().Be(0, "the ban is deleted");
            this.Scalar("select count(*) from yaf_EventLog where Description like '%IP or mask 203.0.113.77 was deleted%'")
                .Should().Be(1, "the deleted ban is logged");

            using (var unknown = await PostAsync($"Delete?id={ban}"))
            {
                unknown.StatusCode.Should().Be(HttpStatusCode.Redirect);
                unknown.Headers.Location!.ToString().Should().StartWith("/Info");
            }
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LogBannedIP"] = "false" });
        }
    }
}
