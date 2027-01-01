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
/// The persistent option (the prune keeps the topic) is for admins and moderators: a member who sends the hidden
/// field with a new topic or a reply changes nothing.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Persistent_Option_Of_A_Member_Is_Ignored()
    {
        var userId = await this.RegisterAsync("PersistentMember");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var member = await this.SignInAsync("PersistentMember");

        // the field is not shown to a member
        var (response, body) = await HtmlForms.GetAsync(member, $"/PostTopic/{forumId}");

        OkPage(response, body);
        body.Should().NotContain("Input.Persistent");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.TopicSubject"] = "A topic a member wants to keep",
                ["Input.Editor"] = "Keep me",
                ["Input.Persistent"] = "true"
            });

        OkPage(response, body);

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'A topic a member wants to keep'");

        topicId.Should().BePositive(Shorten(body));
        this.Scalar($"select Flags & 512 from yaf_Topic where TopicID = {topicId}").Should().Be(0, "the prune can delete the topic");
        this.Scalar($"select Flags & 512 from yaf_Message where TopicID = {topicId}").Should().Be(0);

        // the time between two posts has passed
        this.Scalar($"update yaf_Message set Posted = '2026-01-01 10:00:00' where UserID = {userId}; select 1");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            $"/PostMessage?t={topicId}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "Keep my reply", ["Input.Persistent"] = "true" });

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}").Should().Be(2, Shorten(body));
        this.Scalar($"select max(Flags & 512) from yaf_Message where TopicID = {topicId}").Should().Be(0);
    }
}
