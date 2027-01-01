/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Tests.HostIntegration;

using System.Collections.Generic;

using AngleSharp.Dom;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The moderation log and the appeals: a moderator deletes the post of a member with a reason, the member gets a
/// notification, sees the entry and appeals, the moderator accepts the appeal and the post is restored; other members
/// see the entry without the name of the moderator, guests are sent to the login.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Appeals_Against_A_Deleted_Post()
    {
        const string Log = "/ModerationLog";
        const string Appeals = "/Moderate/Appeals";

        var memberId = await this.RegisterAsync("Appealer");
        await this.RegisterAsync("LogReader");

        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Topic of the appeal", "The first post"));
        var reply = await this.ReplyAsync("Appealer", topicId, "A reply the moderator deletes");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("Appealer");

        // the moderator deletes the post with a reason
        var (response, body) = await HtmlForms.SubmitAsync(
                                   admin,
                                   $"/DeleteMessage/{reply}",
                                   "Delete",
                                   new Dictionary<string, string> { ["ReasonEditor"] = "Off topic" });

        OkPage(response, body);

        var actionId = this.Scalar($"select max(ModerationActionID) from yaf_ModerationAction where MessageID = {reply} and Action = 1");

        actionId.Should().BePositive();
        this.Scalar($"select count(*) from yaf_Activity where UserID = {memberId} and ModerationActionID = {actionId} and Notification = 1")
            .Should().Be(1, "the member gets a notification");

        // the notification
        (response, body) = await HtmlForms.GetAsync(member, "/Notification");

        OkPage(response, body);
        body.Should().Contain($"data-moderation=\"{actionId}\"").And.Contain("Deleted a post in");

        // the entries of the member: the reason and the appeal, the notification is read
        (response, body) = await HtmlForms.GetAsync(member, $"{Log}?mine=true");

        OkPage(response, body);
        body.Should().Contain($"id=\"Action{actionId}\"").And.Contain("Off topic").And.Contain($"AppealToggle{actionId}");
        this.Scalar($"select count(*) from yaf_Activity where UserID = {memberId} and ModerationActionID = {actionId} and Notification = 1")
            .Should().Be(0);

        // another member sees the entry, not the name of the moderator and no appeal
        using (var reader = await this.SignInAsync("LogReader"))
        {
            (response, body) = await HtmlForms.GetAsync(reader, Log);

            OkPage(response, body);
            body.Should().Contain($"id=\"Action{actionId}\"").And.Contain("A moderator").And.NotContain($"AppealToggle{actionId}");
        }

        // guests are sent to the login (members only by default)
        using (var guest = this.Host.CreateBrowser())
        {
            (response, _) = await HtmlForms.GetAsync(guest, Log);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWithEquivalentOf(Log);
        }

        // the appeal
        (response, body) = await HtmlForms.SubmitAsync(
                               member,
                               $"{Log}?mine=true",
                               "Appeal",
                               new Dictionary<string, string> { ["appealText"] = "It was on topic" });

        OkPage(response, body);
        this.Scalar($"select AppealStatus from yaf_ModerationAction where ModerationActionID = {actionId}").Should().Be(1);
        body.Should().Contain("Appeal open").And.Contain("It was on topic").And.NotContain($"AppealToggle{actionId}");

        // the tabs of another page of the log start with the first page
        (response, body) = await HtmlForms.GetAsync(admin, $"{Log}/2");

        OkPage(response, body);
        body.Should().Contain($"href=\"{Log}?mine=true\"").And.Contain($"href=\"{Log}?open=true\"").And.NotContain($"href=\"{Log}/2?");

        // the moderator sees the open appeal
        (response, body) = await HtmlForms.GetAsync(admin, "/Moderate/Moderate");

        OkPage(response, body);
        body.Should().Contain("id=\"AppealsTotal\"").And.Contain("id=\"ModerationLogLink\"").And.Contain("id=\"OpenAppeals\"");

        (response, body) = await HtmlForms.GetAsync(admin, Appeals);

        OkPage(response, body);
        body.Should().Contain($"id=\"Appeal{actionId}\"").And.Contain("It was on topic").And.Contain($"OwnDecision{actionId}");

        bool Row(IElement button) => button.GetAttribute("formaction")?.Contains($"id={actionId}") == true;

        // a rejection needs an answer
        (response, body) = await HtmlForms.SubmitAsync(admin, Appeals, "Reject", new Dictionary<string, string> { ["answer"] = " " }, Row);

        OkPage(response, body);
        this.Scalar($"select AppealStatus from yaf_ModerationAction where ModerationActionID = {actionId}").Should().Be(1);

        // accepted: the post is restored
        (response, body) = await HtmlForms.SubmitAsync(admin, Appeals, "Accept", new Dictionary<string, string> { ["answer"] = "Sorry, you are right" }, Row);

        OkPage(response, body);
        body.Should().Contain("id=\"NoAppeals\"");
        this.Scalar($"select AppealStatus from yaf_ModerationAction where ModerationActionID = {actionId}").Should().Be(2);
        this.Scalar($"select Flags & 8 from yaf_Message where MessageID = {reply}").Should().Be(0, "the post is restored");

        // the member gets the answer
        this.Scalar($"select count(*) from yaf_Activity where UserID = {memberId} and ModerationActionID = {actionId} and (Flags & 262144) = 262144")
            .Should().Be(1);

        (response, body) = await HtmlForms.GetAsync(member, $"{Log}?mine=true");

        OkPage(response, body);
        body.Should().Contain("Appeal accepted").And.Contain("Sorry, you are right");

        // a member can't decide appeals
        (response, _) = await HtmlForms.GetAsync(member, Appeals);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWithEquivalentOf(Appeals);
    }
}
