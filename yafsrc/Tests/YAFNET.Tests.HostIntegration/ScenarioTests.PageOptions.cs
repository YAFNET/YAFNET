/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Pages with rare options: the login menu without the forum rules, the closed list of the active users, the post of an
/// ignored user, a long topic name in the last post, a poll and the ad on the page of a post, the conversation that is
/// opened first, a tag in the search.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Guest_Menu_And_Active_Users_Options()
    {
        await this.RegisterAsync("OptionsMember");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("OptionsMember");
        using var guest = this.Host.CreateBrowser();

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.ShowRulesForRegistration"] = "false",
                ["Input.ActiveUsersViewPermissions"] = "0",
                ["Input.ShowGuestsInDetailedActiveList"] = "true"
            });

        try
        {
            var (_, body) = await HtmlForms.GetAsync(guest, "/");

            body.Should().Contain("href=\"/Account/Register\"", "the link leads to the registration, not to the rules");

            var (response, _) = await HtmlForms.GetAsync(member, "/ActiveUsers");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "nobody can see the list");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.ActiveUsersViewPermissions"] = "1" });

            (response, body) = await HtmlForms.GetAsync(member, "/ActiveUsers");

            OkPage(response, body);
            body.Should().Contain("href=\"/active-users/2\"", "the tab with the guests");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.ShowRulesForRegistration"] = "true",
                    ["Input.ActiveUsersViewPermissions"] = "1",
                    ["Input.ShowGuestsInDetailedActiveList"] = "false"
                });
        }
    }

    [Test]
    public async Task Ignored_Post_Long_Topic_Name_And_Poll_On_The_Post_Page()
    {
        const string LongName = "A very long name of a topic that the last post of the board index has to cut because it does not fit";

        var readerId = await this.RegisterAsync("IgnoringReader");
        var posterId = await this.RegisterAsync("IgnoredPoster");
        var messageId = await this.PostTopicAsync("IgnoredPoster", LongName, "The ignored text");
        var topicId = this.TopicOf(messageId);

        this.Scalar(
            $"""
             insert into yaf_IgnoreUser (UserID, IgnoredUserID) values ({readerId}, {posterId});
             update yaf_Topic set Styles = 'color: #112233' where TopicID = {topicId};
             insert into yaf_Poll (Question, UserID, Flags) values ('A question on the page', {posterId}, 0);
             update yaf_Topic set PollID = (select max(PollID) from yaf_Poll) where TopicID = {topicId};
             insert into yaf_Choice (PollID, Choice, Votes) select max(PollID), 'First choice', 0 from yaf_Poll;
             insert into yaf_Choice (PollID, Choice, Votes) select max(PollID), 'Second choice', 0 from yaf_Poll;
             select 1
             """);

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var reader = await this.SignInAsync("IgnoringReader");
        using var guest = this.Host.CreateBrowser();

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.UseStyledTopicTitles"] = "true", ["Input.AdPost"] = "The [b]ad[/b] text", ["Input.AllowPollChangesAfterFirstVote"] = "true"
            });

        try
        {
            var (response, body) = await HtmlForms.GetAsync(reader, $"/topic/{topicId}/name");

            OkPage(response, body);
            body.Should().Contain("post-ignored-text").And.Contain($"data-bs-target=\"#MessageRow{messageId}\"");

            (response, body) = await HtmlForms.GetAsync(reader, "/");

            OkPage(response, body);
            body.Should().Contain($"title=\"{LongName}\"").And.Contain("color: #112233");

            (response, body) = await HtmlForms.GetAsync(guest, $"/Post/{messageId}/name");

            OkPage(response, body);
            body.Should().Contain("A question on the page").And.Contain("The [b]ad[/b] text", "the ad is text");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.UseStyledTopicTitles"] = "false", ["Input.AdPost"] = string.Empty, ["Input.AllowPollChangesAfterFirstVote"] = "false"
                });
        }
    }

    [Test]
    public async Task Messages_Open_The_Latest_Conversation_And_Search_Has_The_Tag()
    {
        var firstId = await this.RegisterAsync("ChatFirst");
        var secondId = await this.RegisterAsync("ChatSecond");

        this.Scalar($"insert into yaf_PrivateMessage (FromUserId, ToUserId, Created, Body, Flags) values ({secondId}, {firstId}, '2026-01-02', 'Hello first', 0); select 1");

        using var member = await this.SignInAsync("ChatFirst");

        var (response, body) = await HtmlForms.GetAsync(member, "/MyMessages");

        OkPage(response, body);
        body.Should().Contain("Hello first", "the conversation is opened");

        (response, body) = await HtmlForms.GetAsync(member, "/Search?tag=blue%20tag");

        OkPage(response, body);
        body.Should().Contain("value=\"blue tag\"");
    }
}
