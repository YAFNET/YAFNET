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
/// A reply is checked before it is saved: an empty and a too long reply are refused, a reply of a new member with
/// more links than allowed is spam and handled like the host setting says (only logged, flagged as unapproved,
/// rejected, or the member is deleted).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Reply_Is_Checked_For_Size_And_Spam()
    {
        var topicMessage = await this.PostTopicAsync(HostApplication.AdminName, "A topic for spam", "Reply here");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {topicMessage}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");
        var replyPage = $"/PostMessage?t={topicId}&f={forumId}";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // an empty and a too long reply
        await this.RegisterAsync("Sizer");

        using (var sizer = await this.SignInAsync("Sizer"))
        {
            await this.ReplyAsync(sizer, replyPage, " ");

            this.Scalar("select count(*) from yaf_Message m join yaf_User u on u.UserID = m.UserID where u.Name = 'Sizer'")
                .Should().Be(0, "the empty reply is refused");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.MaxPostSize"] = "20" });

            try
            {
                await this.ReplyAsync(sizer, replyPage, "A reply that is longer than the limit");
            }
            finally
            {
                await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.MaxPostSize"] = "32767" });
            }

            this.Scalar("select count(*) from yaf_Message m join yaf_User u on u.UserID = m.UserID where u.Name = 'Sizer'")
                .Should().Be(0, "the too long reply is refused");
        }

        // a link is more than allowed: spam
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowedNumberOfUrls"] = "0" });

        try
        {
            foreach (var handling in new[] { 0, 1, 2, 3 })
            {
                var name = $"Spammer{handling}";

                await this.RegisterAsync(name);

                await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SpamMessageHandling"] = handling.ToString() });

                using var spammer = await this.SignInAsync(name);

                await this.ReplyAsync(spammer, replyPage, $"Buy now at https://spam{handling}.example.com/offer");

                var replies = $"select count(*) from yaf_Message where Message like '%spam{handling}.example.com%'";
                var unapproved = $"{replies} and Flags & 16 = 0";

                switch (handling)
                {
                    case 0:
                        this.Scalar(replies).Should().Be(1, "the spam is only logged");
                        this.Scalar(unapproved).Should().Be(0);
                        this.Scalar("select count(*) from yaf_EventLog where Type = 2003 and Description like '%Spammer0%'")
                            .Should().Be(1, "the spam is logged");
                        break;
                    case 1:
                        this.Scalar(unapproved).Should().Be(1, "the spam waits for the approval");
                        break;
                    case 2:
                        this.Scalar(replies).Should().Be(0, "the spam is rejected");
                        break;
                    case 3:
                        this.Scalar(replies).Should().Be(0, "the spam is not saved");
                        this.Scalar($"select count(*) from yaf_User where Name = '{name}'").Should().Be(0, "the spammer is deleted");
                        break;
                }
            }
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.AllowedNumberOfUrls"] = "10", ["Input.SpamMessageHandling"] = "0" });
        }
    }

    /// <summary>
    /// Sends a reply with the form of the reply page.
    /// </summary>
    private async Task ReplyAsync(HttpClient browser, string replyPage, string text)
    {
        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            replyPage,
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = text });

        OkPage(response, body);
    }
}
