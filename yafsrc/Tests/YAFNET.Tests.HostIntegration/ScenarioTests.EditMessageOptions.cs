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
/// The edit of an own post: the tags and the end of the priority of the topic and a post saved as html are shown in
/// the editor, a too long text is refused, the topic is watched with the option; a spam word of a member with few
/// posts is logged (the post is saved) or the member is deleted, as the spam handling of the host settings says.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Edit_Of_An_Own_Post_Shows_The_Topic_And_Handles_Spam()
    {
        const string Spam = "Visit sportschoenenoutletonlinenl today";
        const string Detected = "select count(*) from yaf_EventLog where Description like '%Spam Check detected possible SPAM%'";

        await this.RegisterAsync("PostEditor");
        await this.RegisterAsync("EditSpammer");

        var topicId = await this.PostTopicAsync("PostEditor", "Topic with options", "The first text");
        var messageId = this.Scalar($"select min(MessageID) from yaf_Message where TopicID = {topicId}");
        var userId = this.UserId("PostEditor");
        var page = $"/EditMessage/{messageId}";

        // a tag, the end of the priority, the text as html
        this.Scalar(
            $"""
             insert into yaf_Tag (BoardID, TagName) values (1, 'editedtag');
             insert into yaf_TopicTag (TagID, TopicID) select TagID, {topicId} from yaf_Tag where TagName = 'editedtag';
             update yaf_Topic set Priority = 1, PriorityEnd = '2099-01-01 12:00:00' where TopicID = {topicId};
             update yaf_Message set Message = '<strong>Bold html</strong>', Flags = Flags | 1 where MessageID = {messageId};
             select 1
             """);

        using var editor = await this.SignInAsync("PostEditor");

        var (response, body) = await HtmlForms.GetAsync(editor, page);

        OkPage(response, body);

        body.Should().Contain("editedtag", "the tags of the topic are shown");
        body.Should().Contain("[b]Bold html[/b]", "the html is shown as bb code");

        this.Scalar($"update yaf_Message set Message = 'The first text', Flags = Flags & ~1 where MessageID = {messageId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<string> SaveAsync(HttpClient browser, string editPage, Dictionary<string, string> values)
        {
            var (saved, savedBody) = await HtmlForms.SubmitAsync(browser, editPage, "PostReply", values);

            OkPage(saved, savedBody);

            return savedBody;
        }

        // too long
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.MaxPostSize"] = "20" });

        try
        {
            (await SaveAsync(editor, page, new Dictionary<string, string> { ["Input.Editor"] = "A text that is longer than twenty characters" }))
                .Should().Contain("You have exceeded the maximum number of characters.");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.MaxPostSize"] = short.MaxValue.ToString() });
        }

        // watched
        await SaveAsync(editor, page, new Dictionary<string, string> { ["Input.Editor"] = "The edited text", ["Input.TopicWatch"] = "true" });

        this.Scalar($"select count(*) from yaf_WatchTopic where TopicID = {topicId} and UserID = {userId}").Should().Be(1, "the topic is watched");

        // a spam word: logged and saved, the member is deleted
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SpamMessageHandling"] = "0" });

        var before = this.Scalar(Detected);

        await SaveAsync(editor, page, new Dictionary<string, string> { ["Input.Editor"] = Spam });

        this.Scalar(Detected).Should().Be(before + 1, "the spam is logged");
        this.Value($"select Message from yaf_Message where MessageID = {messageId}").ToString().Should().Contain("sportschoenen", "the post is saved");

        var spammerTopic = await this.PostTopicAsync("EditSpammer", "Topic of a spammer", "Nothing yet");
        var spammerMessage = this.Scalar($"select min(MessageID) from yaf_Message where TopicID = {spammerTopic}");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SpamMessageHandling"] = "3" });

        try
        {
            using var spammer = await this.SignInAsync("EditSpammer");

            await SaveAsync(spammer, $"/EditMessage/{spammerMessage}", new Dictionary<string, string> { ["Input.Editor"] = Spam });

            this.Scalar("select count(*) from yaf_User where Name = 'EditSpammer'").Should().Be(0, "the spammer is deleted");
            this.Scalar($"{Detected} and Description like '%user was deleted and banned%'").Should().BeGreaterThan(0);
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SpamMessageHandling"] = "0" });
        }
    }
}
