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
/// The edit of a post is checked like a new post: an empty text, an empty subject and the subject of another topic
/// are refused, the preview shows the text without saving it, cancel goes back to the topic, a changed text with
/// more links than allowed is spam (flagged as unapproved or rejected); a topic whose first post waits for the
/// approval is hidden until then.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Edit_Of_A_Post_Is_Checked()
    {
        await this.PostTopicAsync(HostApplication.AdminName, "A taken subject", "Another topic");

        await this.RegisterAsync("Reviser");

        var messageId = await this.PostTopicAsync("Reviser", "A topic to revise", "The first text");

        var page = $"/EditMessage/{messageId}";
        var text = $"select Message from yaf_Message where MessageID = {messageId}";

        using var member = await this.SignInAsync("Reviser");

        async Task<string> EditAsync(string handler, Dictionary<string, string> values)
        {
            var (response, body) = await HtmlForms.SubmitAsync(member, page, handler, values);

            OkPage(response, body);

            return body;
        }

        await EditAsync("PostReply", new Dictionary<string, string> { ["Input.Editor"] = " " });

        this.Value(text).Should().Be("The first text", "the empty text is refused");

        await EditAsync("PostReply", new Dictionary<string, string> { ["Input.Editor"] = "Changed", ["Input.TopicSubject"] = "" });

        this.Value(text).Should().Be("The first text", "the empty subject is refused");

        await EditAsync("PostReply", new Dictionary<string, string> { ["Input.Editor"] = "Changed", ["Input.TopicSubject"] = "A taken subject" });

        this.Value(text).Should().Be("The first text", "the subject of another topic is refused");

        var preview = await EditAsync("Preview", new Dictionary<string, string> { ["Input.Editor"] = "A [b]previewed[/b] text" });

        preview.Should().Contain("<strong>previewed</strong>", "the preview shows the formatted text");
        this.Value(text).Should().Be("The first text", "the preview does not save");

        var (cancelled, cancelBody) = await HtmlForms.SubmitAsync(member, page, "Cancel");

        OkPage(cancelled, cancelBody);

        cancelled.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/topic/", "cancel goes back to the topic");

        // a changed text with a link is spam
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowedNumberOfUrls"] = "0", ["Input.SpamMessageHandling"] = "2" });

        try
        {
            await EditAsync("PostReply", new Dictionary<string, string> { ["Input.Editor"] = "Buy at https://spam.example.com" });

            this.Value(text).Should().Be("The first text", "the spam is rejected");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SpamMessageHandling"] = "1" });

            await EditAsync("PostReply", new Dictionary<string, string> { ["Input.Editor"] = "Buy at https://spam.example.com" });

            this.Scalar($"select count(*) from yaf_Message where MessageID = {messageId} and Flags & 16 = 0")
                .Should().Be(1, "the spam waits for the approval");

            // the topic has no visible post now: it is hidden until the approval, like a new topic
            var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
            var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");
            const string Posts = "select NumPosts from yaf_Topic where TopicID = ";

            this.Scalar($"{Posts}{topicId}").Should().Be(0, "the topic is hidden");

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Moderate/UnapprovedPosts/{forumId}",
                "Approve",
                button: b => b.GetAttribute("formaction")?.Contains($"messageId={messageId}", StringComparison.OrdinalIgnoreCase) == true);

            OkPage(response, body);

            this.Scalar($"{Posts}{topicId}").Should().Be(1, $"the approval shows the topic again: {Shorten(body)}");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.AllowedNumberOfUrls"] = "10", ["Input.SpamMessageHandling"] = "0" });
        }
    }
}
