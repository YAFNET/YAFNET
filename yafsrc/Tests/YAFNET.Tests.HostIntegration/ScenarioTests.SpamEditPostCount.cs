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
/// An edit that is found as spam in a forum that counts the posts (not a test forum): the post of the member is no
/// longer counted until a moderator approves it.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Spam_Edit_Is_Not_Counted_Until_It_Is_Approved()
    {
        var memberId = await this.RegisterAsync("CountedReviser");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        var (created, createdBody) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{firstForum}",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Counting forum", ["Input.Description"] = "Posts count here", ["Input.IsTest"] = "false"
            });

        OkPage(created, createdBody);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Counting forum'");

        this.Scalar($"select Flags & 4 from yaf_Forum where ForumID = {forumId}").Should().Be(0, "the forum is no test forum");

        using var member = await this.SignInAsync("CountedReviser");

        var (posted, postedBody) = await HtmlForms.SubmitAsync(
            member,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.TopicSubject"] = "A counted topic", ["Input.Editor"] = "A counted text" });

        OkPage(posted, postedBody);

        var messageId = this.Scalar("select m.MessageID from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = 'A counted topic'");
        var count = $"select NumPosts from yaf_User where UserID = {memberId}";

        this.Scalar(count).Should().Be(1, "the post is counted");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowedNumberOfUrls"] = "0", ["Input.SpamMessageHandling"] = "1" });

        try
        {
            var (edited, editedBody) = await HtmlForms.SubmitAsync(
                member,
                $"/EditMessage/{messageId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "Buy at https://spam.example.com" });

            OkPage(edited, editedBody);

            this.Scalar($"select Flags & 16 from yaf_Message where MessageID = {messageId}").Should().Be(0, "the spam waits for the approval");
            this.Scalar(count).Should().Be(0, "the unapproved post is not counted");

            var (approved, approvedBody) = await HtmlForms.SubmitAsync(
                admin,
                $"/Moderate/UnapprovedPosts/{forumId}",
                "Approve",
                button: b => b.GetAttribute("formaction")?.Contains($"messageId={messageId}", StringComparison.OrdinalIgnoreCase) == true);

            OkPage(approved, approvedBody);

            this.Scalar(count).Should().Be(1, $"the approved post is counted again: {Shorten(approvedBody)}");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.AllowedNumberOfUrls"] = "10", ["Input.SpamMessageHandling"] = "0" });
        }
    }
}
