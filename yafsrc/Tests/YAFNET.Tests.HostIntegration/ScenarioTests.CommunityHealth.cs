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
/// The community health: the admin opens the page from the admin menu, a new topic without a reply is counted, the
/// period can be changed, members can't see the page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Sees_The_Community_Health()
    {
        const string Page = "/Admin/CommunityHealth";

        await this.PostTopicAsync(HostApplication.AdminName, "Health topic without a reply", "Anyone?");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/Admin");

        OkPage(response, body);
        body.Should().Contain($"href=\"{Page}\"", "the admin menu links the page");

        (response, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(response, body);
        body.Should().Contain("id=\"TileTopics\"").And.Contain("id=\"TileUnanswered\"").And.Contain("id=\"UnansweredByAge\"")
            .And.Contain("data-bucket=\"0\"").And.Contain("data-bucket=\"4\"").And.Contain("id=\"ForumHealth\"")
            .And.Contain("id=\"LapsingRegulars\"").And.Contain("id=\"Period30\" aria-current=\"page\"");
        body.Should().NotContain("id=\"NoWaiting\"", "the new topic waits for a reply");

        var bucket = System.Text.RegularExpressions.Regex.Match(
            body,
            """data-bucket="0">.*?<td class="text-end fw-semibold">(\d+)</td>""",
            System.Text.RegularExpressions.RegexOptions.Singleline);

        bucket.Success.Should().BeTrue();
        int.Parse(bucket.Groups[1].Value).Should().BePositive("the new topic is less than a day without a reply");

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?d=7");

        OkPage(response, body);
        body.Should().Contain("id=\"Period7\" aria-current=\"page\"");

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?d=12345");

        OkPage(response, body);
        body.Should().Contain("id=\"Period30\" aria-current=\"page\"", "an unknown period falls back to 30 days");

        // members can't see the page
        await this.RegisterAsync("HealthSnooper");

        using var member = await this.SignInAsync("HealthSnooper");

        (response, _) = await HtmlForms.GetAsync(member, Page);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWithEquivalentOf(Page);
    }
}
