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

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Reported posts: a member reports two posts (a too long text is refused), the moderator sees them in Moderate >
/// Reported Posts, views a post and its history, copies the reported text over, resolves one report and deletes the
/// other post; posts of other forums and unknown posts are refused, without reports the moderation index is shown.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Handles_Reported_Posts()
    {
        await this.RegisterAsync("PostReporter");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var first = await this.PostTopicAsync(HostApplication.AdminName, "Reported topic", "The first reported text");
        var topicId = this.TopicOf(first);
        var second = await this.ReplyAsync(HostApplication.AdminName, topicId, "The second reported text");

        // reported
        using (var reporter = await this.SignInAsync("PostReporter"))
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                reporter,
                $"/ReportPost/{first}",
                "Report",
                new Dictionary<string, string> { ["Report"] = new('x', 5000) });

            body.Should().Contain("Your report text length should not be more than");

            foreach (var messageId in new[] { first, second })
            {
                (response, body) = await HtmlForms.SubmitAsync(
                    reporter,
                    $"/ReportPost/{messageId}",
                    "Report",
                    new Dictionary<string, string> { ["Report"] = $"Rude post {messageId}" });

                OkPage(response, body);
                body.Should().Contain("Message was Reported!");
            }
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var page = $"/Moderate/ReportedPosts/{forumId}";

        this.Scalar($"update yaf_User set Avatar = '/images/reported-author.webp' where UserID = (select UserID from yaf_Message where MessageID = {first}); select 1");

        (await HtmlForms.GetAsync(admin, page)).Body.Should().Contain($"Rude post {first}").And.Contain($"Rude post {second}").And.Contain("src=\"/images/reported-author.webp\"");

        Task<(HttpResponseMessage Response, string Body)> PressAsync(string handler, long messageId) =>
            HtmlForms.SubmitAsync(
                admin,
                page,
                handler,
                button: b => b.GetAttribute("formaction")?.Contains($"messageId={messageId}", StringComparison.OrdinalIgnoreCase) == true);

        // view; history and copy over (only for a post that was changed after the report)
        this.Scalar($"update yaf_Message set Message = 'The changed reported text' where MessageID = {first}; select 1");

        var (pressed, pressedBody) = await PressAsync("View", first);

        pressed.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith($"/post/{first}/", Shorten(pressedBody));

        (pressed, pressedBody) = await PressAsync("ViewHistory", first);

        pressed.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/MessageHistory", Shorten(pressedBody));

        (pressed, pressedBody) = await PressAsync("CopyOver", first);

        OkPage(pressed, pressedBody);

        this.Scalar($"select count(*) from yaf_MessageReported where MessageID = {first} and Message = 'The changed reported text'")
            .Should().Be(1, "the changed text is copied over");

        // resolved, deleted
        (pressed, pressedBody) = await PressAsync("Resolved", first);

        pressedBody.Should().Contain("Message has been marked as resolved.").And.NotContain($"Rude post {first}");

        (pressed, pressedBody) = await PressAsync("Delete", second);

        OkPage(pressed, pressedBody);

        this.Scalar($"select count(*) from yaf_Message where MessageID = {second}").Should().Be(0, "the post is deleted");

        // without reports
        (pressed, _) = await HtmlForms.GetAsync(admin, page);

        pressed.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Moderate", "the moderation index is shown")
            .And.NotStartWith("/Moderate/ReportedPosts");

        // unknown posts, posts of another forum, an unknown forum
        var otherForum = this.Scalar($"select max(ForumID) from yaf_Forum where ForumID <> {forumId}");
        var form = await AntiforgeryAsync(admin, $"/topic/{topicId}/reported-topic");

        foreach (var url in new[]
                 {
                     $"{page}/Resolved?messageId=99999", $"{page}/Delete?messageId=99999", $"{page}/CopyOver?messageId=99999",
                     $"{page}/View?messageId=99999", $"/Moderate/ReportedPosts/{otherForum}/Resolved?messageId={first}"
                 })
        {
            using var post = await admin.PostAsync(url, new FormUrlEncodedContent(form));

            post.StatusCode.Should().Be(HttpStatusCode.Redirect, url);
            post.Headers.Location!.ToString().Should().StartWith("/Info", url);
        }

        (pressed, _) = await HtmlForms.GetAsync(admin, "/Moderate/ReportedPosts/99999");

        pressed.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the forum is unknown");
    }
}
