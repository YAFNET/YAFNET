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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The poll editor: a poll without a question or with one choice is refused, a poll that hides the results until
/// it closes gets one day without a closing date, the poll is edited again with its closing date and without one; a member without
/// the poll access can not edit it, an unknown poll is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Creates_And_Edits_A_Poll_With_Checks()
    {
        await this.RegisterAsync("PollViewer");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.TopicSubject"] = "A poll with checks", ["Input.Editor"] = "Vote please", ["Input.AddPoll"] = "true"
            });

        OkPage(response, body);

        var editor = response.RequestMessage!.RequestUri!.PathAndQuery;
        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'A poll with checks'");

        async Task<string> SaveAsync(Dictionary<string, string> values)
        {
            var (saved, savedBody) = await HtmlForms.SubmitAsync(admin, editor, "SavePoll", values);

            OkPage(saved, savedBody);

            return savedBody;
        }

        // the checks
        (await SaveAsync(new Dictionary<string, string> { ["Input.Question"] = " ", ["Input.Choices[0].ChoiceName"] = "Red", ["Input.Choices[1].ChoiceName"] = "Blue" }))
            .Should().Contain("You must enter a poll question.");
        (await SaveAsync(new Dictionary<string, string> { ["Input.Question"] = "Only one?", ["Input.Choices[0].ChoiceName"] = "Red" }))
            .Should().Contain("A poll needs at least two choices.");

        this.Scalar($"select count(*) from yaf_Topic where TopicID = {topicId} and PollID is not null").Should().Be(0, "no poll is saved");

        // the results are hidden until it closes: one day
        await SaveAsync(
            new Dictionary<string, string>
            {
                ["Input.Question"] = "Which color?",
                ["Input.Choices[0].ChoiceName"] = "Red",
                ["Input.Choices[1].ChoiceName"] = "Blue",
                ["Input.IsClosedBoundCheckBox"] = "true",
                ["Input.PollExpire"] = string.Empty
            });

        var pollId = this.Scalar($"select PollID from yaf_Topic where TopicID = {topicId}");

        pollId.Should().BeGreaterThan(0);
        Convert.ToDateTime(this.Value($"select Closes from yaf_Poll where PollID = {pollId}")).ToUniversalTime()
            .Should().BeCloseTo(DateTime.UtcNow.AddDays(1), TimeSpan.FromMinutes(5), "the poll closes after one day");

        // edited again
        var edit = $"/PollEdit?pollId={pollId}&t={topicId}&f={forumId}";

        (response, body) = await HtmlForms.GetAsync(admin, edit);

        OkPage(response, body);

        body.Should().Contain("value=\"Which color?\"").And.Contain("value=\"Blue\"");

        // a poll without a closing date has no days in the field
        this.Scalar($"update yaf_Poll set Closes = null where PollID = {pollId}; select 1");

        (response, body) = await HtmlForms.GetAsync(admin, edit);

        OkPage(response, body);

        var expire = await new HtmlParser().ParseDocumentAsync(body);

        expire.QuerySelector("input[name='Input.PollExpire']")!.GetAttribute("value").Should().BeNullOrEmpty("the poll does not close");

        // a member without the poll access, an unknown poll
        using (var member = await this.SignInAsync("PollViewer"))
        {
            (response, _) = await HtmlForms.GetAsync(member, edit);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the member can not edit the poll");
        }

        (response, _) = await HtmlForms.GetAsync(admin, $"/PollEdit?pollId=99999&t={topicId}&f={forumId}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the unknown poll is refused");
    }
}
