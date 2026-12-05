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
/// Admin > Banned IPs imports the blacklist of AbuseIPDB: the new addresses are banned (an entry that is no address is
/// skipped), a second import finds nothing new, a refused API key shows the error.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Imports_The_AbuseIpDb_Blacklist()
    {
        const string Page = "/Admin/BannedIps";
        const string Imported = "select count(*) from yaf_BannedIP where Mask = '192.0.2.201'";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<string> ImportAsync(string apiKey)
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AbuseIpDbApiKey"] = apiKey });

            var form = await AntiforgeryAsync(admin, Page);

            using var imported = await admin.PostAsync($"{Page}/1/ImportMostRecent", new FormUrlEncodedContent(form));

            var body = await imported.Content.ReadAsStringAsync();

            imported.StatusCode.Should().Be(HttpStatusCode.OK, Shorten(body));

            return body;
        }

        try
        {
            var bans = this.Scalar("select count(*) from yaf_BannedIP");

            var body = await ImportAsync("test-abuse-key");

            this.Scalar(Imported).Should().Be(1, $"the new address is banned: {Shorten(body)}");
            this.Scalar("select count(*) from yaf_BannedIP").Should().Be(bans + 1, "the entry that is no address is skipped");
            body.Should().Contain("1 new IP address(es) imported successfully.");

            // nothing new
            body = await ImportAsync("test-abuse-key");

            this.Scalar(Imported).Should().Be(1, "the address is banned only once");
            body.Should().Contain("Nothing imported: no new IP address was found");

            // a refused key
            body = await ImportAsync(HostApplication.RefusedAbuseIpDbKey);

            body.Should().Contain("The blacklist of AbuseIPDB could not be loaded:").And.Contain("401");
            this.Scalar("select count(*) from yaf_EventLog where Description like '%AbuseIPDB could not be loaded%'")
                .Should().BeGreaterThan(0, "the error is logged");

            // the logged error is expected
            this.errorsBefore = this.EventLogErrors();
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AbuseIpDbApiKey"] = string.Empty });

            this.Scalar("delete from yaf_BannedIP where Mask = '192.0.2.201'; select 1");
        }
    }
}
