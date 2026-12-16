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

using System.Collections.Generic;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The product versions of a forum: a new topic applies to a version, a topic about an older version is outdated
/// until its starter (or the author of its answer, or a moderator) confirms it for the current version.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topics_Apply_To_Product_Versions()
    {
        await this.RegisterAsync("Versioner1");
        await this.RegisterAsync("Versioner2");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        try
        {
            // the admin enters the versions of the forum
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditForum/false/{forumId}",
                "Save",
                new Dictionary<string, string> { ["Input.Versions"] = " 4.0, 4.1 ;4.1, " });

            OkPage(response, body);

            this.Value($"select Versions from yaf_Forum where ForumID = {forumId}").Should().Be("4.0, 4.1", Shorten(body));

            // a new topic applies to the current version by default, the starter chooses the older one
            using var starter = await this.SignInAsync("Versioner1");

            (response, body) = await HtmlForms.GetAsync(starter, $"/PostTopic/{forumId}");

            OkPage(response, body);
            body.Should().Contain("<option value=\"4.1\" selected=\"selected\">4.1</option>");

            (response, body) = await HtmlForms.SubmitAsync(
                starter,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = "A topic about the old version",
                    ["Input.Editor"] = "How does it work in 4.0?",
                    ["Input.Version"] = "4.0"
                });

            OkPage(response, body);

            var topicId = this.Scalar("select max(TopicID) from yaf_Topic where Topic = 'A topic about the old version'");

            this.Value($"select Version from yaf_Topic where TopicID = {topicId}").Should().Be("4.0", Shorten(body));

            // the topic list and the topic show it as outdated
            (response, body) = await HtmlForms.GetAsync(starter, $"/forum/{forumId}/x");

            OkPage(response, body);
            body.Should().Contain("topic-version topic-version-outdated");

            var topicUrl = $"/topic/{topicId}/a-topic-about-the-old-version";

            (response, body) = await HtmlForms.GetAsync(starter, topicUrl);

            OkPage(response, body);
            body.Should().Contain("id=\"TopicVersionOutdated\"").And.Contain("id=\"ConfirmVersion\"");

            // another member sees the notice, can not confirm it and is asked for the version of the reply
            using var other = await this.SignInAsync("Versioner2");

            (response, body) = await HtmlForms.GetAsync(other, topicUrl);

            OkPage(response, body);
            body.Should().Contain("id=\"TopicVersionOutdated\"").And.NotContain("id=\"ConfirmVersion\"");

            (response, body) = await HtmlForms.GetAsync(other, $"/PostMessage?t={topicId}&f={forumId}");

            OkPage(response, body);
            body.Should().Contain("id=\"ReplyVersionInfo\"");

            // the starter confirms it for the current version
            (response, body) = await HtmlForms.SubmitAsync(starter, topicUrl, "ConfirmVersion", new Dictionary<string, string>());

            OkPage(response, body);

            this.Value($"select Version from yaf_Topic where TopicID = {topicId}").Should().Be("4.1", Shorten(body));
            body.Should().NotContain("id=\"TopicVersionOutdated\"");
        }
        finally
        {
            // the other tests use the forum without versions
            await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditForum/false/{forumId}",
                "Save",
                new Dictionary<string, string> { ["Input.Versions"] = "" });
        }
    }
}
