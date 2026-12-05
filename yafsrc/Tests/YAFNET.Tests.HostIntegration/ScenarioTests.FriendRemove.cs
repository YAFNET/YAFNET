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
/// My Friends: a friend is removed (the friendship ends for both members), a sent request is removed.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Removes_A_Friend_And_A_Request()
    {
        var removerId = await this.RegisterAsync("FriendRemover");
        var removedId = await this.RegisterAsync("FriendRemoved");
        var askedId = await this.RegisterAsync("FriendAsked");

        this.Scalar(
            $"""
             insert into yaf_Buddy (FromUserID, ToUserID, Approved, Requested) values ({removerId}, {removedId}, 1, '2026-12-01 10:00:00');
             insert into yaf_Buddy (FromUserID, ToUserID, Approved, Requested) values ({removedId}, {removerId}, 1, '2026-12-01 10:00:00');
             insert into yaf_Buddy (FromUserID, ToUserID, Approved, Requested) values ({removerId}, {askedId}, 0, '2026-12-01 10:00:00');
             select 1
             """);

        using var remover = await this.SignInAsync("FriendRemover");

        var (response, body) = await HtmlForms.SubmitAsync(
            remover,
            "/MyFriends",
            "Remove",
            button: b => b.GetAttribute("formaction")?.Contains($"userId={removedId}") == true);

        OkPage(response, body);
        body.Should().Contain("FriendRemoved has been removed from your Friend list.");

        // the friendship ends for both
        this.Scalar($"select count(*) from yaf_Buddy where FromUserID in ({removerId}, {removedId}) and ToUserID in ({removerId}, {removedId})")
            .Should().Be(0, "the friendship ends for both members");

        using (var removed = await this.SignInAsync("FriendRemoved"))
        {
            (response, body) = await HtmlForms.GetAsync(removed, "/MyFriends");

            OkPage(response, body);
            body.Should().NotContain("/friendremover", "the removed member doesn't list the friend anymore");
        }

        // the sent request is removed
        (response, body) = await HtmlForms.SubmitAsync(
            remover,
            "/MyFriends?mode=4",
            "RemoveRequest",
            button: b => b.GetAttribute("formaction")?.Contains($"userId={askedId}") == true);

        OkPage(response, body);
        body.Should().Contain("Friend request removed.");
        this.Scalar($"select count(*) from yaf_Buddy where FromUserID = {removerId} and ToUserID = {askedId}").Should().Be(0);
    }
}
