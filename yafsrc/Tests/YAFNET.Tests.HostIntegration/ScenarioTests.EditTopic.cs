/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using System.Collections.Generic;
using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The edit topic dialog: the topic starter and a moderator open it on the topic page and save the title and the options,
/// another member does not see the button and can't open the dialog.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Is_Edited_In_The_Dialog()
    {
        await this.RegisterAsync("TitleStarter");
        await this.RegisterAsync("TitleReader");

        var topicId = this.TopicOf(await this.PostTopicAsync("TitleStarter", "Tpyo in the title", "The text stays"));
        var page = $"/topic/{topicId}/tpyo-in-the-title";
        var dialog = $"{page}?handler=EditTopic";
        var api = $"/api/PostsModal/EditTopic?t={topicId}";

        // another member
        using (var reader = await this.SignInAsync("TitleReader"))
        {
            var (response, body) = await HtmlForms.GetAsync(reader, page);

            OkPage(response, body);
            body.Should().NotContain("id=\"EditTopic\"");

            using var refused = await reader.GetAsync(dialog);

            refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            using var refusedSave = await PostJsonAsync(reader, body, api, new { Subject = "Hijacked" });

            (await refusedSave.Content.ReadAsStringAsync()).Should().Contain("messageType");
        }

        // the starter: no fields for moderators
        using (var starter = await this.SignInAsync("TitleStarter"))
        {
            var (response, body) = await HtmlForms.GetAsync(starter, page);

            OkPage(response, body);
            body.Should().Contain("id=\"EditTopic\"");

            var form = await starter.GetStringAsync(dialog);

            form.Should().Contain("Tpyo in the title").And.Contain("id=\"EditTopicTags\"").And.Contain("name=\"AddEvent\"")
                .And.NotContain("name=\"Persistent\"").And.NotContain("name=\"Priority\"");

            using var saved = await PostJsonAsync(
                                  starter,
                                  body,
                                  api,
                                  new { Subject = "Typo in the title", Description = "Fixed", TagsValue = "typo,fixed" });

            saved.IsSuccessStatusCode.Should().BeTrue();
        }

        this.Value($"select Topic from yaf_Topic where TopicID = {topicId}").Should().Be("Typo in the title");
        this.Value($"select Description from yaf_Topic where TopicID = {topicId}").Should().Be("Fixed");
        this.Scalar($"select count(*) from yaf_TopicTag where TopicID = {topicId}").Should().Be(2);
        this.Scalar($"select count(*) from yaf_ModerationAction where TopicID = {topicId}").Should().Be(0);

        // the admin: the values as the browser sends them (texts)
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (adminResponse, adminBody) = await HtmlForms.GetAsync(admin, page);

        OkPage(adminResponse, adminBody);

        (await admin.GetStringAsync(dialog)).Should().Contain("name=\"Persistent\"").And.Contain("name=\"Priority\"")
            .And.MatchRegex("value=\"(typo,fixed|fixed,typo)\"", "the tags are shown");

        using (var saved = await PostJsonAsync(
                   admin,
                   adminBody,
                   api,
                   new Dictionary<string, object>
                   {
                       ["Subject"] = "Typo in the title",
                       ["Priority"] = "1",
                       ["PriorityEnd"] = "2099-01-01T12:00",
                       ["Persistent"] = true,
                       ["AddEvent"] = true,
                       ["AllDay"] = true,
                       ["Start"] = "2099-02-03"
                   }))
        {
            saved.IsSuccessStatusCode.Should().BeTrue();
        }

        this.Scalar($"select Priority from yaf_Topic where TopicID = {topicId}").Should().Be(1);
        this.Scalar($"select count(*) from yaf_Topic where TopicID = {topicId} and PriorityEnd is not null and (Flags & 512) = 512").Should().Be(1);
        this.Scalar($"select count(*) from yaf_TopicTag where TopicID = {topicId}").Should().Be(0, "the tags were removed");
        this.Scalar($"select count(*) from yaf_TopicEvent where TopicID = {topicId}").Should().Be(1);
        this.Scalar($"select count(*) from yaf_ModerationAction where TopicID = {topicId} and Action = 14").Should().Be(1);
    }

    /// <summary>
    /// The persistent option of the edit page: the first post changes the topic (the prune checks it), a reply does not.
    /// </summary>
    [Test]
    public async Task Persistent_Option_Of_The_First_Post_Changes_The_Topic()
    {
        var messageId = await this.PostTopicAsync(HostApplication.AdminName, "A topic to keep", "The first text");
        var topicId = this.TopicOf(messageId);
        var reply = await this.ReplyAsync(HostApplication.AdminName, topicId, "A reply");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<long> SaveAsync(long message, string persistent)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                                       admin,
                                       $"/EditMessage/{message}",
                                       "PostReply",
                                       new Dictionary<string, string> { ["Input.Editor"] = "Edited", ["Input.Persistent"] = persistent });

            OkPage(response, body);

            return this.Scalar($"select Flags & 512 from yaf_Topic where TopicID = {topicId}");
        }

        // the topic of an admin is persistent by default
        (await SaveAsync(reply, "false")).Should().Be(512, "a reply does not change the topic");
        (await SaveAsync(messageId, "false")).Should().Be(0);
        (await SaveAsync(reply, "true")).Should().Be(0, "a reply does not change the topic");
        (await SaveAsync(messageId, "true")).Should().Be(512);

        // the option is changed in the dialog only: the edit page shows the one of the topic
        this.Scalar($"update yaf_Topic set Flags = Flags & ~512 where TopicID = {topicId}; select 1");

        var (_, page) = await HtmlForms.GetAsync(admin, $"/EditMessage/{messageId}");

        page.Should().NotMatchRegex("<input[^>]*checked[^>]*name=\"Input.Persistent\"");

    }
}
