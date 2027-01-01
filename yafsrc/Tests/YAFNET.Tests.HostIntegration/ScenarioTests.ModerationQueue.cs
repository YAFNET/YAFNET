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

using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The moderation queue: the selected posts are approved or deleted at once, the author info is shown.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Approves_And_Deletes_Selected_Posts()
    {
        await this.RegisterAsync("Queued1");
        await this.RegisterAsync("Queued2");
        await this.RegisterAsync("Queued3");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{firstForum}",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "Queue forum",
                ["Input.Description"] = "Every post waits",
                ["Input.Moderated"] = "true",
                ["Input.ModerateAllPosts"] = "true"
            });

        OkPage(response, body);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Queue forum'");

        var first = await this.PostTopicInForumAsync("Queued1", forumId, "Queued one");
        var second = await this.PostTopicInForumAsync("Queued2", forumId, "Queued two");
        var third = await this.PostTopicInForumAsync("Queued3", forumId, "Queued three");

        const string Approved = "select Flags & 16 from yaf_Message where MessageID = ";

        this.Scalar(
            $"""
             update yaf_Message set IP = '192.0.2.7', Message = 'A [b]bold[/b] <i>word</i>' where MessageID = {first};
             insert into yaf_UserNote (UserID, AuthorID, Note, Created) values ({this.UserId("Queued1")}, {this.UserId(HostApplication.AdminName)}, 'Seen before', '2026-12-01 10:00:00Z');
             select 1
             """);

        // the queue shows the author info (the admin sees the IP) and a box for every post
        var page = $"/Moderate/UnapprovedPosts/{forumId}";
        var (queue, queueBody) = await HtmlForms.GetAsync(admin, page);

        OkPage(queue, queueBody);
        queueBody.Should().Contain("moderate-author-info").And.Contain("joined ").And.Contain("id=\"BulkBar\"")
            .And.Contain("192.0.2.7").And.Contain("1 note(s)");
        queueBody.Should().Contain($"name=\"selected\" value=\"{first}\"");
        queueBody.Should().Contain("<strong>bold</strong>", "the text is formatted").And.NotContain("&lt;strong&gt;").And.NotContain("<i>word</i>");

        // approve two at once
        (response, body) = await SubmitSelectedAsync(admin, page, "ApproveSelected", first, second);

        OkPage(response, body);
        body.Should().Contain("2 post(s) approved.");
        this.Scalar($"{Approved}{first}").Should().Be(16);
        this.Scalar($"{Approved}{second}").Should().Be(16);
        this.Scalar($"{Approved}{third}").Should().Be(0);

        // nothing selected
        foreach (var handler in new[] { "ApproveSelected", "DeleteSelected" })
        {
            (response, body) = await SubmitSelectedAsync(admin, page, handler);

            OkPage(response, body);
            body.Should().Contain("You need to select at least one post.", handler);
        }

        // an approved post is not deleted by the bulk delete (only posts of the queue)
        (response, _) = await SubmitSelectedAsync(admin, page, "DeleteSelected", third, first);

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_Message where MessageID = {third} and (Flags & 8) = 0").Should().Be(0);
        this.Scalar($"select count(*) from yaf_Message where MessageID = {first} and (Flags & 8) = 0").Should().Be(1);

        // an unknown post, an approved post again (not counted twice)
        var numPosts = this.Scalar("select NumPosts from yaf_User where Name = 'Queued1'");

        foreach (var (handler, expected) in new[] { ("Approve?messageId=999999", "Info"), ("Delete?messageId=999999", "Info"), ($"Approve?messageId={first}", "UnapprovedPosts"), ($"Delete?messageId={first}", "UnapprovedPosts") })
        {
            var form = await AntiforgeryAsync(admin, page);

            using var content = new FormUrlEncodedContent(form);
            using var single = await admin.PostAsync($"{page}/{handler}", content);

            single.StatusCode.Should().Be(HttpStatusCode.Found, handler);
            single.Headers.Location!.OriginalString.Should().Contain(expected, handler);
        }

        this.Scalar("select NumPosts from yaf_User where Name = 'Queued1'").Should().Be(numPosts, "the approved post is not counted again");
        this.Scalar($"select count(*) from yaf_Message where MessageID = {first} and (Flags & 8) = 0").Should().Be(1, "the approved post is not deleted");
    }

    /// <summary>
    /// Sends the form of the moderation queue with the selected posts checked.
    /// </summary>
    private static async Task<(HttpResponseMessage Response, string Body)> SubmitSelectedAsync(
        HttpClient browser,
        string page,
        string handler,
        params long[] ids)
    {
        var (_, html) = await HtmlForms.GetAsync(browser, page);

        var document = await new HtmlParser().ParseDocumentAsync(html);

        var (form, button) = document.Forms.OfType<IHtmlFormElement>()
            .SelectMany(f => HtmlForms.SubmitButtons(f).Select(b => (Form: f, Button: b)))
            .First(c => c.Button?.GetAttribute("formaction")?.Contains(handler, StringComparison.OrdinalIgnoreCase) == true);

        using var content = HtmlForms.Content(form, button);

        foreach (var id in ids)
        {
            content.Add(new StringContent(id.ToString()), "selected");
        }

        var response = await browser.PostAsync(HtmlForms.Action(form, button, page), content);

        for (var i = 0; i < 5 && (int)response.StatusCode is >= 300 and < 400; i++)
        {
            response = await browser.GetAsync(new Uri(response.RequestMessage!.RequestUri!, response.Headers.Location));
        }

        return (response, await response.Content.ReadAsStringAsync());
    }
}
