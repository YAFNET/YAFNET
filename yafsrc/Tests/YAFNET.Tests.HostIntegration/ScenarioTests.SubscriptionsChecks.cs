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
/// Profile > Subscriptions: the watched forums and topics are unwatched (nothing selected: a warning), a watch of
/// another user that is posted is not removed, the page size of the lists is changed.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Unwatches_Forums_And_Topics()
    {
        const string Page = "/Profile/Subscriptions";

        var userId = await this.RegisterAsync("Unwatcher");
        var otherId = await this.RegisterAsync("OtherWatcher");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Watched topic", "Watch me"));

        this.Scalar(
            $"""
             insert into yaf_WatchForum (ForumID, UserID, Created) values ({forumId}, {userId}, '2026-01-01'), ({forumId}, {otherId}, '2026-01-01');
             insert into yaf_WatchTopic (TopicID, UserID, Created) values ({topicId}, {userId}, '2026-01-01'), ({topicId}, {otherId}, '2026-01-01');
             update yaf_User set NotificationType = 0 where UserID = {userId};
             select 1
             """);

        var otherForumWatch = this.Scalar($"select WatchForumID from yaf_WatchForum where UserID = {otherId}");
        var otherTopicWatch = this.Scalar($"select WatchTopicID from yaf_WatchTopic where UserID = {otherId}");

        using var member = await this.SignInAsync("Unwatcher");

        // the page size of the lists (the select sends the form), the lists are shown with notifications for watched topics
        var (response, body) = await HtmlForms.GetAsync(member, Page);

        OkPage(response, body);

        var token = System.Text.RegularExpressions.Regex
            .Match(body, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        using (var size = await member.PostAsync(
                   $"{Page}?forums=0&topics=0",
                   new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token, ["SizeForums"] = "1", ["SizeTopics"] = "1" })))
        {
            (await size.Content.ReadAsStringAsync()).Should().Contain("Watched topic", $"the lists are shown again: {size.StatusCode}");
        }

        foreach (var (handler, kind, own, other, warning) in new[]
                 {
                     ("UnsubscribeForums", "Forums", $"select count(*) from yaf_WatchForum where UserID = {userId}", $"select count(*) from yaf_WatchForum where WatchForumID = {otherForumWatch}", "Please select forums to unwatch first."),
                     ("UnsubscribeTopics", "Topics", $"select count(*) from yaf_WatchTopic where UserID = {userId}", $"select count(*) from yaf_WatchTopic where WatchTopicID = {otherTopicWatch}", "Please select topics to unwatch first.")
                 })
        {
            // nothing selected
            (response, body) = await HtmlForms.SubmitAsync(member, Page, handler, new Dictionary<string, string> { [$"Input.{kind}[0].Selected"] = "false" });

            body.Should().Contain(warning);
            this.Scalar(own).Should().Be(1);

            // the watch of another user
            (response, body) = await HtmlForms.SubmitAsync(
                member,
                Page,
                handler,
                new Dictionary<string, string>
                {
                    [$"Input.{kind}[0].ID"] = (kind == "Forums" ? otherForumWatch : otherTopicWatch).ToString(),
                    [$"Input.{kind}[0].Selected"] = "true"
                });

            body.Should().Contain("0 subscription(s) removed.");
            this.Scalar(other).Should().Be(1, $"the {kind} watch of the other user stays");

            // the own watch
            (response, body) = await HtmlForms.SubmitAsync(member, Page, handler, new Dictionary<string, string> { [$"Input.{kind}[0].Selected"] = "true" });

            OkPage(response, body);
            body.Should().Contain("1 subscription(s) removed.");
            this.Scalar(own).Should().Be(0, $"the {kind} watch is removed");
        }
    }
}
