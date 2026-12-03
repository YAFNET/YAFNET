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
/// A moderator writes a topic now and publishes it later: My Drafts lists it until then.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Schedules_A_Topic_And_Publishes_It_From_My_Drafts()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var later = DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-ddTHH:mm");

        // a time in the past is refused
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.TopicSubject"] = "A scheduled topic",
                ["Input.Editor"] = "Published later",
                ["Input.PublishAt"] = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-ddTHH:mm")
            });

        OkPage(response, body);
        body.Should().Contain("The time of publishing must be in the future.");
        this.Scalar("select count(*) from yaf_ScheduledTopic").Should().Be(0);

        foreach (var subject in new[] { "A scheduled topic", "A scheduled topic to delete" })
        {
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = subject,
                    ["Input.Editor"] = "Published later",
                    ["Input.PublishAt"] = later
                });

            OkPage(response, body);
            body.Should().Contain("Scheduled Topics").And.Contain(subject);
        }

        this.Scalar("select count(*) from yaf_ScheduledTopic").Should().Be(2);
        this.Scalar("select count(*) from yaf_Topic where Topic like 'A scheduled topic%'").Should().Be(0, "not published yet");

        // delete the second, publish the first now
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/MyDrafts",
            "DeleteScheduled",
            button: b => b.GetAttribute("formaction")!.Contains(
                $"id={this.Scalar("select ScheduledTopicID from yaf_ScheduledTopic where Subject = 'A scheduled topic to delete'")}"));

        OkPage(response, body);
        body.Should().Contain("The scheduled topic was deleted.").And.NotContain("A scheduled topic to delete");

        (response, body) = await HtmlForms.SubmitAsync(admin, "/MyDrafts", "Publish");

        OkPage(response, body);
        body.Should().Contain("Published later");

        this.Scalar("select count(*) from yaf_ScheduledTopic").Should().Be(0);
        this.Scalar("select count(*) from yaf_Topic where Topic = 'A scheduled topic'").Should().Be(1);
    }

    [Test]
    public async Task Member_Without_Priority_Access_Cannot_Schedule()
    {
        await this.RegisterAsync("NoScheduler");

        using var member = await this.SignInAsync("NoScheduler");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        var (response, body) = await HtmlForms.GetAsync(member, $"/PostTopic/{forumId}");

        OkPage(response, body);
        body.Should().NotContain("Input.PublishAt");

        // a posted time is ignored: the topic is published at once
        (response, body) = await HtmlForms.SubmitAsync(
            member,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.TopicSubject"] = "Not scheduled",
                ["Input.Editor"] = "At once",
                ["Input.PublishAt"] = DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-ddTHH:mm")
            });

        OkPage(response, body);
        this.Scalar("select count(*) from yaf_Topic where Topic = 'Not scheduled'").Should().Be(1);
    }
}
