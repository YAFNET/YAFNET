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

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// States of pages which are rare: closed appeals, hidden values of the settings history, members without a role, ...
/// </summary>
public partial class ScenarioTests
{
    /// <summary>
    /// The moderation log shows decided appeals, refuses an empty, a late and a foreign appeal and has pages.
    /// </summary>
    [Test]
    public async Task Moderation_Log_Shows_Decided_Appeals_And_Refuses_Others()
    {
        const string Log = "/ModerationLog";

        var memberId = await this.RegisterAsync("AppealStates");
        await this.RegisterAsync("AppealStranger");

        var adminId = this.UserId(HostApplication.AdminName);

        var entries = string.Join(
            ";\n",
            Enumerable.Range(1, 26).Select(
                i => $"insert into yaf_ModerationAction (BoardID, Action, ModeratorID, UserID, Subject, Reason, Created, AppealStatus) values (1, 11, {adminId}, {memberId}, 'State', 'Reason {i}', '{SqlDate(DateTime.UtcNow.AddDays(-400).AddMinutes(-i))}', 0)"));

        // a rejected appeal, an open appeal, a new warning, 26 old warnings
        this.Scalar(
            $"""
             insert into yaf_ModerationAction (BoardID, Action, ModeratorID, UserID, Subject, Reason, Created, AppealStatus, AppealText, Appealed, DecidedBy, Decided, Answer)
                 values (1, 11, {adminId}, {memberId}, 'State', 'Rejected reason', '{SqlDate(DateTime.UtcNow.AddHours(-3))}', 3, 'I did not do it', '{SqlDate(DateTime.UtcNow.AddHours(-2))}', {adminId}, '{SqlDate(DateTime.UtcNow.AddHours(-1))}', 'You did');
             insert into yaf_ModerationAction (BoardID, Action, ModeratorID, UserID, Subject, Reason, Created, AppealStatus, AppealText, Appealed)
                 values (1, 11, {adminId}, {memberId}, 'State', 'Open reason', '{SqlDate(DateTime.UtcNow.AddHours(-3))}', 1, 'Please look again', '{SqlDate(DateTime.UtcNow.AddHours(-2))}');
             insert into yaf_ModerationAction (BoardID, Action, ModeratorID, UserID, Subject, Reason, Created, AppealStatus)
                 values (1, 11, {adminId}, {memberId}, 'State', 'New reason', '{SqlDate(DateTime.UtcNow.AddHours(-3))}', 0);
             {entries};
             select 1
             """);

        try
        {
            long Entry(string reason) => this.Scalar($"select ModerationActionID from yaf_ModerationAction where UserID = {memberId} and Reason = '{reason}'");
            long Status(string reason) => this.Scalar($"select AppealStatus from yaf_ModerationAction where UserID = {memberId} and Reason = '{reason}'");

            using var member = await this.SignInAsync("AppealStates");

            var (response, body) = await HtmlForms.GetAsync(member, $"{Log}?mine=true");

            OkPage(response, body);
            body.Should().Contain("data-appeal=\"Rejected\"").And.Contain("Appeal rejected").And.Contain("I did not do it").And.Contain("You did");
            body.Should().Contain($"AppealToggle{Entry("New reason")}").And.NotContain($"Decide{Entry("Open reason")}", "a member decides no appeal");
            body.Should().NotContain("Reason 26<", "only the first page is shown");

            // the second page
            (response, body) = await HtmlForms.GetAsync(member, $"{Log}/2?mine=true");

            OkPage(response, body);
            body.Should().Contain("Reason 26").And.NotContain("Rejected reason");

            // an empty appeal, an appeal which is too late
            foreach (var (reason, text, message) in new[]
                     {
                         ("New reason", " ", "Please write why the decision was wrong."),
                         ("Reason 1", "Too late", "appeal against this decision (anymore).")
                     })
            {
                using var refused = await PostAppealAsync(member, Entry(reason), text);

                refused.StatusCode.Should().Be(HttpStatusCode.Found, reason);
                Status(reason).Should().Be(0, reason);

                (response, body) = await HtmlForms.GetAsync(member, $"{Log}?mine=true");

                OkPage(response, body);
                WebUtility.HtmlDecode(body).Should().Contain(message, reason);
            }

            // the entry of another member, an unknown entry
            using (var stranger = await this.SignInAsync("AppealStranger"))
            {
                foreach (var id in new[] { Entry("New reason"), 999999 })
                {
                    using var refused = await PostAppealAsync(stranger, id, "For a friend");

                    refused.Headers.Location!.OriginalString.Should().Contain("Info", $"{id}");
                }
            }

            Status("New reason").Should().Be(0);

            // the moderator sees the open appeals with the link to decide them
            using var admin = await this.SignInAsync(HostApplication.AdminName);

            (response, body) = await HtmlForms.GetAsync(admin, $"{Log}?open=true");

            OkPage(response, body);
            body.Should().Contain($"id=\"Decide{Entry("Open reason")}\"").And.Contain("Please look again").And.NotContain("Rejected reason");
        }
        finally
        {
            this.Scalar($"delete from yaf_ModerationAction where UserID = {memberId}; select 1");
        }
    }

