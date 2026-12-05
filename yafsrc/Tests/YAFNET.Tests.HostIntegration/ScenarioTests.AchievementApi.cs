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
/// The achievements of the script (api/Achievement): the unseen achievements, an achievement is seen, the shown
/// achievements of the profile (at most three) and a guest; the site map of the search engines.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Uses_The_Achievement_Api()
    {
        var userId = await this.RegisterAsync("AchievementCollector");

        var achievements = new List<long>();

        for (var i = 0; i < 4; i++)
        {
            achievements.Add(this.Scalar($"select AchievementID from yaf_Achievement where BoardID = 1 order by AchievementID limit 1 offset {i}"));
        }

        foreach (var id in achievements)
        {
            this.Scalar($"insert into yaf_UserAchievement (UserID, AchievementID, DateAwarded, Seen, Featured) values ({userId}, {id}, '2026-12-01 10:00:00', 0, 0); select 1");
        }

        using var member = await this.SignInAsync("AchievementCollector");

        using (var unseen = await member.GetAsync("/api/Achievement/Unseen"))
        {
            unseen.StatusCode.Should().Be(HttpStatusCode.OK);

            var json = System.Text.Json.Nodes.JsonNode.Parse(await unseen.Content.ReadAsStringAsync())!.AsArray();

            json.Should().HaveCount(4, "the four achievements are not seen");
        }

        // the posts of the script send the token of the page
        var token = (await AntiforgeryAsync(member, "/")).First(v => v.Key == "__RequestVerificationToken").Value;

        async Task<HttpResponseMessage> PostAsync(string url)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);

            request.Headers.Add("RequestVerificationToken", token);

            return await member.SendAsync(request);
        }

        using (var seen = await PostAsync($"/api/Achievement/Seen/{achievements[0]}"))
        {
            seen.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        this.Scalar($"select count(*) from yaf_UserAchievement where UserID = {userId} and Seen = 1").Should().Be(1);

        // at most three achievements are shown on the profile
        for (var i = 0; i < 3; i++)
        {
            using var featured = await PostAsync($"/api/Achievement/Feature/{achievements[i]}/true");

            featured.StatusCode.Should().Be(HttpStatusCode.OK, await featured.Content.ReadAsStringAsync());
        }

        using (var tooMany = await PostAsync($"/api/Achievement/Feature/{achievements[3]}/true"))
        {
            tooMany.StatusCode.Should().Be(HttpStatusCode.Conflict);
            (await tooMany.Content.ReadAsStringAsync()).Should().Contain("You can show up to 3 achievements.");
        }

        using (var off = await PostAsync($"/api/Achievement/Feature/{achievements[0]}/false"))
        {
            off.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        this.Scalar($"select count(*) from yaf_UserAchievement where UserID = {userId} and Featured = 1").Should().Be(2);

        // a guest has no achievements
        using var guest = this.Host.CreateBrowser();

        using (var guestUnseen = await guest.GetAsync("/api/Achievement/Unseen"))
        {
            guestUnseen.StatusCode.Should().NotBe(HttpStatusCode.OK, "the api needs a signed in user");
        }
    }

    [Test]
    public async Task Search_Engines_Get_The_Site_Map()
    {
        using var guest = this.Host.CreateBrowser();

        using var response = await guest.GetAsync("/SiteMap");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/xml");

        var xml = await response.Content.ReadAsStringAsync();

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        xml.Should().Contain("<urlset").And.Contain($"/forum/{forumId}/", "the forums of the guests are listed").And.Contain("<changefreq>always</changefreq>");
    }
}
