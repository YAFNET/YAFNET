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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The page of a forum: a forum without access (guest, member, the handlers), a forum that links to another website,
/// an old name in the address, the search in the forum and watching the forum (guest, watch and stop watching).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Forum_Page_Checks()
    {
        await this.RegisterAsync("ForumPageReader");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");
        var noAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'No Access'").ToString();
        var closedGroups = new[]
            {
                this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Guests'").ToString(),
                this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Registered Users'").ToString()
            };

        async Task<long> CreateAsync(string name, Dictionary<string, string> values, bool closed = false)
        {
            values["Input.Name"] = name;
            values["Input.Description"] = $"The {name}";

            if (closed)
            {
                var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

                foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
                {
                    if (closedGroups.Contains(Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value))
                    {
                        values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = noAccess;
                    }
                }
            }

            var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

            OkPage(created, createdBody);

            var id = this.Scalar($"select ForumID from yaf_Forum where Name = '{name}'");

            id.Should().BeGreaterThan(0, Shorten(createdBody));

            return id;
        }

        var closedForum = await CreateAsync("Closed page forum", [], closed: true);
        var linkForum = await CreateAsync("Link page forum", new Dictionary<string, string> { ["Input.RemoteURL"] = "https://example.com/forum-elsewhere" });
        var openForum = await CreateAsync("Open page forum", []);

        using var guest = this.Host.CreateBrowser();
        using var member = await this.SignInAsync("ForumPageReader");

        // the forum without access: the guest has to sign in, the member is denied
        using (var closed = await guest.GetAsync($"/forum/{closedForum}/closed-page-forum"))
        {
            closed.Headers.Location!.OriginalString.Should().Contain("Login", "a guest is asked to sign in");
        }

        using (var closed = await member.GetAsync($"/forum/{closedForum}/closed-page-forum"))
        {
            closed.Headers.Location!.OriginalString.Should().StartWith("/Info", "the member has no access");
        }

        foreach (var handler in new[] { "LoadMoreTopics", "LiveTopics" })
        {
            using var part = await member.GetAsync($"/forum/{closedForum}/closed-page-forum/1/{handler}?show=0&size=10");

            part.StatusCode.Should().Be(HttpStatusCode.NotFound, $"{handler} is not shown without access");
        }

        var values = await AntiforgeryAsync(member, $"/forum/{openForum}/open-page-forum");

        using (var search = await member.PostAsync($"/forum/{closedForum}/closed-page-forum/1/ForumSearch", new FormUrlEncodedContent(values)))
        {
            search.Headers.Location!.OriginalString.Should().StartWith("/Info", "a post needs the access too");
        }

        // the forum that links to another website
        using (var link = await member.GetAsync($"/forum/{linkForum}/link-page-forum"))
        {
            link.Headers.Location!.OriginalString.Should().Be("https://example.com/forum-elsewhere");
        }

        // an old name in the address
        using (var renamed = await member.GetAsync($"/forum/{openForum}/an-old-name"))
        {
            renamed.Headers.Location!.OriginalString.Should().Contain($"/forum/{openForum}/open-page-forum", "the address has the current name");
        }

        var page = $"/forum/{openForum}/open-page-forum";

        // the search in the forum, an empty search stays on the page
        var (response, body) = await HtmlForms.SubmitAsync(member, page, "ForumSearch", new Dictionary<string, string> { ["forumSearch"] = string.Empty });

        OkPage(response, body);
        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith($"/forum/{openForum}");

        (response, body) = await HtmlForms.SubmitAsync(member, page, "ForumSearch", new Dictionary<string, string> { ["forumSearch"] = "needle" });

        OkPage(response, body);
        response.RequestMessage!.RequestUri!.PathAndQuery.Should().StartWith("/Search").And.Contain("needle").And.Contain($"forum={openForum}");

        // watch the forum and stop watching it
        (response, body) = await HtmlForms.SubmitAsync(member, page, "WatchForum");

        OkPage(response, body);
        body.Should().Contain("You will now be notified when new posts are made in this forum.");

        (response, body) = await HtmlForms.SubmitAsync(member, page, "WatchForum");

        OkPage(response, body);
        body.Should().Contain("You will no longer be notified when new posts are made in this forum.");

        this.Scalar($"select count(*) from yaf_WatchForum where ForumID = {openForum}").Should().Be(0);

        // a guest can't watch a forum
        values = await AntiforgeryAsync(guest, page);

        using (var watch = await guest.PostAsync($"{page}/1/WatchForum", new FormUrlEncodedContent(values)))
        {
            watch.StatusCode.Should().Be(HttpStatusCode.OK);
            (await watch.Content.ReadAsStringAsync()).Should().Contain("You must be registered to watch forums.");
        }
    }
}
