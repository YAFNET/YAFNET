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
/// A topic with more posts than a page shows: the pager links to the next page of the topic, which shows the later
/// posts.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Pager_Opens_The_Next_Page()
    {
        var first = await this.PostTopicAsync(HostApplication.AdminName, "A topic with pages", "Post on page one");
        var topicId = this.TopicOf(first);

        await this.ReplyAsync(HostApplication.AdminName, topicId, "Second post on page one");
        await this.ReplyAsync(HostApplication.AdminName, topicId, "Post on page two");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.PostsPerPage"] = "2" });

        try
        {
            var (response, body) = await HtmlForms.GetAsync(admin, $"/topic/{topicId}/a-topic-with-pages/1");

            OkPage(response, body);

            body.Should().Contain("Post on page one").And.NotContain("Post on page two");

            var next = $"/topic/{topicId}/a-topic-with-pages/2";

            body.Should().MatchRegex($@"<a class=""page-link""[^>]*href=""{next}""", "the pager links to the second page");

            (response, body) = await HtmlForms.GetAsync(admin, next);

            OkPage(response, body);

            body.Should().Contain("Post on page two", "the second page shows the later post").And.NotContain("Post on page one");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.PostsPerPage"] = "20" });
        }
    }
}
