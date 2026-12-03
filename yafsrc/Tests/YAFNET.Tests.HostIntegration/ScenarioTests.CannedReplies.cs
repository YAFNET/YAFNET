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
/// The canned replies of the moderators: managed on their page, offered on the reply page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderators_Use_Canned_Replies()
    {
        await this.RegisterAsync("CannedMember");

        const string Page = "/Moderate/CannedReplies";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Save",
            new Dictionary<string, string> { ["Title"] = "Off topic", ["Text"] = "Please stay [b]on topic[/b]." },
            form: "#NewCannedReply");

        OkPage(response, body);
        this.Scalar("select count(*) from yaf_CannedReply where Title = 'Off topic'").Should().Be(1, Shorten(body));

        var id = this.Scalar("select CannedReplyID from yaf_CannedReply where Title = 'Off topic'");

        // the reply is changed in its own form
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Save",
            new Dictionary<string, string> { ["Title"] = "Off topic", ["Text"] = "Please stay on topic, thanks." },
            button: b => b.GetAttribute("formaction")?.Contains($"Save?id={id}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);
        this.Scalar("select count(*) from yaf_CannedReply where Text = 'Please stay on topic, thanks.'").Should().Be(1);

        // the reply page offers it to the admin, not to a member
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var topicId = this.Scalar($"select min(TopicID) from yaf_Topic where ForumID = {forumId} and TopicMovedID is null");

        var (_, reply) = await HtmlForms.GetAsync(admin, $"/PostMessage?t={topicId}&f={forumId}");

        reply.Should().Contain("data-canned-reply=\"Please stay on topic, thanks.\"");

        using (var member = await this.SignInAsync("CannedMember"))
        {
            var (_, memberReply) = await HtmlForms.GetAsync(member, $"/PostMessage?t={topicId}&f={forumId}");

            memberReply.Should().NotContain("data-canned-reply");

            using var denied = await member.GetAsync(Page);

            denied.Headers.Location?.OriginalString.Should().Contain("/Info/");
        }

        // delete
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"id={id}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);
        this.Scalar("select count(*) from yaf_CannedReply").Should().Be(0);
    }
}
