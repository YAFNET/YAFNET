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
/// More checks of the edit of a post: a new member can't add a link, a post older than the lock period can't be
/// edited by the author (an admin can), the admin saves the style of the topic title.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Edit_Of_A_Post_Is_Locked_And_Styled()
    {
        await this.RegisterAsync("LateReviser");

        var messageId = await this.PostTopicAsync("LateReviser", "A topic to revise late", "The first text");
        var topicId = this.TopicOf(messageId);

        var page = $"/EditMessage/{messageId}";
        var text = $"select Message from yaf_Message where MessageID = {messageId}";

        using var member = await this.SignInAsync("LateReviser");
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        try
        {
            // a new member can't add a link by an edit
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberPosts"] = "5", ["Input.NewMemberNoLinks"] = "true" });

            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                page,
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "Visit www.example.com" });

            OkPage(response, body);

            body.Should().Contain("you can not post links or images from other sites yet");
            this.Value(text).Should().Be("The first text");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberPosts"] = "0", ["Input.NewMemberNoLinks"] = "false" });

            // the lock period: the post was written 2 days ago
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LockPosts"] = "1" });

            this.Scalar($"update yaf_Message set Posted = '{DateTime.UtcNow.AddDays(-2):yyyy-MM-dd HH:mm:ss}' where MessageID = {messageId}; select 1");

            (response, _) = await HtmlForms.GetAsync(member, page);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the author can't edit the locked post");

            (response, body) = await HtmlForms.GetAsync(admin, page);

            OkPage(response, body);
            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/EditMessage", "the admin can");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LockPosts"] = "0" });

            // the style of the title
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseStyledTopicTitles"] = "true" });

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                page,
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "The styled text", ["Input.TopicStyles"] = "color: red" });

            OkPage(response, body);

            this.Value($"select Styles from yaf_Topic where TopicID = {topicId}").Should().Be("color: red", "the admin saves the style (html in the form is refused by the anti-XSS middleware)");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.NewMemberPosts"] = "0",
                    ["Input.NewMemberNoLinks"] = "false",
                    ["Input.LockPosts"] = "0",
                    ["Input.UseStyledTopicTitles"] = "false"
                });
        }
    }
}
