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
/// Admin > Restore with deleted posts and topics: a post is restored, a post is erased, all deleted posts are
/// erased; the deleted topics of the filter are erased, the deleted topics without posts are erased.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Restores_And_Erases_Deleted_Posts_And_Topics()
    {
        await this.RegisterAsync("Restorer");

        var first = await this.PostTopicAsync("Restorer", "A topic with deleted replies", "The first post");
        var topicId = this.TopicOf(first);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var replies = new List<long>();

        foreach (var text in new[] { "A reply to restore", "A reply to erase", "A reply of the erased ones" })
        {
            var (replied, replyBody) = await HtmlForms.SubmitAsync(
                admin,
                $"/PostMessage?t={topicId}&f={forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = text });

            OkPage(replied, replyBody);

            replies.Add(this.Scalar($"select max(MessageID) from yaf_Message where TopicID = {topicId}"));
        }

        replies.Distinct().Should().HaveCount(3, "every reply is saved");

        var filtered = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "A filtered deleted topic", "Filtered"));
        var other = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Another deleted topic", "Other"));
        var empty = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "An empty deleted topic", "Empty"));

        this.Scalar(
            $"""
             update yaf_Message set Flags = Flags | 8 where MessageID in ({string.Join(", ", replies)});
             update yaf_Topic set Flags = Flags | 8 where TopicID in ({filtered}, {other}, {empty});
             update yaf_Topic set NumPosts = 0 where TopicID = {empty};
             select 1
             """);

        const string Page = "/Admin/Restore";

        bool ButtonOf(AngleSharp.Dom.IElement button, string parameter) =>
            button.GetAttribute("formaction")?.Contains(parameter, StringComparison.OrdinalIgnoreCase) == true;

        string Flags(long messageId) => $"select Flags & 8 from yaf_Message where MessageID = {messageId}";
        string Exists(string table, string id, long value) => $"select count(*) from yaf_{table} where {id} = {value}";

        // a post is restored, a post is erased
        var (response, body) = await HtmlForms.SubmitAsync(admin, Page, "RestorePost", button: b => ButtonOf(b, $"messageId={replies[0]}"));

        OkPage(response, body);

        this.Scalar(Flags(replies[0])).Should().Be(0, $"the post is restored: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeletePost", button: b => ButtonOf(b, $"messageId={replies[1]}"));

        OkPage(response, body);

        this.Scalar(Exists("Message", "MessageID", replies[1])).Should().Be(0, $"the post is erased: {Shorten(body)}");

        // all deleted posts are erased
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeleteAllPosts");

        OkPage(response, body);

        this.Scalar(Exists("Message", "MessageID", replies[2])).Should().Be(0, $"all deleted posts are erased: {Shorten(body)}");
        this.Scalar(Exists("Message", "MessageID", replies[0])).Should().Be(1, "the restored post stays");

        // the deleted topics of the filter are erased
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Refresh", new Dictionary<string, string> { ["Filter"] = "filtered" });

        OkPage(response, body);

        body.Should().Contain("A filtered deleted topic", "the filter shows the topic").And.NotContain("Another deleted topic");

        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeleteAllTopics", new Dictionary<string, string> { ["Filter"] = "filtered" });

        OkPage(response, body);

        this.Scalar(Exists("Topic", "TopicID", filtered)).Should().Be(0, $"the topic of the filter is erased: {Shorten(body)}");
        this.Scalar(Exists("Topic", "TopicID", other)).Should().Be(1, "the other topic stays");

        // the deleted topics without posts are erased
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeleteZeroTopics");

        OkPage(response, body);

        this.Scalar(Exists("Topic", "TopicID", empty)).Should().Be(0, $"the topic without posts is erased: {Shorten(body)}");
        this.Scalar(Exists("Topic", "TopicID", other)).Should().Be(1, "the topic with posts stays");
    }
}
