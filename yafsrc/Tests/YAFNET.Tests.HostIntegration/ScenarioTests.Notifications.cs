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

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The notifications and the activity stream with every kind of activity: the lists, the filters and the next
/// entries of the script, a notification and an achievement marked as read, all marked as read, the filter reset.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Reads_The_Notifications_And_The_Activity()
    {
        var userId = await this.RegisterAsync("Notified");

        var messageId = await this.PostTopicAsync("Notified", "A topic with activities", "Activities");
        var topicId = this.TopicOf(messageId);
        var adminId = this.UserId(HostApplication.AdminName);
        var achievement = this.Scalar("select min(AchievementID) from yaf_Achievement where BoardID = 1");

        // every kind of activity (the unlocked achievement also with an unknown achievement)
        var flags = new[] { 1, 8, 512, 1024, 2048, 4096, 8192, 16384, 32768 };

        var rows = string.Join(
            ";\n",
            flags.Select(
                f => $"insert into yaf_Activity (UserID, Created, Flags, TopicID, MessageID, FromUserID, Notification) values ({userId}, '2026-12-01 10:00:00Z', {f}, {topicId}, {messageId}, {adminId}, 1)"));

        this.Scalar(
            $"""
             {rows};
             insert into yaf_Activity (UserID, Created, Flags, FromUserID, AchievementID, Notification) values ({userId}, '2026-12-01 11:00:00Z', 65536, {userId}, {achievement}, 1);
             insert into yaf_Activity (UserID, Created, Flags, FromUserID, AchievementID, Notification) values ({userId}, '2026-12-01 11:00:00Z', 65536, {userId}, 99999, 1);
             select 1
             """);

        using var member = await this.SignInAsync("Notified");

        const string Unread = "select count(*) from yaf_Activity where UserID = {0} and Notification = 1";

        // the lists and the next entries of the script
        var (response, body) = await HtmlForms.GetAsync(member, "/Notification");

        OkPage(response, body);

        body.Should().Contain("A topic with activities", "the notifications are listed");

        foreach (var url in new[]
                 {
                     "/Notification?handler=LoadMoreNotifications&pageIndex=0&size=20&wasMentioned=true&receivedThanks=true&wasQuoted=true&watchForumReply=true&watchTopicReply=true&becomeFriends=true&unlockedAchievement=true",
                     "/Notification?handler=LoadMoreNotifications&pageIndex=0&size=20&wasMentioned=true",
                     "/MyAccount?handler=LoadMoreActivity&pageIndex=0&size=20&createdTopic=true&createdReply=true&givenThanks=true&becomeFriends=true",
                     "/MyAccount?handler=LoadMoreActivity&pageIndex=-1&size=500&createdTopic=true"
                 })
        {
            using var more = await member.GetAsync(url);

            more.StatusCode.Should().Be(HttpStatusCode.OK, url);
            (await more.Content.ReadAsStringAsync()).Should().Contain("A topic with activities", url);
        }

        (response, body) = await HtmlForms.GetAsync(member, "/MyAccount");

        OkPage(response, body);

        // a notification and an achievement are marked as read
        var before = this.Scalar(string.Format(Unread, userId));

        (response, body) = await HtmlForms.SubmitAsync(member, "/Notification", "MarkRead");

        OkPage(response, body);

        this.Scalar(string.Format(Unread, userId)).Should().BeLessThan(before, $"the notification is read: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Notification",
            "MarkAchievementRead",
            button: b => b.GetAttribute("formaction")?.EndsWith($"id={achievement}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Activity where UserID = {userId} and AchievementID = {achievement} and Notification = 1")
            .Should().Be(0, $"the achievement is read: {Shorten(body)}");

        // the filters, the reset, all read
        var filter = await AntiforgeryAsync(member, "/Notification");

        filter["WasMentioned"] = "true";
        filter["ReceivedThanks"] = "false";

        using (var filtered = await member.PostAsync("/Notification", new FormUrlEncodedContent(filter)))
        {
            filtered.StatusCode.Should().Be(HttpStatusCode.OK, "the filter is applied");
        }

        (response, body) = await HtmlForms.SubmitAsync(member, "/Notification", "Reset");

        OkPage(response, body);

        (response, body) = await HtmlForms.SubmitAsync(member, "/Notification", "MarkAll");

        OkPage(response, body);

        this.Scalar(string.Format(Unread, userId)).Should().Be(0, $"all notifications are read: {Shorten(body)}");
    }
}
