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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The poll of a member: the options the board doesn't allow the members (multiple choices, hidden results, images)
/// are not saved although the client sends them, a second poll for the topic is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Poll_Keeps_Only_The_Allowed_Options()
    {
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var userId = await this.RegisterAsync("PollMember");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.AllowMultipleChoices"] = "false",
                ["Input.AllowUsersHidePollResults"] = "false",
                ["Input.AllowUsersImagedPoll"] = "false"
            });

        // the members get the poll access, the access of the member is built again on the next page
        this.Scalar(
            $"""
             update yaf_AccessMask set Flags = Flags | 16 where Name = 'Member Access';
             delete from yaf_ActiveAccess where UserID = {userId};
             select 1
             """);

        try
        {
            using var member = await this.SignInAsync("PollMember");

            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = "A poll of a member", ["Input.Editor"] = "Vote please", ["Input.AddPoll"] = "true"
                });

            OkPage(response, body);

            var editor = response.RequestMessage!.RequestUri!.PathAndQuery;

            editor.Should().StartWithEquivalentOf("/PollEdit", Shorten(body));

            var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'A poll of a member'");

            (response, body) = await HtmlForms.SubmitAsync(
                member,
                editor,
                "SavePoll",
                new Dictionary<string, string>
                {
                    ["Input.Question"] = "Which fruit?",
                    ["Input.QuestionObjectPath"] = "https://images.example.com/fruit.png",
                    ["Input.Choices[0].ChoiceName"] = "Apple",
                    ["Input.Choices[1].ChoiceName"] = "Pear",
                    ["Input.AllowMultipleChoicesCheckBox"] = "true",
                    ["Input.IsClosedBoundCheckBox"] = "true",
                    ["Input.PollExpire"] = "3"
                });

            OkPage(response, body);

            var pollId = this.Scalar($"select PollID from yaf_Topic where TopicID = {topicId}");

            pollId.Should().BeGreaterThan(0, Shorten(body));
            this.Scalar($"select Flags & 12 from yaf_Poll where PollID = {pollId}").Should().Be(0, "no multiple choices and no hidden results");
            this.Value($"select ObjectPath from yaf_Poll where PollID = {pollId}").Should().BeOfType<DBNull>("no image");

            // the editor shows the entered days and all fields for the choices
            (_, body) = await HtmlForms.GetAsync(admin, $"/PollEdit?pollId={pollId}&t={topicId}&f={forumId}");

            System.Text.RegularExpressions.Regex.Match(body, @"<input[^>]*name=""Input.PollExpire""[^>]*>").Value.Should().Contain("value=\"3\"", "a save must not extend the poll");

            // a second poll for the topic
            (response, _) = await HtmlForms.GetAsync(member, $"/PollEdit?t={topicId}&f={forumId}");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the topic has its poll");
        }
        finally
        {
            this.Scalar(
                $"""
                 update yaf_AccessMask set Flags = Flags & ~16 where Name = 'Member Access';
                 delete from yaf_ActiveAccess where UserID = {userId};
                 select 1
                 """);

            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.AllowMultipleChoices"] = "true",
                    ["Input.AllowUsersHidePollResults"] = "true",
                    ["Input.AllowUsersImagedPoll"] = "false"
                });
        }
    }
}
