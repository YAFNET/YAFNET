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
/// Delete a post: the moderator sees the replies to the post; an own post older than the lock period of the board
/// is neither deleted nor restored by the author (the page and its buttons sent directly).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Delete_Message_Shows_The_Replies_And_Keeps_A_Locked_Post()
    {
        await this.RegisterAsync("LockedDeleter");

        var first = await this.PostTopicAsync("LockedDeleter", "Topic with an old post", "An old first post");
        var topicId = this.TopicOf(first);
        var reply = await this.ReplyAsync(HostApplication.AdminName, topicId, "A reply to the old post");
        var deleted = await this.ReplyAsync("LockedDeleter", topicId, "An old deleted reply");

        const string Flags = "select Flags & 8 from yaf_Message where MessageID = ";

        this.Scalar(
            $"""
             update yaf_Message set ReplyTo = {first} where MessageID = {reply};
             update yaf_Message set Posted = '2020-01-01 10:00:00' where MessageID in ({first}, {deleted});
             update yaf_Message set Flags = Flags | 8 where MessageID = {deleted};
             select 1
             """);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, $"/DeleteMessage/{first}");

        OkPage(response, body);

        body.Should().Contain("id=\"LinkedPosts\"").And.Contain("1 replies to this post", "the moderator sees the replies");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LockPosts"] = "1" });

        try
        {
            using var member = await this.SignInAsync("LockedDeleter");

            (response, _) = await HtmlForms.GetAsync(member, $"/DeleteMessage/{first}");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the old post is locked");

            // the buttons sent directly
            foreach (var (messageId, handler) in new[] { (first, "Delete"), (deleted, "Restore") })
            {
                var form = await AntiforgeryAsync(member, "/");

                form["ReasonEditor"] = "too late";

                using var pressed = await member.PostAsync($"/DeleteMessage/{messageId}/{handler}", new FormUrlEncodedContent(form));

                pressed.StatusCode.Should().Be(HttpStatusCode.Redirect, handler);
                pressed.Headers.Location!.OriginalString.Should().StartWith("/Info", $"{handler}: the old post is locked");
            }

            this.Scalar($"{Flags}{first}").Should().Be(0, "the post is not deleted");
            this.Scalar($"{Flags}{deleted}").Should().Be(8, "the post is not restored");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LockPosts"] = "0" });
        }
    }
}
