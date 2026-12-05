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
/// Split Topic checks: no post selected, no subject, no or an invalid topic, the posts are moved to another topic,
/// a too long subject is cut.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Split_Checks()
    {
        await this.RegisterAsync("SplitCheckOne");
        await this.RegisterAsync("SplitCheckTwo");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Split check source");
        var source = this.Scalar("select TopicID from yaf_Topic where Topic = 'Split check source'");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Split check target");
        var target = this.Scalar("select TopicID from yaf_Topic where Topic = 'Split check target'");

        var first = await this.ReplyAsync("SplitCheckOne", source, "The first split reply");
        var second = await this.ReplyAsync("SplitCheckTwo", source, "The second split reply");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // nothing selected
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/SplitTopic/{source}",
            "New",
            new Dictionary<string, string> { ["Input.TopicSubject"] = "Not created" });

        OkPage(response, body);
        body.Should().Contain("Please select at least one post.");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/SplitTopic/{source}",
            "Existing",
            new Dictionary<string, string> { ["Input.TopicListSelected"] = target.ToString() });

        OkPage(response, body);
        body.Should().Contain("Please select at least one post.");

        // no subject
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/SplitTopic/{source}?m={second}",
            "New",
            new Dictionary<string, string> { ["Input.TopicSubject"] = " " });

        OkPage(response, body);
        body.Should().Contain("Please enter the subject of the new topic.");

        // no topic, the own topic
        foreach (var invalid in new[] { 0L, source })
        {
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/SplitTopic/{source}?m={second}",
                "Existing",
                new Dictionary<string, string> { ["Input.TopicListSelected"] = invalid.ToString() });

            OkPage(response, body);
            body.Should().Contain("Please select the topic to move the posts to.", invalid.ToString());
        }

        // the last reply to another topic
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/SplitTopic/{source}?m={second}",
            "Existing",
            new Dictionary<string, string> { ["Input.TopicListSelected"] = target.ToString() });

        OkPage(response, body);
        body.Should().Contain("1 posts were moved");
        this.Scalar($"select TopicID from yaf_Message where MessageID = {second}").Should().Be(target);

        // a too long subject is cut
        var subject = new string('S', 120);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/SplitTopic/{source}?m={first}",
            "New",
            new Dictionary<string, string> { ["Input.TopicSubject"] = subject });

        OkPage(response, body);
        this.Value($"select Topic from yaf_Topic t join yaf_Message m on m.TopicID = t.TopicID where m.MessageID = {first}")
            .ToString().Should().Be(subject[..100]);
    }
}
