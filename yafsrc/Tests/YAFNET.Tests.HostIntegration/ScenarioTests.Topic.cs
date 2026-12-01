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

 * http://www.apache.org/licenses/LICENSE-2.0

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
/// The buttons of a topic on the topic page and on the page of a single post (its buttons send the topic page):
/// reply, previous / next topic, watch, e-mail, lock and unlock.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("topic")]
    [TestCase("post")]
    public async Task Member_And_Admin_Use_The_Topic_Buttons(string pageKind)
    {
        var poster = $"Buttons{pageKind}";

        await this.RegisterAsync(poster);

        var messageId = await this.PostTopicAsync(poster, $"Topic with buttons {pageKind}", "Press the buttons");
        var topicId = this.TopicOf(messageId);
        var userId = this.UserId(poster);

        var page = pageKind == "topic" ? $"/topic/{topicId}/buttons" : $"/post/{messageId}/buttons";

        using var member = await this.SignInAsync(poster);

        foreach (var handler in new[] { "ReplyLink", "PrevTopic", "NextTopic", "EmailTopic" })
        {
            var (response, body) = await HtmlForms.SubmitAsync(member, page, handler);

            OkPage(response, body);
        }

        // watch the topic and stop watching it
        var watched = $"select count(*) from yaf_WatchTopic where TopicID = {topicId} and UserID = {userId}";

        var (track, trackBody) = await HtmlForms.SubmitAsync(member, page, "TrackTopic");

        OkPage(track, trackBody);

        this.Scalar(watched).Should().Be(1, $"the topic is watched: {Shorten(trackBody)}");

        var (untrack, untrackBody) = await HtmlForms.SubmitAsync(member, page, "UnTrackTopic");

        OkPage(untrack, untrackBody);

        this.Scalar(watched).Should().Be(0, $"the topic is not watched any more: {Shorten(untrackBody)}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (locked, lockedBody) = await HtmlForms.SubmitAsync(admin, page, "LockTopic");

        OkPage(locked, lockedBody);

        this.Scalar($"select Flags & 1 from yaf_Topic where TopicID = {topicId}").Should().Be(1, Shorten(lockedBody));

        // a member can not reply to a locked topic
        var (lockedPage, lockedPageBody) = await HtmlForms.GetAsync(member, page);

        OkPage(lockedPage, lockedPageBody);

        lockedPageBody.Should().NotContain("/ReplyLink", "the topic is locked");

        var (unlocked, unlockedBody) = await HtmlForms.SubmitAsync(admin, page, "UnlockTopic");

        OkPage(unlocked, unlockedBody);

        this.Scalar($"select Flags & 1 from yaf_Topic where TopicID = {topicId}").Should().Be(0, Shorten(unlockedBody));
    }
}
