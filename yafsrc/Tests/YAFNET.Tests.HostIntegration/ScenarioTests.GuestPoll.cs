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
/// A guest creates a poll for the own topic. All guests are the same user, so the topic must be written from the address
/// of the guest.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Guest_Adds_A_Poll_To_The_Own_Topic()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var forumId = await this.CreatePrivateForumAsync(admin, "Guest poll forum");
        var guests = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Guests'");

        // read, post, reply, poll, vote and edit
        this.Scalar(
            $"""
             insert into yaf_AccessMask (BoardID, Name, Flags, SortOrder) values (1, 'Guest polls', {1 | 2 | 4 | 16 | 32 | 128}, 50);
             update yaf_ForumAccess set AccessMaskID = (select AccessMaskID from yaf_AccessMask where Name = 'Guest polls') where ForumID = {forumId} and GroupID = {guests};
             delete from yaf_ActiveAccess;
             select 1
             """);

        // an own address, the other guests of the tests would wait (the delay between two posts)
        using var guest = this.Host.CreateBrowser(IPAddress.Parse("203.0.113.90"));

        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.From"] = "Polling Paula", ["Input.TopicSubject"] = "A poll of a guest", ["Input.Editor"] = "Vote", ["Input.AddPoll"] = "true"
            });

        OkPage(response, body);

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'A poll of a guest'");
        var editor = $"/PollEdit?t={topicId}&f={forumId}";

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/PollEdit", Shorten(body));

        // the topic of another guest
        var address = this.Value($"select IP from yaf_Message where TopicID = {topicId}").ToString();

        this.Scalar($"update yaf_Message set IP = '203.0.113.7' where TopicID = {topicId}; select 1");

        (response, body) = await HtmlForms.GetAsync(guest, editor);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the topic is from another address");

        this.Scalar($"update yaf_Message set IP = '{address}' where TopicID = {topicId}; select 1");

        (response, body) = await HtmlForms.SubmitAsync(
            guest,
            editor,
            "SavePoll",
            new Dictionary<string, string>
            {
                ["Input.Question"] = "Do guests vote?", ["Input.Choices[0].ChoiceName"] = "Yes", ["Input.Choices[1].ChoiceName"] = "No"
            });

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_Topic where TopicID = {topicId} and PollID is not null").Should().Be(1, Shorten(body));
    }
}
