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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The links of the Atom feeds (Host Settings > Show Atom link): the link of the page head and the buttons of the
/// forum and the topic (the feed access of the admin).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Pages_Link_The_Atom_Feeds()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Topic with a feed");

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'Topic with a feed'");
        var forumName = this.Value($"select Name from yaf_Forum where ForumID = {forumId}").ToString();

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowAtomLink"] = "true" });

        try
        {
            using var guest = this.Host.CreateBrowser();

            var (response, body) = await HtmlForms.GetAsync(guest, "/");

            OkPage(response, body);
            var index = await new HtmlParser().ParseDocumentAsync(body);

            index.QuerySelector("link[type='application/atom+xml']")!.GetAttribute("href")
                .Should().Contain("GetLatestPosts", "the head links the feed of the latest posts");

            (response, body) = await HtmlForms.GetAsync(admin, $"/forum/{forumId}/{forumName}");

            OkPage(response, body);
            body.Should().Contain("fa-rss-square").And.Contain($"f={forumId}", "the forum has the button of its feed of the topics");

            (response, body) = await HtmlForms.GetAsync(admin, $"/topic/{topicId}/topic-with-a-feed");

            OkPage(response, body);
            body.Should().Contain($"t={topicId}", "the topic links its feed of the posts");

            var document = await new HtmlParser().ParseDocumentAsync(body);

            document.QuerySelector("link[type='application/atom+xml']")!.GetAttribute("title")
                .Should().Be("Atom Feed · Host Integration Forum", "the title is not encoded twice (it showed &#183;)");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ShowAtomLink"] = "false" });
        }
    }
}
