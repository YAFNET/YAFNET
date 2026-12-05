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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The report page of a post: an unknown or deleted post (of another member) is invalid, the members can only report
/// when the host settings allow it (by default the registered users).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Report_Post_Checks()
    {
        await this.RegisterAsync("ReportChecker");

        var messageId = await this.PostTopicAsync(HostApplication.AdminName, "Topic to report checks", "Report me");
        var deletedId = await this.PostTopicAsync(HostApplication.AdminName, "Deleted topic to report", "Gone");

        this.Scalar($"update yaf_Message set Flags = Flags | 8 where MessageID = {deletedId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("ReportChecker");

        async Task<string> PathAsync(HttpClient browser, string page)
        {
            var (response, _) = await HtmlForms.GetAsync(browser, page);

            return response.RequestMessage!.RequestUri!.AbsolutePath;
        }

        (await PathAsync(member, $"/ReportPost/{messageId}")).Should().StartWith("/ReportPost", "a member can report");
        (await PathAsync(member, "/ReportPost/999999")).Should().StartWith("/Info", "an unknown post");
        (await PathAsync(member, $"/ReportPost/{deletedId}")).Should().StartWith("/Info", "a deleted post of another member");

        // only the admins
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ReportPostPermissions"] = "0" });

        try
        {
            (await PathAsync(member, $"/ReportPost/{messageId}")).Should().StartWith("/Info", "the members can't report");
            (await PathAsync(admin, $"/ReportPost/{messageId}")).Should().StartWith("/ReportPost", "the admin can");

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/ReportPost/{messageId}",
                "Report",
                new Dictionary<string, string> { ["Report"] = "Admin report" });

            OkPage(response, body);
            this.Scalar($"select count(*) from yaf_MessageReportedAudit where MessageID = {messageId}").Should().Be(1);
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ReportPostPermissions"] = "1" });
        }
    }
}
