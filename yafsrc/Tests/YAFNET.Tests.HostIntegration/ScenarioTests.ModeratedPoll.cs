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
/// A moderated member who adds a poll to a new topic goes to the poll editor, the topic waits for the approval
/// (without a poll the moderated post goes to the info page).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderated_Topic_With_A_Poll_Goes_To_The_Poll_Editor()
    {
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var userId = await this.RegisterAsync("PollModerated");

        // the members get the poll access, the access of the member is built again on the next page
        this.Scalar(
            $"""
             update yaf_AccessMask set Flags = Flags | 16 where Name = 'Member Access';
             update yaf_User set Flags = Flags | 128 where UserID = {userId};
             delete from yaf_ActiveAccess where UserID = {userId};
             select 1
             """);

        try
        {
            using var member = await this.SignInAsync("PollModerated");

            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = "A moderated poll", ["Input.Editor"] = "Vote later", ["Input.AddPoll"] = "true"
                });

            OkPage(response, body);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/PollEdit", $"the poll is added to the waiting topic: {Shorten(body)}");
            this.Scalar("select count(*) from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = 'A moderated poll' and (m.Flags & 16) = 0")
                .Should().Be(1, "the topic waits for the approval");
        }
        finally
        {
            this.Scalar(
                $"""
                 update yaf_AccessMask set Flags = Flags & ~16 where Name = 'Member Access';
                 delete from yaf_ActiveAccess where UserID = {userId};
                 select 1
                 """);
        }
    }
}
