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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Sub forums and the buttons of the topics page, categories and the sort buttons of Admin > Forums, and a user
/// registered by the admin.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Uses_The_Topics_Page_Of_A_Forum_With_A_Sub_Forum()
    {
        await this.RegisterAsync("Browser");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        // a sub forum (a copy of the forum, with its access)
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{forumId}",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "A sub forum", ["Input.Description"] = "Below the first forum", ["Input.ParentID"] = forumId.ToString()
            });

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Forum where Name = 'A sub forum' and ParentID = {forumId}").Should().Be(1, Shorten(body));

        // a topic, so the lists of the page have a row
        await this.PostTopicAsync("Browser", "A topic of the topics page", "Something to list");

        using var member = await this.SignInAsync("Browser");

        var topics = $"/forum/{forumId}/test-forum";

        var (page, pageBody) = await HtmlForms.GetAsync(member, topics);

        OkPage(page, pageBody);

        pageBody.Should().Contain("A sub forum", "the sub forums are listed above the topics");

        topics = page.RequestMessage!.RequestUri!.AbsolutePath;

        foreach (var (handler, values) in new (string, Dictionary<string, string>)[]
                 {
                     ("WatchForum", null), ("MarkRead", null), ("ToggleCollapse", null),
                     ("PageSize", new Dictionary<string, string> { ["Size"] = "10" }),
                     ("ShowList", new Dictionary<string, string> { ["ShowTopicListSelected"] = "1" }),
                     ("ForumSearch", new Dictionary<string, string> { ["forumSearch"] = "topic" })
                 })
        {
            (response, body) = await HtmlForms.SubmitAsync(member, topics, handler, values);

            OkPage(response, body);
        }

        this.Scalar($"select count(*) from yaf_WatchForum where ForumID = {forumId} and UserID = {this.UserId("Browser")}")
            .Should().Be(1, "the forum is watched");

        // the requests of the script of the page (topics.ts): more topics and the live update
        var (_, listPage) = await HtmlForms.GetAsync(member, topics);

        var document = await new HtmlParser().ParseDocumentAsync(listPage);
        var container = document.QuerySelector("[data-load-more-url]");

        container.Should().NotBeNull("the topics page loads more topics with its script");

        // like the script: the parameters with ? or & (the address can have a query)
        static string WithQuery(string url, string query) => $"{url}{(url.Contains('?') ? '&' : '?')}{query}";

        foreach (var script in new[]
                 {
                     WithQuery(WebUtility.HtmlDecode(container!.GetAttribute("data-load-more-url")), "pageIndex=1&show=0&size=5"),
                     WithQuery(WebUtility.HtmlDecode(container.GetAttribute("data-live-url")), "show=0&size=5")
                 })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, script);

            request.Headers.Add("X-Requested-With", "XMLHttpRequest");

            using var scriptResponse = await member.SendAsync(request);

            scriptResponse.StatusCode.Should().Be(HttpStatusCode.OK, $"{script}: {await scriptResponse.Content.ReadAsStringAsync()}");
        }
    }

    [Test]
    public async Task Admin_Manages_Categories_And_Registers_A_User()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditCategory",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "An empty category", ["Input.SortOrder"] = "9" });

        OkPage(response, body);

        var categoryId = this.Scalar("select CategoryID from yaf_Category where Name = 'An empty category'");

        categoryId.Should().BeGreaterThan(0, Shorten(body));

        foreach (var handler in new[]
                 {
                     "SortCategoriesAscending", "SortCategoriesDescending", "SortForumsAscending", "SortForumsDescending"
                 })
        {
            (response, body) = await HtmlForms.SubmitAsync(admin, "/Admin/Forums", handler);

            OkPage(response, body);
        }

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Forums",
            "DeleteCategory",
            button: b => b.GetAttribute("formaction")?.Contains($"id={categoryId}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Category where CategoryID = {categoryId}").Should().Be(0, $"the empty category is deleted: {Shorten(body)}");

        // a user registered by the admin
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/RegisterUser",
            "ForumRegister",
            new Dictionary<string, string>
            {
                ["Input.UserName"] = "Invited",
                ["Input.Email"] = "invited@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.Password2"] = HostApplication.Password,
                ["Input.Approve"] = "true"
            });

        OkPage(response, body);

        this.Scalar("select Flags & 2 from yaf_User where Name = 'Invited'").Should().Be(2, $"the user is registered and approved: {Shorten(body)}");
    }
}
