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

using System.Collections.Generic;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A moderator warns the author of a post, the warning points suspend the author.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Warns_The_Author_And_The_Points_Suspend_The_Author()
    {
        await this.RegisterAsync("WarnedAuthor");

        var messageId = await this.PostTopicAsync("WarnedAuthor", "A rude topic", "A rude text");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
        var userId = this.Scalar("select UserID from yaf_User where Name = 'WarnedAuthor'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the menu of the post offers the page
        var (response, body) = await HtmlForms.GetAsync(admin, $"/topic/{topicId}/rude");

        OkPage(response, body);
        body.Should().Contain($"/WarnUser/{messageId}");

        (response, body) = await HtmlForms.GetAsync(admin, $"/WarnUser/{messageId}");

        OkPage(response, body);
        body.Should().Contain("The member has no warnings.");

        // a warning below the limit (10 points by default)
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/WarnUser/{messageId}",
            "Warn",
            new Dictionary<string, string> { ["Input.Reason"] = "Be polite", ["Input.Points"] = "4" });

        OkPage(response, body);
        body.Should().Contain("The member was warned.").And.Contain("Warning for this post: Be polite (4 points)");

        this.Scalar($"select count(*) from yaf_PrivateMessage where ToUserID = {userId}").Should().Be(1, "the member gets a private message");
        this.Scalar($"select count(*) from yaf_User where UserID = {userId} and Suspended is null").Should().Be(1);

        // the author sees the warning of the post
        using (var author = await this.SignInAsync("WarnedAuthor"))
        {
            (response, body) = await HtmlForms.GetAsync(author, $"/topic/{topicId}/rude");

            OkPage(response, body);
            body.Should().Contain("You received a warning for this post: Be polite").And.NotContain($"/WarnUser/{messageId}");
        }

        // the warning that reaches the limit suspends the author
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/WarnUser/{messageId}",
            "Warn",
            new Dictionary<string, string> { ["Input.Reason"] = "Again", ["Input.Points"] = "6", ["Input.SendMessage"] = "false" });

        OkPage(response, body);
        body.Should().Contain("reached 10 warning points");

        this.Scalar($"select count(*) from yaf_User where UserID = {userId} and Suspended is not null").Should().Be(1);
        this.Scalar($"select count(*) from yaf_PrivateMessage where ToUserID = {userId}").Should().Be(1, "no message this time");
        this.Scalar($"select count(*) from yaf_UserWarning where UserID = {userId}").Should().Be(2);
    }

    [Test]
    public async Task Members_Cannot_Warn_And_Moderators_Cannot_Warn_Themselves()
    {
        await this.RegisterAsync("WarnMember");
        await this.RegisterAsync("WarnOther");

        var messageId = await this.PostTopicAsync("WarnOther", "A topic to warn", "The text");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using (var browser = await this.SignInAsync("WarnMember"))
        {
            using var response = await browser.GetAsync($"/WarnUser/{messageId}");

            response.Headers.Location?.OriginalString.Should().Contain("/Info/");

            var (_, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/warn");

            body.Should().NotContain("/WarnUser/");
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var ownId = await this.PostTopicAsync(HostApplication.AdminName, "A topic of the admin", "The text");

        using var own = await admin.GetAsync($"/WarnUser/{ownId}");

        own.Headers.Location?.OriginalString.Should().Contain("/Info/");
    }
}
