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
/// Move Message: a reply is moved to another topic and to a new topic, a missing topic or subject is refused, a
/// member can't open the page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Moves_Messages()
    {
        await this.RegisterAsync("MoveReplyOne");
        await this.RegisterAsync("MoveReplyTwo");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Move source topic");
        var source = this.Scalar("select TopicID from yaf_Topic where Topic = 'Move source topic'");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Move target topic");
        var target = this.Scalar("select TopicID from yaf_Topic where Topic = 'Move target topic'");

        var first = await this.ReplyAsync("MoveReplyOne", source, "The first reply to move");
        var second = await this.ReplyAsync("MoveReplyTwo", source, "The second reply to move");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // no topic selected
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/MoveMessage/{first}",
            "Move",
            new Dictionary<string, string> { ["Input.TopicListSelected"] = "0" });

        OkPage(response, body);
        body.Should().Contain("Please select the topic to move the message to.");

        // the topic of the message itself
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/MoveMessage/{first}",
            "Move",
            new Dictionary<string, string> { ["Input.TopicListSelected"] = source.ToString() });

        OkPage(response, body);
        body.Should().Contain("Please select the topic to move the message to.");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/MoveMessage/{first}",
            "Move",
            new Dictionary<string, string> { ["Input.TopicListSelected"] = target.ToString() });

        OkPage(response, body);
        this.Scalar($"select TopicID from yaf_Message where MessageID = {first}").Should().Be(target, Shorten(body));

        // a new topic without a subject
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/MoveMessage/{second}",
            "CreateAndMove",
            new Dictionary<string, string> { ["Input.ForumListSelected"] = forumId.ToString(), ["Input.TopicSubject"] = string.Empty },
            button: b => b.ClassList.Contains("visually-hidden") == false);

        OkPage(response, body);
        body.Should().Contain("Topic name is empty");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/MoveMessage/{second}",
            "CreateAndMove",
            new Dictionary<string, string> { ["Input.ForumListSelected"] = forumId.ToString(), ["Input.TopicSubject"] = "Topic of a moved reply" },
            button: b => b.ClassList.Contains("visually-hidden") == false);

        OkPage(response, body);
        this.Scalar($"select TopicID from yaf_Message where MessageID = {second}")
            .Should().Be(this.Scalar("select TopicID from yaf_Topic where Topic = 'Topic of a moved reply'"), Shorten(body));

        // a member can't move messages
        using var member = await this.SignInAsync("MoveReplyOne");

        (response, _) = await HtmlForms.GetAsync(member, $"/MoveMessage/{first}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
    }
}
