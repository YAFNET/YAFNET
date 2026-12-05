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
/// The history of a post: the compare without two versions, the buttons back to the post and to the reported posts,
/// the restore by a member, without a version or with an unknown version, a missing post and a guest.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Message_History_Checks()
    {
        await this.RegisterAsync("HistoryAuthor");

        var messageId = await this.PostTopicAsync("HistoryAuthor", "A topic with a history", "The first text");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var author = await this.SignInAsync("HistoryAuthor");

        var (response, body) = await HtmlForms.SubmitAsync(
            author,
            $"/EditMessage/{messageId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "The second text", ["Input.ReasonEditor"] = "changed" });

        OkPage(response, body);

        var page = $"/MessageHistory?m={messageId}";

        // nothing or one version selected
        (response, body) = await HtmlForms.SubmitAsync(author, page, "ShowDiff");

        OkPage(response, body);
        body.Should().Contain("Nothing selected");

        (response, body) = await HtmlForms.SubmitAsync(author, page, "ShowDiff", new Dictionary<string, string> { ["RevisionsList[0].Selected"] = "true" });

        OkPage(response, body);
        body.Should().Contain("Please select one old and one new Message");

        // back to the post
        (response, body) = await HtmlForms.SubmitAsync(author, page, "Return");

        OkPage(response, body);
        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf($"/post/{messageId}", "the button opens the post");

        // posts the url encoded form of the page to a handler (the restore buttons are only shown to moderators)
        async Task<string> PostAsync(HttpClient browser, string handler, string query)
        {
            var values = await AntiforgeryAsync(browser, page);

            using var posted = await browser.PostAsync($"/MessageHistory/{handler}?m={messageId}{query}", new FormUrlEncodedContent(values));

            return posted.Headers.Location?.OriginalString ?? posted.StatusCode.ToString();
        }

        (await PostAsync(author, "ReturnForum", $"&f={forumId}")).Should().StartWithEquivalentOf($"/Moderate/ReportedPosts/{forumId}", "the button opens the reported posts");

        var edited = this.Value($"select Edited from yaf_MessageHistory where MessageID = {messageId}");

        (await PostAsync(author, "Restore", "&edited=2000-01-01 00:00:00.000")).Should().Contain("/Info", "only moderators restore a version");

        this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("The second text");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        (await PostAsync(admin, "Restore", string.Empty)).Should().Contain("/Info", "the version is missing");
        (await PostAsync(admin, "Restore", "&edited=2000-01-01 00:00:00.000")).Should().Contain("/Info", "there is no such version");

        this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("The second text", $"nothing is restored ({edited})");

        // a post that does not exist
        (response, _) = await HtmlForms.GetAsync(author, "/MessageHistory?m=987654");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the post does not exist");

        // a guest can't see the history
        using var guest = this.Host.CreateBrowser();

        (response, _) = await HtmlForms.GetAsync(guest, page);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWithEquivalentOf("/MessageHistory", "a guest is denied");

        (await PostAsync(guest, "ShowDiff", string.Empty)).Should().Contain("/Account/Login", "a guest can't compare the versions");

        // a post without an older version is listed as the current version
        var unedited = await this.PostTopicAsync(HostApplication.AdminName, "A topic without a history", "The only text");

        (response, body) = await HtmlForms.GetAsync(author, $"/MessageHistory?m={unedited}");

        OkPage(response, body);
        body.Should().Contain("Current message");
    }
}