    /// <summary>
    /// The history of the settings hides secrets, names the values of the settings and restores one of several values.
    /// </summary>
    [Test]
    public async Task Settings_History_Shows_The_Values_And_Restores_One_Setting()
    {
        const string Page = "/Admin/SettingsHistory";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var maxId = this.Scalar("select coalesce(max(SettingsVersionID), 0) from yaf_SettingsVersion");

        try
        {
            // two values are changed, one is restored
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.AppealDays"] = "33", ["Input.NewMemberDays"] = "44" });

            var saved = this.Scalar("select max(SettingsVersionID) from yaf_SettingsVersion");

            this.Scalar($"select count(*) from yaf_SettingsChange where SettingsVersionID = {saved}").Should().Be(2);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Revert",
                form: $"#Version{saved} tr[data-setting='appealdays'] form");

            OkPage(response, body);
            body.Should().Contain("1 settings got their old value back.");
            this.Scalar("select Value from yaf_Registry where Name = 'appealdays' and BoardID is null").Should().NotBe(33);
            this.Scalar("select Value from yaf_Registry where Name = 'newmemberdays' and BoardID is null").Should().Be(44);

            // values of every kind, more versions than a page has
            var many = string.Join(
                ";\n",
                Enumerable.Range(1, 21).Select(
                    i => $"insert into yaf_SettingsVersion (BoardID, Created, Source) values (1, '{SqlDate(DateTime.UtcNow.AddDays(-i))}', ''); insert into yaf_SettingsChange (SettingsVersionID, Name, IsBoard, OldValue, NewValue) values (last_insert_rowid(), 'pagedsetting', 0, '{i}', '{i + 1}')"));

            this.Scalar(
                $"""
                 insert into yaf_SettingsVersion (BoardID, Created, Source) values (1, '{SqlDate(DateTime.UtcNow)}', 'Admin_Settings');
                 insert into yaf_SettingsChange (SettingsVersionID, Name, IsBoard, OldValue, NewValue)
                     select max(SettingsVersionID), 'statessecretkey', 0, 'the-old-secret', 'the-new-secret' from yaf_SettingsVersion;
                 insert into yaf_SettingsChange (SettingsVersionID, Name, IsBoard, OldValue, NewValue)
                     select max(SettingsVersionID), 'defaultcollapsiblepanelstate', 0, '', '0' from yaf_SettingsVersion;
                 insert into yaf_SettingsChange (SettingsVersionID, Name, IsBoard, OldValue, NewValue)
                     select max(SettingsVersionID), 'newmembernolinks', 0, 'False', 'True' from yaf_SettingsVersion;
                 insert into yaf_SettingsChange (SettingsVersionID, Name, IsBoard, OldValue, NewValue)
                     select max(SettingsVersionID), 'statestext', 0, 'one', '{new string('x', 81)}' from yaf_SettingsVersion;
                 {many};
                 select 1
                 """);

            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?q=statessecretkey");

            OkPage(response, body);
            body.Should().Contain("data-setting=\"statessecretkey\"").And.Contain(">hidden</em>").And.NotContain("the-old-secret").And.NotContain("the-new-secret");

            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?q=defaultcollapsiblepanelstate");

            OkPage(response, body);
            body.Should().Contain(">empty</em>").And.Contain("Default Collapsible Panel State").And.Contain("Expanded");

            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?q=newmembernolinks");

            OkPage(response, body);
            body.Should().MatchRegex("settings-old\">No</td>\\s*<td class=\"settings-new\">Yes</td>");

            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?q=statestext");

            OkPage(response, body);
            body.Should().Contain("<pre class=\"settings-value mb-0\">");

            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}/2?q=pagedsetting");

