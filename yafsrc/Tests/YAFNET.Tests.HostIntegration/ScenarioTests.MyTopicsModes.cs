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
/// My Topics: the lists of the unanswered, the watched and the own topics (the tabs post the mode), more topics are
/// loaded by the script (an unknown mode loads none), "show all" removes the time filter; the unread topics with the
/// read tracking of the session.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task My_Topics_Shows_Every_List()
    {
        var userId = await this.RegisterAsync("TopicLister");

        var ownTopic = this.TopicOf(await this.PostTopicAsync("TopicLister", "Lister own topic", "Nobody answers"));
        var watched = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Lister watched topic", "Watch it"));

        await this.ReplyAsync(HostApplication.AdminName, watched, "An answer");

        this.Scalar($"insert into yaf_WatchTopic (UserID, TopicID, Created) values ({userId}, {watched}, '2026-12-01 10:00:00'); select 1");

        using var member = await this.SignInAsync("TopicLister");

        // the tabs (posted)
        var form = await AntiforgeryAsync(member, "/MyTopics");

        async Task<string> ModeAsync(string handler, int mode)
        {
            using var post = await member.PostAsync($"/MyTopics/{handler}?mode={mode}", new FormUrlEncodedContent(form));

            post.StatusCode.Should().Be(HttpStatusCode.OK, $"{handler} {mode}");

            return await post.Content.ReadAsStringAsync();
        }

        (await ModeAsync("Mode", 1)).Should().Contain("Lister own topic").And.NotContain("Lister watched topic", "it is answered");
        (await ModeAsync("Mode", 2)).Should().Contain("Lister watched topic").And.NotContain("Lister own topic");
        (await ModeAsync("Mode", 3)).Should().Contain("Lister own topic").And.NotContain("Lister watched topic");
        (await ModeAsync("Mode", 77)).Should().Contain("MyTopicsTab0", "an unknown mode shows the active topics");
        (await ModeAsync("ShowAll", 0)).Should().Contain("Lister own topic");

        // more topics of the script
        async Task<string> MoreAsync(int mode)
        {
            using var more = await member.GetAsync($"/MyTopics/LoadMoreTopics?pageIndex=0&mode={mode}&show=9999&size=500");

            more.StatusCode.Should().Be(HttpStatusCode.OK, $"{mode}");

            return await more.Content.ReadAsStringAsync();
        }

        (await MoreAsync(3)).Should().Contain("Lister own topic");
        (await MoreAsync(77)).Should().NotContain("Lister own topic", "an unknown mode has no topics");

        // the unread topics with the read tracking of the session
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseReadTrackingByDatabase"] = "false" });

        try
        {
            await this.PostTopicAsync(HostApplication.AdminName, "Lister unread topic", "Read me");

            var (response, body) = await HtmlForms.GetAsync(member, "/MyTopics?mode=4");

            OkPage(response, body);
            body.Should().Contain("Lister unread topic");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseReadTrackingByDatabase"] = "true" });
        }
    }
}
