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
/// A member finds the topics with new posts in the Unread list of My Topics.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Finds_New_Posts_In_The_Unread_List()
    {
        await this.RegisterAsync("UnreadWriter");
        await this.RegisterAsync("UnreadReader");
        await this.RegisterAsync("UnreadReplier");

        var messageId = await this.PostTopicAsync("UnreadWriter", "A topic to read later", "The text");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using var reader = await this.SignInAsync("UnreadReader");

        // the start page links the list
        var (response, body) = await HtmlForms.GetAsync(reader, "/");

        OkPage(response, body);
        body.Should().Contain("MyTopics?mode=4");

        (response, body) = await HtmlForms.GetAsync(reader, "/MyTopics?mode=4");

        OkPage(response, body);
        body.Should().Contain("Unread Topics").And.Contain("A topic to read later");

        // reading the topic removes it from the list, a new reply adds it again
        (response, body) = await HtmlForms.GetAsync(reader, $"/topic/{topicId}/read");

        OkPage(response, body);

        (_, body) = await HtmlForms.GetAsync(reader, "/MyTopics?mode=4");

        body.Should().NotContain("A topic to read later");

        await this.ReplyAsync("UnreadReplier", topicId, "A new reply");

        (_, body) = await HtmlForms.GetAsync(reader, "/MyTopics?mode=4");

        body.Should().Contain("A topic to read later");

        // marking the list as read empties it
        (response, body) = await HtmlForms.SubmitAsync(reader, "/MyTopics?mode=4", "MarkAll");

        OkPage(response, body);
        body.Should().NotContain("A topic to read later").And.Contain("You have read all topics of the selected time.");
    }
}
