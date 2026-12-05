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
/// The friend buttons of a post sent without the topic opened in the session (e.g. an expired session) go back to
/// the post, nothing is changed.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Friend_Buttons_Of_A_Post_Without_The_Topic_Go_Back_To_The_Post()
    {
        await this.RegisterAsync("FriendWithoutTopic");

        var memberId = this.UserId("FriendWithoutTopic");
        var message = this.Scalar("select min(MessageID) from yaf_Message");

        using var member = await this.SignInAsync("FriendWithoutTopic");

        foreach (var action in new[] { "AddFriend", "RemoveFriend" })
        {
            var form = await AntiforgeryAsync(member, "/");

            using var response = await member.PostAsync($"/Friends/{action}/{message}", new FormUrlEncodedContent(form));

            response.StatusCode.Should().Be(HttpStatusCode.Redirect, action);
            response.Headers.Location!.OriginalString.Should().Contain($"/post/{message}/", action);
        }

        this.Scalar($"select count(*) from yaf_Buddy where FromUserID = {memberId} or ToUserID = {memberId}")
            .Should().Be(0, "nothing is changed");
    }
}