            OkPage(response, body);
            System.Text.RegularExpressions.Regex.Count(body, "id=\"Version\\d+\"").Should().Be(1, "the last version is on the second page");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.AppealDays"] = "14", ["Input.NewMemberDays"] = "0" });

            this.Scalar(
                $"""
                 delete from yaf_SettingsChange where SettingsVersionID > {maxId};
                 delete from yaf_SettingsVersion where SettingsVersionID > {maxId};
                 select 1
                 """);
        }
    }

    /// <summary>
    /// The community health compares with the period before and lists the regulars who stopped to post.
    /// </summary>
    [Test]
    public async Task Community_Health_Lists_Lapsing_Regulars_And_The_Reply_Times()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var lapsedId = await this.RegisterAsync("LapsedRegular");
        var adminId = this.UserId(HostApplication.AdminName);
        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{firstForum}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "Health forum", ["Input.Description"] = "Reply times" });

        OkPage(response, body);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Health forum'");

        var oldTopic = this.TopicOf((int)await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Health of the last period"));
        var newTopic = this.TopicOf((int)await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Health of this period"));

        string Post(long topic, int user, DateTime posted, int position) =>
            $"insert into yaf_Message (TopicID, UserID, Posted, Message, IP, Flags, Position, Indent) values ({topic}, {user}, '{SqlDate(posted)}', 'A reply', '127.0.0.1', 22, {position}, 0)";

        var lastPeriod = DateTime.UtcNow.AddDays(-45);
        var thisPeriod = DateTime.UtcNow.AddDays(-5);
        var replierId = await this.RegisterAsync("HealthReplier");

        // five replies of the regular in the period before (the first after three hours), a reply after 60 hours in this period
        this.Scalar(
            $"""
             update yaf_Topic set Posted = '{SqlDate(lastPeriod)}', NumPosts = 6 where TopicID = {oldTopic};
             update yaf_Message set Posted = '{SqlDate(lastPeriod)}' where TopicID = {oldTopic};
             update yaf_Topic set Posted = '{SqlDate(thisPeriod)}', NumPosts = 2 where TopicID = {newTopic};
             update yaf_Message set Posted = '{SqlDate(thisPeriod)}' where TopicID = {newTopic};
             {string.Join(";\n", Enumerable.Range(1, 5).Select(i => Post(oldTopic, lapsedId, lastPeriod.AddHours(3 * i), i)))};
             {Post(newTopic, replierId, thisPeriod.AddHours(60), 1)};
             select 1
             """);

        (response, body) = await HtmlForms.GetAsync(admin, "/Admin/CommunityHealth");

        OkPage(response, body);

        body.Should().Contain($"data-member=\"{lapsedId}\"").And.NotContain("id=\"NoLapsing\"").And.NotContain($"data-member=\"{adminId}\"");
        body.Should().Contain("health-change", "the period before had topics");

        System.Text.RegularExpressions.Regex.Match(
                body,
                $"data-forum=\"{forumId}\">.*?</tr>",
                System.Text.RegularExpressions.RegexOptions.Singleline).Value
            .Should().Contain("100 %").And.Contain("2.5 days", "the first reply came after two and a half days");
    }

    /// <summary>
    /// The access check names a member without a role, who is not approved or new, and refuses unknown names and roles.
    /// </summary>
    [Test]
    public async Task Access_Check_Explains_Members_Without_Access()
    {
        const string Page = "/Admin/AccessCheck";

        var userId = await this.RegisterAsync("AccessStates");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(admin, Page, "CheckUser", new Dictionary<string, string> { ["UserName"] = " " });

        OkPage(response, body);
        body.Should().Contain("There is no member with this name.");

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?u=999999");

        OkPage(response, body);
        body.Should().Contain("There is no member with this name.").And.NotContain("id=\"AccessSummary\"");

        (response, _) = await HtmlForms.GetAsync(admin, $"{Page}?g=999999");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the role does not exist");

        // no role chosen
        using (var none = await admin.PostAsync($"{Page}/CheckGroup", new FormUrlEncodedContent(await AntiforgeryAsync(admin, Page))))
        {
            body = await none.Content.ReadAsStringAsync();

            none.StatusCode.Should().Be(HttpStatusCode.OK);
            body.Should().Contain("name=\"GroupId\"").And.NotContain("id=\"AccessSummary\"");
        }

        // new by the number of posts
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberPosts"] = "5" });

        try
        {
            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?u={userId}");

            OkPage(response, body);
            body.Should().Contain("id=\"AccessNewMember\"").And.NotContain("id=\"AccessNoRoles\"").And.NotContain("id=\"AccessNotApproved\"");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberPosts"] = "0" });
        }

        // no role and not approved
        this.Scalar(
            $"""
             delete from yaf_UserGroup where UserID = {userId};
             update yaf_User set Flags = Flags & ~2 where UserID = {userId};
             select 1
             """);

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?u={userId}");

        OkPage(response, body);
        body.Should().Contain("id=\"AccessNoRoles\"").And.Contain("id=\"AccessNotApproved\"").And.NotContain("id=\"AccessNewMember\"");
    }

    /// <summary>
    /// Every filter of the notifications hides its entries.
    /// </summary>
    [Test]
    public async Task Notification_Filters_Hide_Their_Entries()
    {
        var userId = await this.RegisterAsync("FilterReader");
        var messageId = await this.PostTopicAsync("FilterReader", "A topic with filters", "Filters");
        var topicId = this.TopicOf(messageId);
        var adminId = this.UserId(HostApplication.AdminName);
        var achievement = this.Scalar("select min(AchievementID) from yaf_Achievement where BoardID = 1");

        // every kind of notification
        var flags = new Dictionary<string, int>
        {
            ["wasMentioned"] = 512,
            ["receivedThanks"] = 1024,
            ["wasQuoted"] = 4096,
            ["watchForumReply"] = 8192,
            ["watchTopicReply"] = 16384
        };

        var rows = string.Join(
            ";\n",
            flags.Values.Select(
                f => $"insert into yaf_Activity (UserID, Created, Flags, TopicID, MessageID, FromUserID, Notification) values ({userId}, '2026-12-01 10:00:00Z', {f}, {topicId}, {messageId}, {adminId}, 1)"));

        this.Scalar(
            $"""
             delete from yaf_Activity where UserID = {userId};
             {rows};
             insert into yaf_Activity (UserID, Created, Flags, FromUserID, AchievementID, Notification) values ({userId}, '2026-12-01 11:00:00Z', 65536, {userId}, {achievement}, 1);
             insert into yaf_ModerationAction (BoardID, Action, ModeratorID, UserID, Subject, Reason, Created, AppealStatus) values (1, 11, {adminId}, {userId}, 'Filter', 'Filter', '{SqlDate(DateTime.UtcNow)}', 0);
             insert into yaf_Activity (UserID, Created, Flags, FromUserID, ModerationActionID, Notification)
                 select {userId}, '2026-12-01 11:00:00Z', 131072, {adminId}, max(ModerationActionID), 1 from yaf_ModerationAction where UserID = {userId};
             select 1
             """);

        using var member = await this.SignInAsync("FilterReader");

        async Task<int> ShownAsync(string only)
        {
            var filter = flags.Keys.Concat(["becomeFriends", "unlockedAchievement", "moderation"])
                .Select(name => $"{name}={(only == null || name == only ? "true" : "false")}");

            using var list = await member.GetAsync($"/Notification?handler=LoadMoreNotifications&pageIndex=0&size=20&{string.Join('&', filter)}");

            list.StatusCode.Should().Be(HttpStatusCode.OK, only);

            return System.Text.RegularExpressions.Regex.Count(await list.Content.ReadAsStringAsync(), "notification-row");
        }

        (await ShownAsync(null)).Should().Be(flags.Count + 2, "all entries are shown");
        (await ShownAsync("none")).Should().Be(0, "all entries are hidden");

        foreach (var name in flags.Keys.Concat(["unlockedAchievement", "moderation"]))
        {
            (await ShownAsync(name)).Should().Be(1, name);
        }

        this.Scalar($"delete from yaf_ModerationAction where UserID = {userId}; select 1");
    }

    /// <summary>
    /// The notice of a new member names the date the limits end and every limit.
    /// </summary>
    [Test]
    public async Task New_Member_Notice_Names_The_Date_And_All_Limits()
    {
        await this.RegisterAsync("DatedNewcomer");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.NewMemberPosts"] = "3",
                ["Input.NewMemberDays"] = "7",
                ["Input.NewMemberNoPrivateMessages"] = "true",
                ["Input.NewMemberNoUploads"] = "true"
            });

        try
        {
            using var member = await this.SignInAsync("DatedNewcomer");

            var (response, page) = await HtmlForms.GetAsync(member, "/");

            OkPage(response, page);
            page.Should().Contain("data-limit=\"pm\"").And.Contain("data-limit=\"uploads\"").And.NotContain("data-limit=\"links\"");
            page.Should().Contain("The limits end when you have 3 posts (you have 0), but not before ");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberPosts"] = "0" });

            (response, page) = await HtmlForms.GetAsync(member, "/");

            OkPage(response, page);
            page.Should().Contain("The limits end on ");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.NewMemberPosts"] = "0",
                    ["Input.NewMemberDays"] = "0",
                    ["Input.NewMemberNoPrivateMessages"] = "false",
                    ["Input.NewMemberNoUploads"] = "false"
                });
        }
    }

    /// <summary>
    /// A topic with an event that is over shows who went, nobody can go anymore.
    /// </summary>
    [Test]
    public async Task Ended_Event_Shows_Who_Went()
    {
        var userId = await this.RegisterAsync("EventWent");
        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Meetup of last week", "It was nice"));
        var start = DateTime.UtcNow.AddDays(-7);

        this.Scalar(
            $"""
             insert into yaf_TopicEvent (TopicID, StartDate, EndDate, AllDay, Location)
                 values ({topicId}, '{SqlDate(start)}', '{SqlDate(start.AddHours(2))}', 0, 'https://www.example.com/meetup');
             select 1
             """);

        using var member = await this.SignInAsync("EventWent");

        var url = $"/topic/{topicId}/meetup";
        var (response, body) = await HtmlForms.GetAsync(member, url);

        OkPage(response, body);
        body.Should().Contain("topic-event-ended").And.Contain("Nobody went.").And.NotContain("topic-event-attend\"")
            .And.Contain("<a href=\"https://www.example.com/meetup\" target=\"_blank\" rel=\"nofollow noopener noreferrer\"");

        this.Scalar(
            $"insert into yaf_EventAttendee (TopicEventID, UserID, Created) select TopicEventID, {userId}, '{SqlDate(start)}' from yaf_TopicEvent where TopicID = {topicId}; select 1");

        (response, body) = await HtmlForms.GetAsync(member, url);

        OkPage(response, body);
        body.Should().Contain("1 went:");

        this.Scalar(
            $"delete from yaf_EventAttendee where UserID = {userId}; delete from yaf_TopicEvent where TopicID = {topicId}; select 1");
    }

    /// <summary>
    /// The image of a category is shown on the start page.
    /// </summary>
    [Test]
    public async Task Category_Image_Is_Shown_On_The_Start_Page()
    {
        using var visitor = this.Host.CreateBrowser();

        var categoryId = this.Scalar("select min(CategoryID) from yaf_Category where BoardID = 1");

        try
        {
            foreach (var (image, source) in new[]
                     {
                         ("states.png", "/states.png\""), ("/images/states.png", "src=\"/images/states.png\"")
                     })
            {
                this.Scalar($"update yaf_Category set CategoryImage = '{image}' where CategoryID = {categoryId}; select 1");

                var (response, body) = await HtmlForms.GetAsync(visitor, "/");

                OkPage(response, body);
                body.Should().Contain(source, image);
            }
        }
        finally
        {
            this.Scalar($"update yaf_Category set CategoryImage = null where CategoryID = {categoryId}; select 1");
        }
    }

    /// <summary>
    /// The events, the polls and the reputation refuse unknown topics, polls and posts.
    /// </summary>
    [Test]
    public async Task Controllers_Refuse_Unknown_Topics_Polls_And_Posts()
    {
        await this.RegisterAsync("RefusedMember");

        var messageId = await this.PostTopicAsync(HostApplication.AdminName, "No event and no poll here", "Nothing");
        var topicId = this.TopicOf(messageId);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var visitor = this.Host.CreateBrowser();

        using (var ics = await visitor.GetAsync($"/Event/Ics?t={topicId}"))
        {
            ics.StatusCode.Should().Be(HttpStatusCode.NotFound, "the topic has no event");
        }

        using var member = await this.SignInAsync("RefusedMember");

        var form = await AntiforgeryAsync(member, "/");

        async Task<HttpResponseMessage> PostAsync(HttpClient browser, string url, Dictionary<string, string> values)
        {
            using var content = new FormUrlEncodedContent(values);

            return await browser.PostAsync(url, content);
        }

        // no topic: the start page, a topic without an event: the topic
        using (var attend = await PostAsync(member, "/Event/Attend", form))
        {
            attend.Headers.Location!.OriginalString.Should().Be("/");
        }

        using (var attend = await PostAsync(member, $"/Event/Attend?t={topicId}", form))
        {
            attend.Headers.Location!.OriginalString.Should().StartWith($"/topic/{topicId}");
        }

        using (var remove = await PostAsync(member, "/Poll/RemovePoll/999999", form))
        {
            remove.Headers.Location!.OriginalString.Should().StartWith("/Info");
        }

        using (var vote = await PostAsync(member, $"/Poll/Vote/1/{topicId}/999999/{forumId}", form))
        {
            vote.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // the reputation: a visitor, a member who has not opened the topic
        var points = this.Scalar($"select Points from yaf_User where Name = '{HostApplication.AdminName}'");
        var visitorForm = await AntiforgeryAsync(visitor, $"/topic/{topicId}/x");

        foreach (var action in new[] { "AddReputation", "RemoveReputation" })
        {
            foreach (var (browser, values) in new[] { (visitor, visitorForm), (member, form) })
            {
                using var reputation = await PostAsync(browser, $"/Reputation/{action}/{messageId}", values);

                reputation.StatusCode.Should().Be(HttpStatusCode.Found, action);
            }
        }

        this.Scalar($"select Points from yaf_User where Name = '{HostApplication.AdminName}'").Should().Be(points);
    }

    /// <summary>
    /// Unknown topics and posts have no conversation.
    /// </summary>
    [Test]
    public async Task Unknown_Conversation_Is_Refused()
    {
        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "No conversation here", "Alone"));

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        foreach (var url in new[] { "/Conversation/999999/999999", $"/Conversation/{topicId}/999999" })
        {
            var (response, _) = await HtmlForms.GetAsync(admin, url);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", url);
        }
    }

    private static string SqlDate(DateTime date) =>
        $"{date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}Z";

    private static async Task<HttpResponseMessage> PostAppealAsync(HttpClient browser, long id, string text)
    {
        var form = await AntiforgeryAsync(browser, "/ModerationLog?mine=true");

        form["appealText"] = text;

        using var content = new FormUrlEncodedContent(form);

        return await browser.PostAsync($"/ModerationLog/1/Appeal?id={id}", content);
    }
}
