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
/// The author makes a post a wiki post, another member edits it.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Edits_A_Wiki_Post_Of_Another_Member()
    {
        await this.RegisterAsync("WikiAuthor");
        await this.RegisterAsync("WikiEditor");

        var messageId = await this.PostTopicAsync("WikiAuthor", "A list of useful links", "The first link");
        var topicUrl = $"/topic/{this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}")}/links";

        using var editor = await this.SignInAsync("WikiEditor");

        // not a wiki post yet: the editor can't edit it
        var (response, body) = await HtmlForms.GetAsync(editor, topicUrl);

        OkPage(response, body);
        body.Should().NotContain($"EditMessage/{messageId}").And.NotContain("ToggleWiki");

        (response, _) = await HtmlForms.GetAsync(editor, $"/EditMessage/{messageId}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotContain("EditMessage", "the editor has no access");

        // the author makes it a wiki post
        using (var author = await this.SignInAsync("WikiAuthor"))
        {
            (response, body) = await HtmlForms.SubmitAsync(
                author,
                topicUrl,
                button: b => b.GetAttribute("formaction")?.Contains("ToggleWiki") == true);

            OkPage(response, body);
            body.Should().Contain("The post is a wiki post now");
        }

        (response, body) = await HtmlForms.GetAsync(editor, topicUrl);

        body.Should().Contain("post-badge-wiki").And.Contain($"EditMessage/{messageId}").And.NotContain("ToggleWiki");

        // the editor changes the text, not the subject
        (response, body) = await HtmlForms.GetAsync(editor, $"/EditMessage/{messageId}");

        OkPage(response, body);
        body.Should().NotContain("Input.TopicSubject", "the subject stays with the topic starter");

        (response, body) = await HtmlForms.SubmitAsync(
            editor,
            $"/EditMessage/{messageId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "The first link and a second link" });

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Message where MessageID = {messageId} and Message = 'The first link and a second link'")
            .Should().Be(1, Shorten(body));
        this.Scalar($"select IsModeratorChanged from yaf_Message where MessageID = {messageId}").Should().Be(0);
        this.Scalar("select count(*) from yaf_Topic where Topic = 'A list of useful links'").Should().Be(1);
    }
}
