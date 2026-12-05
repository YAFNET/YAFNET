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
/// The team page: by default only for the admins, for the members when the host settings show it; the forum of a
/// moderator is opened (only a forum the member can read).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Members_See_The_Team()
    {
        await this.RegisterAsync("TeamViewer");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        this.Scalar("insert into yaf_Forum (CategoryID, Name, Description, SortOrder, NumTopics, NumPosts, Flags) select CategoryID, 'Team hidden forum', 'Hidden', 99, 0, 0, 0 from yaf_Forum where ForumID = (select min(ForumID) from yaf_Forum); select 1");

        var hiddenForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Team hidden forum'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("TeamViewer");

        var (response, body) = await HtmlForms.GetAsync(admin, "/Team");

        OkPage(response, body);
        body.Should().Contain(HostApplication.AdminName, "the admins are listed");

        (response, _) = await HtmlForms.GetAsync(member, "/Team");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "by default only the admins see the team");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowTeamTo"] = "1" });

        try
        {
            (response, body) = await HtmlForms.GetAsync(member, "/Team");

            OkPage(response, body);

            async Task<HttpResponseMessage> OpenForumAsync(string id)
            {
                var values = await AntiforgeryAsync(member, "/Team");

                values["CompleteMods[0].SelectedForumId"] = id;

                using var content = new FormUrlEncodedContent(values);

                return await member.PostAsync("/Team", content);
            }

            using (var open = await OpenForumAsync(forumId.ToString()))
            {
                open.Headers.Location!.ToString().Should().Contain($"/forum/{forumId}/");
            }

            // a forum without access, an unknown forum: the team is shown again
            foreach (var id in new[] { hiddenForum.ToString(), "999999", "no number" })
            {
                using var refused = await OpenForumAsync(id);

                refused.StatusCode.Should().Be(HttpStatusCode.OK, id);
            }
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowTeamTo"] = "0" });
            this.Scalar($"delete from yaf_Forum where ForumID = {hiddenForum}; select 1");
        }
    }
}
