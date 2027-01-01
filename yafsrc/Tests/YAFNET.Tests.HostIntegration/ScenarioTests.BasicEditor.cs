/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The BB code editor when the WYSIWYG editor is turned off (Host Settings): its toolbars on the post pages.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Posts_With_The_BB_Code_Editor()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        // the album button of the toolbar lists the albums of the user
        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.EnableWysiwygEditor"] = "false", ["Input.EnableAlbum"] = "true" });

        this.Scalar(
            $"insert into yaf_UserAlbum (UserID, Title, Updated) values ({adminId}, 'Editor album', '2026-12-05 10:00:00Z'); select 1");

        try
        {
            var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

            var (_, newTopic) = await HtmlForms.GetAsync(admin, $"/PostTopic/{forumId}");

            ShouldShowTheBBCodeEditor(newTopic);

            newTopic.Should().Contain("AlbumsListMenu", "the user has an album").And
                .MatchRegex("title=\"Font Name\"[^>]*>(?:(?!dropdown-menu).)*</button><div class=\"dropdown-menu\">", "the menu is not inside of its button");

            var messageId = await this.PostTopicAsync(
                HostApplication.AdminName,
                "Written with the BB code editor",
                "[b]bold[/b] and [i]italic[/i]");

            var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/PostMessage?t={topicId}&f={forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "A reply with [u]the BB code editor[/u]" });

            OkPage(response, body);

            this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}").Should().Be(2, Shorten(body));

            var (_, edit) = await HtmlForms.GetAsync(admin, $"/EditMessage/{messageId}");

            ShouldShowTheBBCodeEditor(edit);

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/EditMessage/{messageId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "[s]changed[/s]", ["Input.ReasonEditor"] = "typo" });

            OkPage(response, body);

            this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("[s]changed[/s]", Shorten(body));
        }
        finally
        {
            this.Scalar($"delete from yaf_UserAlbum where UserID = {adminId} and Title = 'Editor album'; select 1");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableWysiwygEditor"] = "true" });
        }
    }

    private static void ShouldShowTheBBCodeEditor(string body)
    {
        body.Should().Contain("BBCodeEditor", "the BB code editor is shown instead of the WYSIWYG editor");
        body.Should().Contain("fa fa-bold", "the toolbar has the format buttons");
        body.Should().NotContain("sceditor-container", "the WYSIWYG editor is off");
    }
}
