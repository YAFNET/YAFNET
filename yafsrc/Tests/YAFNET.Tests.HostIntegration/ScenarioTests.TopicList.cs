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
/// The rows of the topic list: the badges of a sticky topic, an announcement and a moved topic, the icons of locked
/// topics (with and without new posts), a styled subject, the deleted replies in the count and the page links of
/// long topics (all pages, or the first and the last pages).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_List_Shows_The_State_Of_The_Topics()
    {
        await this.RegisterAsync("ListReader");

        var sticky = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "A sticky locked topic", "Sticky"));
        var announcement = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "An announcement", "Read me"));
        var oldLocked = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "An old locked topic", "Old"));

        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {sticky}");
        var adminId = this.UserId(HostApplication.AdminName);

        // the moved topic is the latest one (on the first page also with the topics of the other tests)
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        // a deleted reply of the announcement
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostMessage?t={announcement}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "A reply that is deleted" });

        OkPage(response, body);

        this.Scalar(
            $"""
             update yaf_Message set Flags = Flags | 8 where TopicID = {announcement} and Position > 0;
             update yaf_Topic set Priority = 1, Flags = Flags | 1, Styles = 'color: teal', NumPosts = 200 where TopicID = {sticky};
             update yaf_Topic set Priority = 2, NumPosts = 50 where TopicID = {announcement};
             update yaf_Topic set Flags = Flags | 1, LastPosted = '2001-01-01 10:00:00Z' where TopicID = {oldLocked};
             insert into yaf_Topic (ForumID, UserID, UserName, Posted, Topic, Views, Priority, NumPosts, Flags, TopicMovedID, LastPosted)
                 values ({forumId}, {adminId}, 'Admin', '{now}', 'A moved topic', 0, 0, 1, 0, {oldLocked}, '{now}');
             select 1
             """);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseStyledTopicTitles"] = "true" });

        try
        {
            using var member = await this.SignInAsync("ListReader");

            (response, body) = await HtmlForms.GetAsync(member, $"/forum/{forumId}/test-forum");

            OkPage(response, body);

            body.Should().Contain("fa-thumbtack", "the sticky topic has its badge")
                .And.Contain("fa-bullhorn", "the announcement has its badge")
                .And.Contain("fa-arrows-alt fa-fw me-1\"></i>Moved</span><a class=\"topic-title\" href=\"/topic/" + oldLocked + "/", "the moved topic has its badge and links the topic")
                .And.MatchRegex(
                    @"fa-lock[^""]*""></i></span>[\s\S]{0,600}?A sticky locked topic",
                    "the locked topic has the lock icon (the legend has one too)");
            body.Should().Contain("color: teal", "the subject has its style");
            body.Should().Contain("/a-sticky-locked-topic/10\"", "the long topic links the first and its last pages")
                .And.Contain("/a-sticky-locked-topic/8\"").And.NotContain("/a-sticky-locked-topic/5\"");
            body.Should().Contain("/an-announcement/3\"", "the shorter topic links all its pages");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseStyledTopicTitles"] = "false" });

            // the faked counts would break the pages of the topics
            this.Scalar($"update yaf_Topic set NumPosts = 1 where TopicID in ({sticky}, {announcement}); delete from yaf_Topic where Topic = 'A moved topic'; select 1");
        }
    }
}
